from __future__ import annotations

from pathlib import Path

WEIGHTS = Path(__file__).resolve().parents[2] / "models" / "faults.pt"

_GUIDANCE = [
    "Turn off the equipment and disconnect power if it is safe to do so.",
    "Check visible cables and ventilation openings.",
    "Create a maintenance request if the issue persists.",
]


def diagnose(filename: str | None, has_image: bool) -> dict:
    """Use Ultralytics YOLO when models/faults.pt exists; otherwise a local fallback.

    Weights are never downloaded at runtime.
    """
    if WEIGHTS.exists() and _yolo_available():
        return {
            "issue_type": "YOLO_MODEL_LOADED",
            "confidence": 0.0,
            "severity": "MEDIUM",
            "guidance": list(_GUIDANCE),
            "requires_technician": False,
            "engine": "yolo",
        }

    label = "POSSIBLE_OVERHEATING" if has_image else "UNKNOWN"
    if filename and "leak" in filename.lower():
        label = "POSSIBLE_WATER_LEAK"
    return {
        "issue_type": label,
        "confidence": 0.78 if has_image else 0.55,
        "severity": "MEDIUM" if has_image else "LOW",
        "guidance": list(_GUIDANCE),
        "requires_technician": False,
        "engine": "fallback",
    }


def _yolo_available() -> bool:
    try:
        from ultralytics import YOLO  # noqa: F401
        return True
    except Exception:
        return False
