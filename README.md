# SmartLiving

SmartLiving is a property-operation platform for Mini-House chains. It covers
property and room management, residents, utility billing, maintenance,
location-based discovery, notifications, and AI-assisted diagnosis/anomaly
detection.

The intended production shape is:

```text
admin-web + mobile app -> ASP.NET Core 8 API -> SQL Server 2022 / Redis / object storage
                                      \-> AI System
                                      \-> Maps, email, payment, push providers
```

See [docs/architecture/PROJECT_STRUCTURE.md](docs/architecture/PROJECT_STRUCTURE.md)
for the complete structure and [ARCHITECTURE.md](ARCHITECTURE.md) for the
package and dependency rules.

## Demo quick start

### Core API + API Gateway

```bash
cd Server
dotnet run --project src/SmartLiving.Api        # Core API :8080 (reachable only through the gateway)
dotnet run --project src/SmartLiving.Gateway    # API Gateway :8088 (second terminal) - clients use this
```

Architecture: clients → API Gateway → Core API packaged by feature (vertical slices: `Features/<Feature>/<UseCase>`). See [ARCHITECTURE.md](ARCHITECTURE.md).

The API uses SQL Server 2022. Start the local database with Docker first
(`docker compose -f infrastructure/docker/docker-compose.yml up -d sqlserver redis`),
or override `ConnectionStrings:SmartLiving` through environment variables.

On every start the API creates the database if needed and applies the versioned
scripts in [DB/migrations](DB/migrations) (`V1_Authentication.sql`, `V2_...`),
then the demo data in [DB/seeds](DB/seeds) when running in Development. See
[DB/README.md](DB/README.md) before changing the schema. Useful endpoints:

```text
GET  http://localhost:8088/health                 # gateway
POST http://localhost:8088/api/v1/auth/login
GET  http://localhost:8088/api/v1/minihouses
GET  http://localhost:8088/api/v1/rooms            # Bearer token, OWNER/ADMIN
GET  http://localhost:8088/swagger                 # Swagger UI (Development)
```

Calling the Core API directly (`http://localhost:8080/...`) returns `403 GATEWAY_REQUIRED`.

Demo login (every role, password `Demo@123`): `admin@`, `demo@` (owner),
`resident@`, `technician@`, `provider@` + `smartliving.local`. Full list in
[DB/README.md](DB/README.md).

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

Open `http://localhost:5173`. Every request goes to the API Gateway configured in
`Client/apps/admin-web/.env` (`VITE_API_URL`).
