from __future__ import annotations

import base64
import io
import json
import logging
import os
import time
import urllib.error
import urllib.request
from pathlib import Path

log = logging.getLogger(__name__)

LOCAL_ENV = Path(__file__).resolve().parents[2] / ".env.local"
API_URL = "https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent"
MAX_SIDE = 1024

INSTRUCTION = """Bạn là kỹ thuật viên bảo trì phòng trọ ở Việt Nam. Cư dân gửi ảnh một thiết bị trong phòng và có thể kèm loại thiết bị, mô tả.
Hãy tự quan sát ảnh: nhận ra thiết bị, tình trạng nhìn thấy được (rò nước, vết cháy, nứt vỡ, đèn báo, mã lỗi hay chữ hiển thị trên thiết bị) và kết hợp với mô tả để chẩn đoán lỗi có khả năng nhất.
Loại thiết bị cư dân chọn có thể sai: luôn nhận diện và chẩn đoán theo thiết bị thật sự thấy trong ảnh.

Trả về JSON:
- equipment: thiết bị thấy trong ảnh, chọn đúng một mã: {kinds}. AIR_CONDITIONER máy lạnh, WATER_HEATER bình nóng lạnh, FRIDGE_WASHER tủ lạnh hoặc máy giặt, ELECTRICAL ổ cắm, công tắc, cầu dao, đèn, quạt, dây điện, PLUMBING vòi, van, ống nước, bồn rửa, bồn cầu, vòi sen, NETWORK modem, router, cáp mạng, OTHER thiết bị khác hoặc không rõ.
- issue_type: chọn đúng một mã trong danh sách nếu phù hợp: {labels}. Nếu không mã nào phù hợp, ghi tên lỗi tiếng Việt ngắn gọn (tối đa 60 ký tự). Nếu ảnh không phải thiết bị trong phòng hoặc không đủ thông tin, ghi UNKNOWN.
- confidence: độ chắc chắn từ 0 đến 1, trung thực; ảnh mờ hoặc không thấy lỗi thì dưới 0.6.
  Chỉ kết luận lỗi khi thấy dấu hiệu rõ ràng trong ảnh hoặc cư dân mô tả triệu chứng. Thiết bị trông bình thường và cư dân không mô tả thì ghi UNKNOWN, confidence dưới 0.5, không suy đoán.
- severity: LOW, MEDIUM hoặc HIGH. HIGH khi có nguy cơ cháy nổ, điện giật, rò khí hoặc ngập nước.
- requires_technician: true nếu cần thợ hoặc nhà cung cấp dịch vụ xử lý.
- observation: một câu mô tả những gì thấy trong ảnh (tối đa 200 ký tự), nêu cả mã lỗi hoặc đèn báo đọc được.
- guidance: 3 đến 5 bước xử lý bằng tiếng Việt, theo thứ tự, mỗi bước tối đa 200 ký tự.

Quy tắc an toàn bắt buộc: chỉ hướng dẫn việc người không chuyên làm được an toàn (tắt thiết bị, ngắt cầu dao của thiết bị, khoá van nước, vệ sinh, khởi động lại, kiểm tra dây cắm). Không bao giờ hướng dẫn tháo thiết bị, mở bảng điện, chạm vào dây điện, nạp ga hay thay linh kiện. Kết quả chỉ mang tính tham khảo."""

SCHEMA = {
    "type": "OBJECT",
    "properties": {
        "issue_type": {"type": "STRING"},
        "confidence": {"type": "NUMBER"},
        "severity": {"type": "STRING", "enum": ["LOW", "MEDIUM", "HIGH"]},
        "requires_technician": {"type": "BOOLEAN"},
        "observation": {"type": "STRING"},
        "guidance": {"type": "ARRAY", "items": {"type": "STRING"}},
    },
    "required": ["issue_type", "confidence", "severity", "requires_technician", "guidance"],
}


