import base64
import io
import json
import urllib.error

import pytest
from fastapi.testclient import TestClient
from PIL import Image

from app.infrastructure import gemini
from app.main import app
from app.ml.diagnosis import CALL_STEP, EQUIPMENT, OBSERVED, SAFETY_STEP, from_model

client = TestClient(app)


def photo(size: tuple[int, int] = (800, 600)) -> bytes:
    out = io.BytesIO()
    Image.new("RGB", size, (200, 200, 200)).save(out, "JPEG")
    return out.getvalue()


class FakeGemini:
    def __init__(self, answer=None, error: Exception | None = None) -> None:
        self.answer, self.error, self.calls = answer, error, []

    def __call__(self, url, key, body, timeout):
        self.calls.append({"url": url, "key": key, "body": body})
        if self.error:
            raise self.error
        text = self.answer if isinstance(self.answer, str) else json.dumps(self.answer, ensure_ascii=False)
        return {"candidates": [{"content": {"parts": [{"text": text}]}}]}


@pytest.fixture(autouse=True)
def isolated_settings(monkeypatch, tmp_path):
    monkeypatch.setattr(gemini, "LOCAL_ENV", tmp_path / ".env.local")
    monkeypatch.delenv("GEMINI_API_KEY", raising=False)
    monkeypatch.delenv("GEMINI_MODELS", raising=False)


def test_the_key_and_models_can_come_from_the_local_env_file(monkeypatch, tmp_path) -> None:
    (tmp_path / ".env.local").write_text('GEMINI_API_KEY="from-file"\nGEMINI_MODELS=model-x, model-y\n', encoding="utf-8")

    assert gemini.api_key() == "from-file"
    assert gemini.models() == ["model-x", "model-y"]
    monkeypatch.setenv("GEMINI_API_KEY", "from-env")
    assert gemini.api_key() == "from-env"


def test_an_empty_key_in_the_local_env_file_means_not_configured(tmp_path) -> None:
    (tmp_path / ".env.local").write_text("GEMINI_API_KEY=\n", encoding="utf-8")

    assert gemini.api_key() is None
    assert client.get("/health").json()["diagnosis"] == "not configured"


@pytest.fixture
def fake(monkeypatch):
    def use(answer=None, error=None, key="test-key"):
        g = FakeGemini(answer, error)
        monkeypatch.setattr(gemini, "post", g)
        if key:
            monkeypatch.setenv("GEMINI_API_KEY", key)
        else:
            monkeypatch.delenv("GEMINI_API_KEY", raising=False)
        return g
    return use


def post(data: bytes | None = None, description: str | None = None):
    files = {"image": ("a.jpg", data if data is not None else photo(), "image/jpeg")}
    return client.post("/api/v1/diagnosis", files=files, data={"description": description} if description else None)


LOS = {
    "issue_type": "FIBER_SIGNAL_LOSS", "confidence": 0.93, "severity": "MEDIUM", "requires_technician": True,
    "observation": "Modem cáp quang, đèn LOS sáng đỏ, đèn Power và WLAN xanh.",
    "guidance": ["Kiểm tra dây cáp quang ở cổng PON.", "Khởi động lại modem.", "Báo nhà mạng nếu đèn LOS vẫn đỏ."],
}


def test_gemini_result_is_returned_with_what_it_observed(fake) -> None:
    g = fake(LOS)

    body = post(description="Internet & thiết bị mạng. mất mạng").json()

    assert body["issue_type"] == "FIBER_SIGNAL_LOSS"
    assert body["confidence"] == 0.93
    assert body["engine"] == "gemini"
    assert body["guidance"][0] == OBSERVED + LOS["observation"]
    assert body["guidance"][-1] == CALL_STEP
    sent = g.calls[0]
    assert sent["key"] == "test-key" and "key=" not in sent["url"]
    parts = sent["body"]["contents"][0]["parts"]
    assert parts[0]["inlineData"]["mimeType"] == "image/jpeg"
    assert "mất mạng" in parts[1]["text"]
    assert sent["body"]["generationConfig"]["responseMimeType"] == "application/json"


def test_the_equipment_is_recognised_from_the_photo_not_from_the_resident_choice(fake) -> None:
    g = fake({**LOS, "issue_type": "POSSIBLE_WATER_LEAK", "equipment": "plumbing"})

    body = post(description="Máy lạnh / điều hoà").json()

    assert body["equipment"] == "PLUMBING"
    sent = g.calls[0]["body"]
    assert sent["generationConfig"]["responseSchema"]["properties"]["equipment"]["enum"] == EQUIPMENT
    assert "equipment" in sent["generationConfig"]["responseSchema"]["required"]
    assert "có thể chọn sai" in sent["contents"][0]["parts"][1]["text"]


@pytest.mark.parametrize("equipment", [None, "", "SPACESHIP"])
def test_an_unknown_equipment_is_left_empty(fake, equipment) -> None:
    fake({**LOS, "equipment": equipment})

    assert post().json()["equipment"] is None


def test_the_photo_is_shrunk_and_re_encoded_before_it_leaves_the_server(fake) -> None:
    g = fake(LOS)

    post(photo((4000, 3000)))

    sent = base64.b64decode(g.calls[0]["body"]["contents"][0]["parts"][0]["inlineData"]["data"])
    image = Image.open(io.BytesIO(sent))
    assert max(image.size) <= gemini.MAX_SIDE
    assert "exif" not in image.info


