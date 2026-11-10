from __future__ import annotations

import unicodedata
from pathlib import Path

SAFETY_STEP = "Nếu thấy khói, mùi khét hoặc tia lửa: ngắt cầu dao tổng, tránh xa thiết bị và báo ngay cho chủ nhà."
CALL_STEP = "Tạo yêu cầu sửa chữa để kỹ thuật viên kiểm tra nếu sự cố vẫn còn."

AC = ["may lanh", "dieu hoa", "may dieu hoa"]
HEATER = ["binh nong lanh", "binh nuoc nong", "may nuoc nong", "nuoc nong"]
FRIDGE = ["tu lanh", "tu dong", "tu mat"]
WASHER = ["may giat"]
LIGHT = ["bong den", "chieu sang", "den tuyp", "den led", "den tran", "den phong", "den nha tam", "den bi", "den khong", "den chap"]
NETWORK = ["wifi", "mang", "internet", "modem", "router", "cap mang"]

FAULTS: list[dict] = [
    {
        "label": "POSSIBLE_OVERHEATING",
        "keywords": ["mui khet", "khet", "boc khoi", "ra khoi", "co khoi", "boc chay", "tia lua", "nong ran", "nong chay", "chay no", "qua nhiet"],
        "context": [],
        "confidence": 0.84,
        "severity": "HIGH",
        "technician": True,
        "guidance": [
            "Tắt thiết bị và ngắt cầu dao của thiết bị ngay.",
            "Không chạm vào thiết bị hay dây điện khi còn nóng, không dùng nước để làm mát.",
            "Mở cửa cho thoáng khí và tránh xa thiết bị.",
        ],
    },
    {
        "label": "ELECTRICAL_FAULT",
        "keywords": ["chap dien", "bi chap", "chap mach", "nhay cb", "nhay aptomat", "nhay cau dao", "sut cau dao", "mat dien", "cup dien",
                     "khong co dien", "khong len nguon", "ro dien", "dien giat", "bi giat", "giat dien", "o cam long", "o cam hong"],
        "context": [],
        "confidence": 0.78,
        "severity": "HIGH",
        "technician": True,
        "guidance": [
            "Ngắt cầu dao của phòng trước khi kiểm tra, không chạm tay ướt vào thiết bị điện.",
            "Rút phích cắm các thiết bị đang dùng rồi bật lại cầu dao để xem cầu dao còn nhảy không.",
            "Không tự mở ổ cắm, công tắc hay bảng điện.",
        ],
    },
    {
        "label": "AC_NOT_COOLING",
        "keywords": ["khong mat", "khong lanh", "lanh yeu", "mat yeu", "khong ra hoi lanh", "khong ra gio lanh", "chi ra gio", "thoi gio nong"],
        "context": AC,
        "confidence": 0.76,
        "severity": "MEDIUM",
        "technician": False,
        "guidance": [
            "Kiểm tra remote đang ở chế độ làm lạnh (Cool) và nhiệt độ cài thấp hơn nhiệt độ phòng.",
            "Tắt máy, rút điện rồi tháo lưới lọc bụi ra rửa bằng nước sạch, để khô rồi lắp lại.",
            "Đóng kín cửa phòng và chờ 15 phút sau khi bật lại.",
        ],
    },
    {
        "label": "AC_WATER_DRIP",
        "keywords": ["chay nuoc", "nho nuoc", "nho giot", "ri nuoc", "ro nuoc", "bi ri", "bi ro", "tham nuoc"],
        "context": AC,
        "confidence": 0.76,
        "severity": "MEDIUM",
        "technician": True,
        "guidance": [
            "Tắt máy lạnh và lấy chậu hoặc khăn hứng nước để tránh ướt tường và đồ điện bên dưới.",
            "Vệ sinh lưới lọc bụi; lưới quá bẩn làm dàn lạnh đóng băng rồi chảy nước.",
            "Kiểm tra ống thoát nước ngoài trời có bị gập, tắc hoặc tuột không.",
        ],
    },
    {
        "label": "WATER_HEATER_NOT_HEATING",
        "keywords": ["khong nong", "khong am", "nuoc lanh", "nong yeu", "lau nong", "khong co nuoc nong", "khong len den"],
        "context": HEATER,
        "confidence": 0.74,
        "severity": "MEDIUM",
        "technician": False,
        "guidance": [
            "Kiểm tra công tắc và đèn báo của bình nóng lạnh đã bật; cầu dao của bình chưa bị ngắt.",
            "Chờ 20 – 30 phút sau khi bật rồi thử lại nước nóng.",
            "Không tự tháo bình hoặc thanh đốt; nếu bình rò điện hay đèn báo không lên thì ngắt điện và gọi thợ.",
        ],
    },
    {
        "label": "FRIDGE_NOT_COOLING",
        "keywords": ["khong lanh", "lanh yeu", "khong dong", "khong dong da", "chay da", "dong tuyet", "bam tuyet", "khong mat"],
        "context": FRIDGE,
        "confidence": 0.74,
        "severity": "MEDIUM",
        "technician": False,
        "guidance": [
            "Kiểm tra núm chỉnh nhiệt đang ở mức lạnh vừa (thường 3 – 4) và cửa tủ đóng kín, gioăng không bị hở.",
            "Để tủ cách tường ít nhất 10 cm và không xếp đồ che kín cửa gió bên trong.",
            "Nếu tủ đóng tuyết dày: rút điện, để tan tuyết tự nhiên rồi bật lại.",
        ],
    },
    {
        "label": "WASHER_FAULT",
        "keywords": ["khong vat", "khong quay", "khong xa", "khong xa nuoc", "khong cap nuoc", "khong vao nuoc", "rung manh", "rung lac", "keu to",
                     "bao loi", "nhay loi", "ket cua", "khong mo cua"],
        "context": WASHER,
        "confidence": 0.72,
        "severity": "MEDIUM",
        "technician": False,
        "guidance": [
            "Tắt máy, rút điện 5 phút rồi bật lại để máy khởi động lại.",
            "Dàn đều quần áo, không giặt quá tải; kiểm tra máy đặt cân bằng trên sàn.",
            "Kiểm tra van nước cấp đã mở, ống xả không bị gập và lưới lọc rác ở chân máy không bị tắc.",
        ],
    },
    {
        "label": "LIGHT_FAULT",
        "keywords": ["khong sang", "chap chon", "nhap nhay", "chay bong", "bong chay", "bi chay", "sang yeu", "sang mo", "den mo", "khong bat duoc", "hu bong"],
        "context": LIGHT,
        "confidence": 0.74,
        "severity": "LOW",
        "technician": False,
        "guidance": [
            "Tắt công tắc đèn trước khi kiểm tra.",
            "Thử bóng đèn khác cùng loại (đợi bóng cũ nguội rồi mới tháo).",
            "Nếu đèn khác trong phòng cũng tắt, kiểm tra cầu dao của phòng.",
        ],
    },
    {
        "label": "NETWORK_DOWN",
        "keywords": ["mat mang", "mat wifi", "khong vao duoc", "khong ket noi", "mang cham", "wifi cham", "rot mang", "chap chon", "den do", "khong co mang"],
        "context": NETWORK,
        "confidence": 0.72,
        "severity": "LOW",
        "technician": False,
        "guidance": [
            "Tắt modem/router, chờ 30 giây rồi bật lại.",
            "Kiểm tra dây mạng và dây nguồn của modem đã cắm chắc; đèn báo không chuyển màu đỏ.",
            "Thử kết nối bằng thiết bị khác để biết lỗi do mạng hay do máy của bạn.",
        ],
    },
    {
        "label": "CLOGGED_DRAIN",
        "keywords": ["tac", "bi tac", "nghet", "bi nghet", "khong thoat", "thoat cham", "thoat nuoc cham", "u nuoc", "dong nuoc", "khong troi",
                     "khong xa duoc", "trao nguoc", "mui hoi", "boc mui hoi"],
        "context": [],
        "confidence": 0.76,
        "severity": "MEDIUM",
        "technician": False,
        "guidance": [
            "Ngừng xả thêm nước vào chỗ bị tắc.",
            "Mở nắp thoát sàn hoặc lưới chặn rác, lấy tóc và rác ra.",
            "Dùng cây thông tắc (pít-tông cao su); không trộn lẫn nhiều loại hoá chất thông cống.",
        ],
    },
    {
        "label": "LOW_WATER_PRESSURE",
        "keywords": ["nuoc yeu", "chay yeu", "yeu nuoc", "khong co nuoc", "khong ra nuoc", "mat nuoc", "cup nuoc", "nuoc chay nho"],
        "context": [],
        "confidence": 0.72,
        "severity": "LOW",
        "technician": False,
        "guidance": [
            "Thử các vòi khác trong phòng để biết yếu nước ở một vòi hay cả phòng.",
            "Kiểm tra van nước của phòng đã mở hết.",
            "Tháo đầu lọc ở miệng vòi hoặc bát sen, rửa sạch cặn rồi lắp lại; nếu cả nhà mất nước thì báo chủ nhà kiểm tra bồn và máy bơm.",
        ],
    },
    {
        "label": "POSSIBLE_WATER_LEAK",
        "keywords": ["ro ri", "ro nuoc", "ri nuoc", "bi ri", "bi ro", "chay nuoc", "chay lien tuc", "nho giot", "tham nuoc", "tran nuoc", "be ong", "vo ong",
                     "nut ong", "bi be", "bi vo", "bi nut", "leak"],
        "context": [],
        "confidence": 0.78,
        "severity": "MEDIUM",
        "technician": True,
        "guidance": [
            "Khoá van nước cấp cho thiết bị hoặc van tổng của phòng.",
            "Nếu nước chảy gần ổ điện hoặc thiết bị điện, ngắt cầu dao trước khi lau dọn.",
            "Dùng khăn hoặc chậu hứng nước để tránh ướt sàn và đồ đạc.",
        ],
    },
    {
        "label": "DOOR_LOCK_FAULT",
        "keywords": ["ket cua", "cua bi ket", "khoa hong", "khoa bi ket", "khong khoa duoc", "khong mo duoc", "ban le", "lech cua", "cua xe"],
        "context": [],
        "confidence": 0.72,
        "severity": "LOW",
        "technician": True,
        "guidance": [
            "Không dùng lực mạnh để cạy cửa hoặc ổ khoá.",
            "Xịt dầu bôi trơn vào ổ khoá và bản lề nếu có, rồi thử lại nhẹ nhàng.",
            "Nếu cửa không khoá được, báo chủ nhà sớm để đảm bảo an ninh phòng.",
        ],
    },
    {
        "label": "UNUSUAL_NOISE",
        "keywords": ["keu to", "tieng on", "keu re re", "keu lach cach", "tieng la", "rung", "keu ro ro", "keu tach tach"],
        "context": [],
        "confidence": 0.62,
        "severity": "MEDIUM",
        "technician": False,
        "guidance": [
            "Tắt thiết bị và kiểm tra thiết bị có đặt chắc chắn, không bị vật lạ chạm vào.",
            "Siết lại các ốc, chân đế bị lỏng nếu nhìn thấy được.",
        ],
    },
]

