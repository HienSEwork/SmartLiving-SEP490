# Local infrastructure

From the repository root:

```bash
docker compose -f infrastructure/docker/docker-compose.yml up --build
```

This starts SQL Server 2022 Developer on `1433` and the AI demo on `8000`. The
Core API can then be started locally with the .NET 8 SDK. The default local
connection string is configured for the SQL Server container.
