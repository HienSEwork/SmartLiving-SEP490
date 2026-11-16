from __future__ import annotations

LABELS = [
    "POSSIBLE_OVERHEATING", "ELECTRICAL_FAULT", "AC_NOT_COOLING", "AC_WATER_DRIP", "WATER_HEATER_NOT_HEATING",
    "FRIDGE_NOT_COOLING", "WASHER_FAULT", "LIGHT_FAULT", "FIBER_SIGNAL_LOSS", "NETWORK_DOWN", "CLOGGED_DRAIN",
    "LOW_WATER_PRESSURE", "POSSIBLE_WATER_LEAK", "DOOR_LOCK_FAULT", "UNUSUAL_NOISE",
]
EQUIPMENT = ["AIR_CONDITIONER", "WATER_HEATER", "FRIDGE_WASHER", "ELECTRICAL", "PLUMBING", "NETWORK", "OTHER"]
SEVERITIES = {"LOW", "MEDIUM", "HIGH"}
SAFETY_STEP = "Nếu thấy khói, mùi khét hoặc tia lửa: ngắt cầu dao tổng, tránh xa thiết bị và báo ngay cho chủ nhà."
CALL_STEP = "Tạo yêu cầu sửa chữa để kỹ thuật viên kiểm tra nếu sự cố vẫn còn."
OBSERVED = "Quan sát: "
MIN_CONFIDENCE = 0.6
MAX_STEPS = 6
MAX_STEP_LENGTH = 200
MAX_LABEL_LENGTH = 60


def clean(text: object, limit: int) -> str:
    return " ".join(str(text or "").split())[:limit].strip()


def from_model(raw: dict | None) -> dict | None:
    if not isinstance(raw, dict):
        return None
    label = clean(raw.get("issue_type"), MAX_LABEL_LENGTH) or "UNKNOWN"
    if label.upper() in LABELS or label.upper() == "UNKNOWN":
        label = label.upper()
    try:
        confidence = min(1.0, max(0.0, float(raw.get("confidence", 0))))
    except (TypeError, ValueError):
        return None
    severity = str(raw.get("severity", "")).upper()
    if severity not in SEVERITIES:
        severity = "MEDIUM"
    steps = [clean(s, MAX_STEP_LENGTH) for s in raw.get("guidance") or [] if clean(s, MAX_STEP_LENGTH)]
    if not steps:
        return None
    steps = list(dict.fromkeys(s for s in steps if s not in (SAFETY_STEP, CALL_STEP)))[: MAX_STEPS - 2]
    if severity == "HIGH":
        steps.insert(0, SAFETY_STEP)
    steps.append(CALL_STEP)
    observation = clean(raw.get("observation"), MAX_STEP_LENGTH)
    if observation:
        steps.insert(0, OBSERVED + observation)
    unknown = label == "UNKNOWN"
    equipment = str(raw.get("equipment") or "").upper()
    return {
        "issue_type": label,
        "equipment": equipment if equipment in EQUIPMENT else None,
        "confidence": round(min(confidence, 0.5) if unknown else confidence, 2),
        "severity": severity,
        "guidance": steps,
        "requires_technician": bool(raw.get("requires_technician")) or severity == "HIGH" or unknown or confidence < MIN_CONFIDENCE,
        "engine": "gemini",
    }
