# SmartLiving

SmartLiving is a property-operation platform for Mini-House chains. It covers
property and room management, residents, utility billing, maintenance,
location-based discovery, notifications, and AI-assisted diagnosis/anomaly
detection.

The intended production shape is:

```text
admin-web + mobile app -> Server Core API -> PostgreSQL / Redis / object storage
                                      \-> AI System
                                      \-> Maps, email, payment, push providers
```

See [docs/architecture/PROJECT_STRUCTURE.md](docs/architecture/PROJECT_STRUCTURE.md)
for the complete structure and [ARCHITECTURE.md](ARCHITECTURE.md) for the
package and dependency rules.

## Demo quick start

### Core API

```bash
cd Server
mvn spring-boot:run
```

The demo profile uses an in-memory H2 database. Useful endpoints:

```text
GET  http://localhost:8080/api/v1/health
POST http://localhost:8080/api/v1/auth/login
GET  http://localhost:8080/api/v1/minihouses
GET  http://localhost:8080/api/v1/maintenance/summary
GET  http://localhost:8080/api/v1/ai/status
```

Demo login: `demo@smartliving.local` / `demo123`.

### AI service

```bash
cd AI_System
python -m venv .venv
.venv\\Scripts\\activate       # Windows
pip install -r requirements.txt
uvicorn app.main:app --reload --port 8000
```

The AI demo exposes `/health`, `/api/v1/diagnosis`, and `/api/v1/anomaly`.

### Admin web demo

```bash
cd Client/apps/admin-web
npm install
npm run dev
```

Open `http://localhost:5173`. It loads live Mini-House data from the Core API,
and falls back to a local demo card when the API is offline.
