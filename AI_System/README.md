# SmartLiving AI System

AI microservice skeleton. Keep AI-specific orchestration here and expose a
stable API for the Server `ai` adapter.

Suggested responsibilities:

- equipment issue diagnosis and troubleshooting guidance;
- electricity/water consumption anomaly detection;
- model/provider integration and response validation.

AI responses are advisory and should include confidence and safety guidance.

## Equipment fault diagnosis (FE-21 UC-97)

`POST /api/v1/diagnosis` (multipart: `image`, optional `description`) returns `issue_type`, `confidence`, `severity`,
Vietnamese `guidance` steps and `requires_technician`.

- With the vision model installed, the image is analysed by CLIP (`openai/clip-vit-base-patch32`, zero-shot): it
  recognises the equipment and visible faults (leak, burn marks, clogged drain, broken bulb, damaged lock...). The
  result is combined with the resident's description; visible danger signs always come first. `engine` = `clip`.
- Without the model (default Docker image), the diagnosis uses the description rules only. `engine` = `rules`.
- An unreadable image returns `422` with a message.

Install the optional vision model (about 600 MB, saved to `models/`, never committed):

```powershell
python -m venv .venv
.\.venv\Scripts\python -m pip install -r requirements.txt
.\.venv\Scripts\python -m pip install torch --index-url https://download.pytorch.org/whl/cpu
.\.venv\Scripts\python -m pip install -r requirements-ml.txt
.\.venv\Scripts\python -m app.infrastructure.vision
.\.venv\Scripts\python -m uvicorn app.main:app --port 8000
```

Tests never need the model: `.\.venv\Scripts\python -m pytest`.
