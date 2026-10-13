# Task declaration template

Copy nội dung sau vào GitHub Issue hoặc Project task trước khi code:

```markdown
## Task declaration

- Member:
- Task:
- Feature/module:
- Client app: `admin-web` / `mobile` / `none`
- Allowed paths:
  -
- Out of scope:
  -
- Expected files:
  -
- Acceptance criteria:
  -
- Dependencies/other owners:
  - None
- Status: TODO / IN PROGRESS / BLOCKED / DONE
```

## Ví dụ: Hoài An

```markdown
- Member: Hoài An
- Task: Tìm kiếm service gần Mini-House bằng GPS và Google Maps
- Feature/module: discovery
- Client app: mobile
- Allowed paths:
  - Client/apps/mobile/src/features/discovery/**
  - Server/src/SmartLiving.Api/Features/Discovery/**
  - Server/src/SmartLiving.Infrastructure/Maps/**
  - Server/tests/SmartLiving.Tests/Discovery/**
- Out of scope:
  - room, utility, maintenance, auth
- Expected files:
  - GPS permission handler
  - nearby search use case
  - Google Maps adapter
  - discovery controller
  - discovery tests
```
