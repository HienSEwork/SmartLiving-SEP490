from fastapi import FastAPI

from app.api.v1.routes import router as v1_router
from app.infrastructure import gemini

app = FastAPI(
    title="SmartLiving AI System",
    version="0.1.0",
    description="Equipment fault diagnosis with Gemini and utility anomaly detection.",
)
app.include_router(v1_router, prefix="/api/v1")


@app.get("/health")
def health() -> dict[str, str]:
    return {"service": "smartliving-ai", "status": "UP", "diagnosis": gemini.model_name() if gemini.api_key() else "not configured"}
