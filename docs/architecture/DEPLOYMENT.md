# Deployment topology

The first production-ready deployment can run as four independently scaled
workloads:

```text
Admin Web / Mobile
        |
    API Gateway / Ingress
        |
   Core API (Server) ---- Redis (cache, rate limit, short-lived state)
        |  \------------- PostgreSQL (transactional data)
        |  \------------- Object Storage (issue images, documents)
        |  \------------- Message Broker (notifications, AI jobs)
        |
   AI System ------------ Model provider / model runtime
        |
   Maps / Email / Push / Payment providers
```

Use `infrastructure/docker` for local development and
`infrastructure/k8s/overlays` for environment-specific deployment. Keep
database, broker, cache, object storage, and provider credentials outside the
application images. Health checks, structured logs, metrics, traces, and
alerting are configured under `Server/config/observability` and
`infrastructure/monitoring`.
