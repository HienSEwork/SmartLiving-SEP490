import logging

from fastapi import APIRouter, File, Form, HTTPException, UploadFile
from fastapi.concurrency import run_in_threadpool
from pydantic import BaseModel, Field

from app.infrastructure import vision
from app.ml.yolo_diagnoser import diagnose

router = APIRouter(tags=["AI"])
log = logging.getLogger(__name__)


class DiagnosisResponse(BaseModel):
    issue_type: str
    confidence: float = Field(ge=0, le=1)
    severity: str
    guidance: list[str]
    requires_technician: bool
    engine: str = "rules"


class AnomalyRequest(BaseModel):
    utility_type: str = Field(pattern="^(ELECTRICITY|WATER)$")
    readings: list[float] = Field(min_length=3)


@router.post("/diagnosis", response_model=DiagnosisResponse)
async def diagnose_image(
    image: UploadFile | None = File(default=None),
    description: str | None = Form(default=None, max_length=1000),
) -> DiagnosisResponse:
    data = await image.read() if image else None
    try:
        seen = await run_in_threadpool(vision.analyze, data)
    except vision.UnreadableImage as error:
        raise HTTPException(status_code=422, detail=str(error)) from error
    except Exception:
        log.exception("Vision analysis failed; the diagnosis uses the description only")
        seen = None
    payload = diagnose(image.filename if image else None, bool(data), description, seen)
    return DiagnosisResponse(**payload)


@router.post("/anomaly")
def detect_anomaly(payload: AnomalyRequest) -> dict:
    average = sum(payload.readings[:-1]) / (len(payload.readings) - 1)
    latest = payload.readings[-1]
    ratio = latest / average if average else 0
    return {
        "utility_type": payload.utility_type,
        "is_anomaly": ratio >= 1.5,
        "latest_value": latest,
        "baseline_average": round(average, 2),
        "change_ratio": round(ratio, 2),
        "message": "Consumption is unusually high" if ratio >= 1.5 else "No anomaly detected",
    }
