from fastapi import APIRouter, File, UploadFile
from pydantic import BaseModel, Field

router = APIRouter(tags=["AI"])


class DiagnosisResponse(BaseModel):
    issue_type: str
    confidence: float = Field(ge=0, le=1)
    severity: str
    guidance: list[str]
    requires_technician: bool


class AnomalyRequest(BaseModel):
    utility_type: str = Field(pattern="^(ELECTRICITY|WATER)$")
    readings: list[float] = Field(min_length=3)


@router.post("/diagnosis", response_model=DiagnosisResponse)
async def diagnose(image: UploadFile | None = File(default=None)) -> DiagnosisResponse:
    """Demo response; replace with a model adapter in infrastructure/ml."""
    return DiagnosisResponse(
        issue_type="POSSIBLE_OVERHEATING",
        confidence=0.78 if image else 0.55,
        severity="MEDIUM",
        guidance=[
            "Turn off the equipment and disconnect power if it is safe to do so.",
            "Check visible cables and ventilation openings.",
            "Create a maintenance request if the issue persists.",
        ],
        requires_technician=False,
    )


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
