from __future__ import annotations

from statistics import mean, median

MIN_HISTORY = 2
MIN_INCREASE = {"ELECTRICITY": 10.0, "WATER": 2.0}
UNITS = {"ELECTRICITY": "kWh", "WATER": "m³"}
NAMES = {"ELECTRICITY": "Điện", "WATER": "Nước"}
LEVELS = [("HIGH", 100.0, 5.0, 70.0), ("MEDIUM", 70.0, 3.5, 50.0), ("LOW", 40.0, 2.5, 40.0)]


def robust_z(history: list[float], value: float, base: float) -> float | None:
    mad = median(abs(x - base) for x in history)
    return None if mad == 0 else 0.6745 * (value - base) / mad


def severity(deviation: float, z: float | None) -> str | None:
    for level, pct, score, floor in LEVELS:
        if deviation >= pct or (z is not None and z >= score and deviation >= floor):
            return level
    return None


def detect(utility_type: str, readings: list[float]) -> dict:
    history, current = readings[:-1], readings[-1]
    base = median(history)
    deviation = 0.0 if base <= 0 else (current - base) / base * 100
    z = robust_z(history, current, base)
    level = severity(deviation, z) if current - base >= MIN_INCREASE[utility_type] else None
    unit = UNITS[utility_type]
    message = (
        f"{NAMES[utility_type]} tiêu thụ {current:g} {unit}, cao hơn mức thường ngày {base:g} {unit} khoảng {deviation:.0f}%."
        if level else f"{NAMES[utility_type]} tiêu thụ {current:g} {unit}, trong mức bình thường ({base:g} {unit})."
    )
    return {
        "utility_type": utility_type,
        "is_anomaly": level is not None,
        "severity": level,
        "latest_value": current,
        "baseline_median": round(base, 2),
        "baseline_average": round(mean(history), 2),
        "deviation_percent": round(deviation, 2),
        "robust_z": None if z is None else round(z, 2),
        "change_ratio": round(current / base, 2) if base else 0,
        "message": message,
    }
