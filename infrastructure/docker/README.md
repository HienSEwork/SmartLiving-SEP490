# Local infrastructure

From the repository root:

```bash
docker compose -f infrastructure/docker/docker-compose.yml up --build
```

This starts PostgreSQL on `5432` and the AI demo on `8000`. The Core API can
be started locally with the `dev` profile (H2) while its external integration
points to the AI service.
