import pytest
from fastapi.testclient import TestClient

from app.infrastructure import vision
from app.main import app
from app.ml.yolo_diagnoser import CALL_STEP, SAFETY_STEP, classify, diagnose

client = TestClient(app)


class FakeVision:
    def __init__(self, equipment: dict[str, float], faults: dict[str, float]) -> None:
        self.answers = [equipment, faults]

    def rank(self, image, groups):
        return self.answers[0] if groups is vision.EQUIPMENT_PROMPTS else self.answers[1]


@pytest.fixture(autouse=True)
def no_real_model(monkeypatch):
    monkeypatch.setattr(vision, "model", lambda: None)


def seen(equipment: str, equipment_score: float, fault: str | None, fault_score: float) -> dict:
    return {"equipment": equipment, "equipment_score": equipment_score, "fault": fault, "fault_score": fault_score}
JPEG = b"\xff\xd8\xff\xe0\x00\x10JFIF"
PLUMBING = "Vòi nước / bồn / ống nước"
POWER = "Điện & chiếu sáng"
APPLIANCE = "Tủ lạnh / máy giặt"
AC = "Máy lạnh / điều hoà"


def post(description: str | None = None, with_image: bool = True):
    files = {"image": ("upload.jpg", JPEG, "image/jpeg")} if with_image else None
    data = {"description": description} if description is not None else None
    return client.post("/api/v1/diagnosis", files=files, data=data)


@pytest.mark.parametrize(
    ("equipment", "text", "label"),
    [
        (PLUMBING, "vòi nước bị rỉ", "POSSIBLE_WATER_LEAK"),
        (PLUMBING, "ống nước bị bể", "POSSIBLE_WATER_LEAK"),
        (PLUMBING, "vòi chảy liên tục không khoá được", "POSSIBLE_WATER_LEAK"),
        (PLUMBING, "bồn cầu bị tắc", "CLOGGED_DRAIN"),
        (PLUMBING, "lavabo thoát nước chậm", "CLOGGED_DRAIN"),
        (PLUMBING, "nước chảy yếu", "LOW_WATER_PRESSURE"),
        (PLUMBING, "không có nước", "LOW_WATER_PRESSURE"),
        ("Bình nóng lạnh", "nước không nóng", "WATER_HEATER_NOT_HEATING"),
        ("Bình nóng lạnh", "bình bị rò điện", "ELECTRICAL_FAULT"),
        (APPLIANCE, "tủ lạnh không lạnh", "FRIDGE_NOT_COOLING"),
        (APPLIANCE, "máy giặt không vắt", "WASHER_FAULT"),
        (POWER, "đèn không sáng", "LIGHT_FAULT"),
        (POWER, "bóng đèn bị cháy", "LIGHT_FAULT"),
        (POWER, "đèn chập chờn", "LIGHT_FAULT"),
        (POWER, "ổ cắm có mùi khét", "POSSIBLE_OVERHEATING"),
        (POWER, "cắm máy là nhảy CB", "ELECTRICAL_FAULT"),
        ("Internet & thiết bị mạng", "mất wifi", "NETWORK_DOWN"),
        (AC, "bật 10 phút vẫn không mát", "AC_NOT_COOLING"),
        (AC, "dieu hoa khong ra hoi lanh", "AC_NOT_COOLING"),
        (AC, "máy lạnh chảy nước", "AC_WATER_DRIP"),
        (AC, "máy lạnh kêu to", "UNUSUAL_NOISE"),
        (AC, "dàn lạnh bốc khói", "POSSIBLE_OVERHEATING"),
        ("Khác", "cửa bị kẹt", "DOOR_LOCK_FAULT"),
        ("Khác", "thiết bị bị hỏng", None),
        (AC, "", None),
    ],
)
def test_classify_common_resident_descriptions(equipment: str, text: str, label: str | None) -> None:
    assert classify(f"{equipment}. {text}") == label


def test_accents_do_not_matter() -> None:
    assert classify("binh nong lanh. nuoc khong nong") == classify("Bình nóng lạnh. Nước không nóng") == "WATER_HEATER_NOT_HEATING"


def test_known_fault_returns_vietnamese_guidance() -> None:
    response = post(f"{AC}. Máy lạnh không mát")

    assert response.status_code == 200
    body = response.json()
    assert body["issue_type"] == "AC_NOT_COOLING"
    assert body["confidence"] >= 0.6
    assert body["requires_technician"] is False
    assert any("lưới lọc" in step for step in body["guidance"])
    assert body["guidance"][-1] == CALL_STEP