def test_a_dangerous_fault_always_starts_with_the_safety_step(fake) -> None:
    fake({"issue_type": "POSSIBLE_OVERHEATING", "confidence": 0.9, "severity": "HIGH", "requires_technician": False,
          "guidance": ["Ngắt cầu dao ổ cắm."]})

    body = post().json()

    assert body["guidance"][0] == SAFETY_STEP
    assert body["requires_technician"] is True


def test_a_fault_outside_the_list_keeps_gemini_vietnamese_name(fake) -> None:
    fake({"issue_type": "Điều hoà báo lỗi E1 (cảm biến nhiệt độ)", "confidence": 0.81, "severity": "MEDIUM",
          "requires_technician": True, "guidance": ["Tắt máy lạnh 5 phút rồi bật lại."]})

    assert post().json()["issue_type"] == "Điều hoà báo lỗi E1 (cảm biến nhiệt độ)"


def test_unknown_or_unsure_results_ask_for_a_technician(fake) -> None:
    fake({"issue_type": "unknown", "confidence": 0.95, "severity": "LOW", "requires_technician": False, "guidance": ["Chụp lại gần hơn."]})

    body = post().json()

    assert body["issue_type"] == "UNKNOWN"
    assert body["confidence"] <= 0.5
    assert body["requires_technician"] is True


@pytest.mark.parametrize(
    "answer, error, key",
    [
        (LOS, None, None),
        (None, urllib.error.HTTPError("u", 429, "quota", None, None), "k"),
        (None, urllib.error.URLError("offline"), "k"),
        (None, TimeoutError(), "k"),
        ("not json", None, "k"),
        ({"issue_type": "X", "confidence": 0.9, "severity": "LOW", "requires_technician": False, "guidance": []}, None, "k"),
        ({"issue_type": "X", "confidence": "cao", "severity": "LOW", "requires_technician": False, "guidance": ["a"]}, None, "k"),
    ],
)
def test_without_a_valid_gemini_answer_the_service_reports_unavailable(fake, answer, error, key) -> None:
    fake(answer, error, key)

    response = post()

    assert response.status_code == 503


def test_a_busy_model_falls_back_to_the_next_one(monkeypatch) -> None:
    calls = []

    def busy_then_ok(url, key, body, timeout):
        calls.append(url)
        if len(calls) == 1:
            raise urllib.error.HTTPError(url, 503, "high demand", None, None)
        return {"candidates": [{"content": {"parts": [{"text": json.dumps(LOS)}]}}]}

    monkeypatch.setattr(gemini, "post", busy_then_ok)
    monkeypatch.setenv("GEMINI_API_KEY", "k")
    monkeypatch.setenv("GEMINI_MODELS", "model-a, model-b")

    body = post().json()

    assert body["issue_type"] == "FIBER_SIGNAL_LOSS"
    assert "model-a" in calls[0] and "model-b" in calls[1]


def test_all_models_share_one_time_budget(monkeypatch) -> None:
    clock = [100.0]
    timeouts = []

    def slow(url, key, body, timeout):
        timeouts.append(timeout)
        clock[0] += timeout
        raise TimeoutError()

    monkeypatch.setattr(gemini.time, "monotonic", lambda: clock[0])
    monkeypatch.setattr(gemini, "post", slow)
    monkeypatch.setenv("GEMINI_API_KEY", "k")
    monkeypatch.setenv("GEMINI_MODELS", "model-a,model-b")

    assert post().status_code == 503
    assert timeouts == [7.0]


def test_a_quick_failure_leaves_the_rest_of_the_budget_to_the_next_model(monkeypatch) -> None:
    clock = [100.0]
    timeouts = []

    def busy_after_two_seconds(url, key, body, timeout):
        timeouts.append(timeout)
        clock[0] += 2
        raise urllib.error.HTTPError(url, 503, "high demand", None, None)

    monkeypatch.setattr(gemini.time, "monotonic", lambda: clock[0])
    monkeypatch.setattr(gemini, "post", busy_after_two_seconds)
    monkeypatch.setenv("GEMINI_API_KEY", "k")
    monkeypatch.setenv("GEMINI_MODELS", "model-a,model-b")

    assert post().status_code == 503
    assert timeouts == [7.0, 5.0]


def test_a_rejected_request_is_not_retried_on_other_models(monkeypatch) -> None:
    g = FakeGemini(error=urllib.error.HTTPError("u", 400, "bad request", None, None))
    monkeypatch.setattr(gemini, "post", g)
    monkeypatch.setenv("GEMINI_API_KEY", "k")
    monkeypatch.setenv("GEMINI_MODELS", "model-a,model-b")

    assert post().status_code == 503
    assert len(g.calls) == 1


@pytest.mark.parametrize("data", [b"not an image", b"\xff\xd8\xff\xe0broken"])
def test_an_unreadable_image_is_rejected_before_calling_gemini(fake, data) -> None:
    g = fake(LOS)

    response = post(data)

    assert response.status_code == 422
    assert "Ảnh" in response.json()["detail"]
    assert g.calls == []


def test_a_tiny_image_is_rejected(fake) -> None:
    fake(LOS)

    assert post(photo((12, 12))).status_code == 422


def test_output_is_bounded_and_sanitised() -> None:
    result = from_model({
        "issue_type": "LIGHT_FAULT", "confidence": 7, "severity": "weird", "requires_technician": False,
        "guidance": ["  a  ", "a", "x" * 500, "b", "c", "d", "e", "f", ""],
    })

    assert result["confidence"] == 1.0
    assert result["severity"] == "MEDIUM"
    assert result["guidance"][-1] == CALL_STEP
    assert len(result["guidance"]) <= 6
    assert all(len(s) <= 200 for s in result["guidance"])
    assert len(result["guidance"]) == len(set(result["guidance"]))
