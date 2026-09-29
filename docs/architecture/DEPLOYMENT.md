# Deployment topology

The first production-ready deployment can run as four independently scaled
workloads:

```text
Admin Web / Mobile
        |
    API Gateway / Ingress
        |
   ASP.NET Core 8 API ---- Redis (cache, rate limit, short-lived state)
        |  \------------- SQL Server 2022 (transactional data)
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
alerting are configured under `Server/src` and
`infrastructure/monitoring`.
