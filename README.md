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

### Run everything locally (Windows, SQL Server Express)

Needs .NET 8 SDK, Node 20+ and SQL Server (Express is fine). From the repository root, in PowerShell:

```powershell
# once: point the API at your SQL Server (Windows login) and install the web client
[Environment]::SetEnvironmentVariable("ConnectionStrings__SmartLiving",
  "Server=localhost\SQLEXPRESS;Database=SmartLiving;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True", "User")
npm install --prefix Client

# every time (open a new terminal after the line above so it sees the variable)
npm run backend      # terminal 1: Core API :8080 + API Gateway :8088, applies DB/migrations and demo seeds
npm run client       # terminal 2: admin-web on http://localhost:5173
```

The database `SmartLiving` is created and upgraded automatically; demo accounts are in the table below. If the API
stops with "was changed after it was applied", a migration you already ran was edited: drop the local database
once and start again. If port 8080 is taken, run the API elsewhere and point the gateway to it with
`ReverseProxy__Clusters__core__Destinations__d1__Address=http://localhost:<port>/`.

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

Demo login (every role; the password is given in Report 6 (Software User Guides), section 2.3.7): `admin@`, `demo@` (owner),
`resident@`, `technician@`, `provider@` + `smartliving.local`. Full list in
[DB/README.md](DB/README.md).

E-mail is written to the API console by default (`Email:Provider = Log`), so verification codes can be read there.
To send real e-mail, keep the mail password outside the repository:
`dotnet user-secrets set "Email:Provider" "Smtp"` and `dotnet user-secrets set "Email:SmtpPassword" "<app password>"`
in `Server/src/SmartLiving.Api`.

### AI service

```bash
cd AI_System
copy .env.example .env.local   # then put your Gemini key in .env.local (ignored by Git)
python -m venv .venv
.venv\\Scripts\\activate       # Windows
pip install -r requirements.txt
uvicorn app.main:app --reload --port 8000
```

The AI service exposes `/health`, `/api/v1/diagnosis` (Google Gemini, FE-21) and `/api/v1/anomaly`. Without a key the
diagnosis falls back safely; see [AI_System/README.md](AI_System/README.md) to get a free key.

### Admin web demo

```bash
cd Client/apps/admin-web
npm install
npm run dev
```

Open `http://localhost:5173`. Every request goes to the API Gateway configured in
`Client/apps/admin-web/.env` (`VITE_API_URL`).