EQUIPMENT_TIPS: list[tuple[list[str], str]] = [
    (AC, "Tắt máy lạnh, vệ sinh lưới lọc bụi và kiểm tra remote, chế độ hoạt động."),
    (HEATER, "Kiểm tra công tắc, đèn báo và cầu dao của bình nóng lạnh."),
    (FRIDGE, "Kiểm tra núm chỉnh nhiệt, cửa tủ đóng kín và tủ không đặt sát tường."),
    (WASHER, "Rút điện máy giặt 5 phút rồi bật lại, kiểm tra van nước và ống xả."),
    (["voi nuoc", "ong nuoc", "bon", "lavabo", "bon cau", "thoat san"], "Khoá van nước của thiết bị nếu thấy nước chảy bất thường."),
    (LIGHT + ["o cam", "cong tac", "dien"], "Ngắt cầu dao của phòng trước khi kiểm tra ổ cắm, công tắc hoặc đèn."),
    (NETWORK, "Khởi động lại modem/router và kiểm tra dây mạng."),
]

UNKNOWN_GUIDANCE = [
    "Tắt thiết bị và ngắt nguồn điện nếu làm được một cách an toàn.",
    "Mô tả rõ hơn hiện tượng (tiếng kêu, đèn báo, mã lỗi) và chụp ảnh gần chỗ hỏng rồi chẩn đoán lại.",
]


