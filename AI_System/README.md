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
Vietnamese `guidance` steps and `requires_technician`; `engine` = `gemini`.

- The photo is analysed by Google Gemini (multimodal): it looks at the equipment, visible damage, indicator lights and
  error codes, and combines them with the resident's description. `issue_type` is one of the known codes or a short
  Vietnamese fault name; the first guidance line (`Quan sát: ...`) says what the model saw.
- Every answer is validated: known severity, confidence 0–1, 1–4 steps of at most 200 characters, the safety step
  first for a dangerous fault and the "create a maintenance request" step last. Unknown or unsure results always ask
  for a technician.
- The photo is re-encoded and shrunk to 1024 px before it is sent (EXIF metadata such as GPS location is removed).
- An unreadable image returns `422`. Without an API key, or when Gemini fails or answers badly, the service returns
  `503` and the Core API shows its safe fallback (LI-04): the resident can still create a maintenance request.
- Photos are sent to Google for analysis; on the free tier Google may use them to improve its products.

## Run it (every member, after cloning or pulling)

1. Get a free Gemini API key at https://aistudio.google.com (Get API key > Create API key). Each member uses their own
   key, or the team shares one privately (never in Git, chat logs or screenshots).
2. Create the local settings file and put the key in it. `AI_System/.env.local` is ignored by Git:

   ```powershell
   cd AI_System
   Copy-Item .env.example .env.local
   notepad .env.local          # GEMINI_API_KEY=AIza...
   ```

3. Start it: double-click `AI_System\run.cmd` (or run `.\AI_System\run.ps1`). The first run creates `.venv` and
   installs `requirements.txt`; later runs reinstall only when that file changes. By hand:

   ```powershell
   python -m venv .venv
   .\.venv\Scripts\python -m pip install -r requirements.txt
   .\.venv\Scripts\python -m uvicorn app.main:app --port 8000
   ```

4. Open http://localhost:8000/health: `"diagnosis"` shows the model name. `"not configured"` means the key is missing;
   the portal still works and shows the safe fallback instead of a diagnosis.

With Docker, `infrastructure/docker/docker-compose.yml` reads the same `AI_System/.env.local`.

Settings (in `.env.local` or as environment variables; environment variables win):

| Name | Default | Meaning |
|---|---|---|
| `GEMINI_API_KEY` | — | API key from https://aistudio.google.com |
| `GEMINI_MODELS` | `gemini-3.1-flash-lite,gemini-3.5-flash` | Models tried in order; the next one is used when a model is busy (429/503), retired (404) or times out |
| `GEMINI_TIMEOUT` | `7` | Seconds for the whole diagnosis, shared by every model tried; the Core API waits 8 seconds (Report 3, 4.2.3) |

When Google retires a model, put the new name in `GEMINI_MODELS` (list them with the Gemini API `models` endpoint); no
code change is needed. Tests use a fake Gemini and never need a key: `.\.venv\Scripts\python -m pytest`.