def test_dangerous_fault_puts_safety_first_and_asks_for_a_technician() -> None:
    body = post(f"{POWER}. Ổ cắm bốc khói, có mùi khét").json()

    assert body["issue_type"] == "POSSIBLE_OVERHEATING"
    assert body["severity"] == "HIGH"
    assert body["requires_technician"] is True
    assert body["guidance"][0] == SAFETY_STEP


def test_unclear_description_gets_tips_for_the_chosen_equipment() -> None:
    body = post(f"{PLUMBING}. Thiết bị bị hỏng").json()

    assert body["issue_type"] == "UNKNOWN"
    assert body["confidence"] < 0.6
    assert body["requires_technician"] is True
    assert any("van nước" in step for step in body["guidance"])
    assert body["guidance"][-1] == CALL_STEP


def test_no_image_is_never_a_confident_diagnosis() -> None:
    body = post(f"{AC}. Máy lạnh không mát", with_image=False).json()

    assert body["issue_type"] == "UNKNOWN"
    assert body["confidence"] < 0.6


def test_the_photo_tells_the_equipment_when_the_description_does_not() -> None:
    result = diagnose("a.jpg", True, "không mát", seen("AC", 0.81, None, 0.7))

    assert result["issue_type"] == "AC_NOT_COOLING"
    assert result["engine"] == "clip"


def test_a_photo_that_agrees_raises_the_confidence() -> None:
    text_only = diagnose("a.jpg", True, f"{PLUMBING}. vòi nước bị rỉ")
    with_photo = diagnose("a.jpg", True, f"{PLUMBING}. vòi nước bị rỉ", seen("PLUMBING", 0.9, "POSSIBLE_WATER_LEAK", 0.7))

    assert with_photo["issue_type"] == text_only["issue_type"] == "POSSIBLE_WATER_LEAK"
    assert with_photo["confidence"] > text_only["confidence"]


def test_the_photo_finds_the_fault_when_there_is_no_description() -> None:
    result = diagnose("a.jpg", True, None, seen("TOILET", 0.88, "CLOGGED_DRAIN", 0.62))

    assert result["issue_type"] == "CLOGGED_DRAIN"
    assert result["confidence"] == 0.62


def test_visible_burn_marks_override_a_harmless_description() -> None:
    result = diagnose("a.jpg", True, f"{POWER}. đèn chập chờn", seen("OUTLET", 0.9, "POSSIBLE_OVERHEATING", 0.74))

    assert result["issue_type"] == "POSSIBLE_OVERHEATING"
    assert result["guidance"][0] == SAFETY_STEP
    assert result["requires_technician"] is True


def test_a_weak_image_signal_is_ignored() -> None:
    result = diagnose("a.jpg", True, None, seen("DOOR", 0.3, "DOOR_LOCK_FAULT", 0.3))

    assert result["issue_type"] == "UNKNOWN"
    assert result["confidence"] < 0.6


def test_the_route_uses_the_vision_model_when_it_is_installed(monkeypatch) -> None:
    fake = FakeVision({"HEATER": 0.92, "AC": 0.08}, {"POSSIBLE_WATER_LEAK": 0.66, "NORMAL": 0.34})
    monkeypatch.setattr(vision, "model", lambda: fake)
    monkeypatch.setattr(vision, "open_image", lambda data: object())

    body = post(None).json()

    assert body["issue_type"] == "POSSIBLE_WATER_LEAK"
    assert body["engine"] == "clip"


def test_an_unreadable_image_gets_a_clear_message(monkeypatch) -> None:
    monkeypatch.setattr(vision, "model", lambda: FakeVision({}, {}))

    response = client.post("/api/v1/diagnosis", files={"image": ("a.jpg", b"not an image", "image/jpeg")})

    assert response.status_code == 422
    assert "Ảnh" in response.json()["detail"]


def test_every_output_keeps_confidence_severity_and_guidance() -> None:
    for text in ["Máy lạnh không mát", "rò nước", "mùi khét", "nhảy aptomat", "bồn cầu tắc", "abc", ""]:
        result = diagnose("upload.jpg", True, text)
        assert 0 <= result["confidence"] <= 1
        assert result["severity"] in {"LOW", "MEDIUM", "HIGH"}
        assert result["guidance"][-1] == CALL_STEP
        assert len(result["guidance"]) == len(set(result["guidance"]))
