from fastapi import FastAPI

from app.api.v1.routes import router as v1_router

app = FastAPI(
    title="SmartLiving AI System",
    version="0.1.0",
    description="Demo diagnosis and utility anomaly detection service.",
)
app.include_router(v1_router, prefix="/api/v1")


@app.get("/health")
def health() -> dict[str, str]:
    return {"service": "smartliving-ai", "status": "UP"}
