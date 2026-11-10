Member: VinhLT
Task: Show room facilities and current occupants in FE-04 room details
Feature scope: room detail
Allowed paths: Client/apps/admin-web/src/features/room/**, Server/src/SmartLiving.Api/Features/Rooms/**, Server/src/SmartLiving.Infrastructure/Repositories/Rooms/**, Server/tests/SmartLiving.Tests/Room/**
Out of scope: occupancy writes, resident profile management, inventory schema, authorization policy
Expected files: room detail handler, response and mapping profile, room repository and interface, room domain model and page, room API tests
Status: DONE
Acceptance: existing room fields and saved amenities notes remain visible; owner sees only active occupants of the selected room, with representative and check-in date; list and write responses keep their existing shape.

Verification: 30/30 focused tests and 437/437 backend tests passed. Admin web typecheck and build passed. The demo Gateway returns two occupants for A101 and an empty list for B102, and the web room route returns HTTP 200.