def normalize(text: str | None) -> str:
    if not text:
        return ""
    decomposed = unicodedata.normalize("NFD", text.lower().replace("đ", "d"))
    plain = "".join(c for c in decomposed if unicodedata.category(c) != "Mn")
    return " ".join("".join(c if c.isalnum() else " " for c in plain).split())


def has(words: str, phrases: list[str]) -> int:
    return sum(1 for p in phrases if f" {p} " in words)


def classify(text: str | None) -> str | None:
    match = best(f" {normalize(text)} ")
    return match["label"] if match else None


def best(words: str) -> dict | None:
    found = [f for f in FAULTS if has(words, f["keywords"]) and (not f["context"] or has(words, f["context"]))]
    if not found:
        return None
    danger = [f for f in found if f["severity"] == "HIGH"]
    specific = [f for f in found if f["context"]]
    return (danger or specific or found)[0]


SEEN_EQUIPMENT = {
    "AC": "may lanh", "HEATER": "binh nong lanh", "FRIDGE": "tu lanh", "WASHER": "may giat", "LIGHT": "bong den",
    "OUTLET": "o cam", "PLUMBING": "voi nuoc", "TOILET": "bon cau", "NETWORK": "wifi", "DOOR": "cua",
}
MIN_EQUIPMENT = 0.5
MIN_FAULT = 0.45
MIN_DANGER = 0.6