def local_setting(name: str, file: Path | None = None) -> str | None:
    path = file or LOCAL_ENV
    if not path.is_file():
        return None
    for line in path.read_text(encoding="utf-8").splitlines():
        key, sep, value = line.partition("=")
        if sep and key.strip() == name:
            return value.strip().strip('"').strip("'") or None
    return None


def api_key() -> str | None:
    return os.getenv("GEMINI_API_KEY") or local_setting("GEMINI_API_KEY")


RETRY_CODES = {404, 429, 500, 503}
MIN_CALL_SECONDS = 1.0


def models() -> list[str]:
    names = os.getenv("GEMINI_MODELS") or local_setting("GEMINI_MODELS") or "gemini-3.5-flash-lite,gemini-3.5-flash"
    return [n.strip() for n in names.split(",") if n.strip()]


def model_name() -> str:
    return models()[0] if models() else "not configured"


class UnreadableImage(ValueError):
    pass


def shrink(data: bytes) -> bytes:
    from PIL import Image, UnidentifiedImageError

    try:
        image = Image.open(io.BytesIO(data))
        image.load()
    except (UnidentifiedImageError, OSError) as error:
        raise UnreadableImage("Ảnh không đọc được hoặc không phải ảnh JPG, PNG, WebP.") from error
    if min(image.size) < 32:
        raise UnreadableImage("Ảnh quá nhỏ để nhận dạng, hãy chụp lại rõ hơn.")
    image = image.convert("RGB")
    image.thumbnail((MAX_SIDE, MAX_SIDE))
    out = io.BytesIO()
    image.save(out, "JPEG", quality=85)
    return out.getvalue()


def post(url: str, key: str, body: dict, timeout: float) -> dict:
    request = urllib.request.Request(
        url,
        data=json.dumps(body).encode(),
        headers={"Content-Type": "application/json", "x-goog-api-key": key},
        method="POST",
    )
    with urllib.request.urlopen(request, timeout=timeout) as response:
        return json.loads(response.read())


def ask(data: bytes, description: str | None, labels: list[str], kinds: list[str]) -> dict | None:
    image = shrink(data)
    key = api_key()
    if not key:
        log.warning("GEMINI_API_KEY is not set; the diagnosis is unavailable")
        return None
    text = (f"Thông tin cư dân nhập (loại thiết bị có thể chọn sai): {description.strip()}"
            if description and description.strip() else "Cư dân không mô tả thêm.")
    schema = {**SCHEMA, "properties": {**SCHEMA["properties"], "equipment": {"type": "STRING", "enum": kinds}},
              "required": [*SCHEMA["required"], "equipment"]}
    body = {
        "systemInstruction": {"parts": [{"text": INSTRUCTION.format(labels=", ".join(labels), kinds=", ".join(kinds))}]},
        "contents": [{"role": "user", "parts": [{"inlineData": {"mimeType": "image/jpeg", "data": base64.b64encode(image).decode()}}, {"text": text}]}],
        "generationConfig": {"temperature": 0.2, "responseMimeType": "application/json", "responseSchema": schema},
    }
    deadline = time.monotonic() + float(os.getenv("GEMINI_TIMEOUT", "7"))
    for name in models():
        left = deadline - time.monotonic()
        if left < MIN_CALL_SECONDS:
            log.warning("Gemini time budget used up before trying %s", name)
            return None
        try:
            reply = post(API_URL.format(model=name), key, body, left)
            return json.loads(reply["candidates"][0]["content"]["parts"][0]["text"])
        except urllib.error.HTTPError as error:
            log.warning("Gemini %s returned HTTP %s", name, error.code)
            if error.code not in RETRY_CODES:
                return None
        except (urllib.error.URLError, TimeoutError) as error:
            log.warning("Gemini %s unreachable (%s)", name, type(error).__name__)
        except (KeyError, IndexError, ValueError) as error:
            log.warning("Gemini %s answered in an unexpected format (%s)", name, type(error).__name__)
            return None
    return None
