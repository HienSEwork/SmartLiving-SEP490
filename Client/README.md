# SmartLiving Client

The client has two independently deployable applications:

- `apps/admin-web`: property manager and system administration portal;
- `apps/mobile`: resident, technician, and local service provider experience.

Both apps organize business code under `src/features/<feature>` with:

```text
data/                     # API data sources, models, repository adapters
domain/                   # entities, repository contracts, use cases
presentation/             # pages, widgets, state, validators
```

Reusable API types/client, design system, and cross-app utilities belong under
`packages/`. A feature must not import another feature's internal UI or data
implementation directly.