def by_label(label: str) -> dict:
    return next(f for f in FAULTS if f["label"] == label)


def diagnose(filename: str | None, has_image: bool, description: str | None = None, seen: dict | None = None) -> dict:
    words = f" {normalize(description)} {normalize(Path(filename or '').stem)} "
    engine = "clip" if seen else "rules"
    if seen and seen["equipment_score"] >= MIN_EQUIPMENT:
        words += f"{SEEN_EQUIPMENT[seen['equipment']]} "

    fault = best(words) if has_image else None
    image_fault = seen["fault"] if seen and seen["fault"] and seen["fault_score"] >= MIN_FAULT else None
    danger = image_fault if image_fault and by_label(image_fault)["severity"] == "HIGH" and seen["fault_score"] >= MIN_DANGER else None

    if danger and (fault is None or fault["severity"] != "HIGH"):
        chosen, confidence = by_label(danger), seen["fault_score"]
    elif fault is not None:
        chosen = fault
        confidence = fault["confidence"] + 0.04 * (has(words, fault["keywords"]) - 1)
        if image_fault == fault["label"]:
            confidence += 0.08
    elif image_fault:
        chosen, confidence = by_label(image_fault), seen["fault_score"]
    else:
        tip = next((t for ctx, t in EQUIPMENT_TIPS if has(words, ctx)), None)
        steps = [UNKNOWN_GUIDANCE[0], *([tip] if tip else []), UNKNOWN_GUIDANCE[1]]
        return result("UNKNOWN", 0.35 if has_image else 0.2, "LOW", steps, True, engine)
    return result(chosen["label"], round(min(0.95, confidence), 2), chosen["severity"], chosen["guidance"], chosen["technician"], engine)


def result(label: str, confidence: float, severity: str, guidance: list[str], technician: bool, engine: str) -> dict:
    steps = list(guidance)
    if severity == "HIGH":
        steps.insert(0, SAFETY_STEP)
    if CALL_STEP not in steps:
        steps.append(CALL_STEP)
    return {
        "issue_type": label,
        "confidence": confidence,
        "severity": severity,
        "guidance": steps,
        "requires_technician": technician,
        "engine": engine,
    }

