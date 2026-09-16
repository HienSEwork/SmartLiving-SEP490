# SmartLiving module catalog

This catalog is the first boundary map for implementation and code review.
Names are deliberately stable so API paths, events, and database ownership do
not drift as the codebase grows.

| Module | Main aggregates / concepts | Typical commands and queries |
|---|---|---|
| `auth` | User, Role, RefreshToken, Session | register, login, refresh token, reset/change password |
| `profile` | UserProfile, ContactInfo | view/update profile |
| `minihouse` | MiniHouse, Address, PropertyImage | create/update property, list properties |
| `room` | Room, RoomPrice, RoomStatus | create room, update price/status, list rooms |
| `resident` | Resident, EmergencyContact | create/update resident, search residents |
| `occupancy` | Lease, Occupancy, CheckIn, CheckOut | assign room, check in, check out, history |
| `utility` | MeterReading, UtilityRate, UtilityBill | record reading, calculate bill, detect overdue bill |
| `maintenance` | MaintenanceRequest, Assignment, Task, WorkLog | report, assign, start, complete, reopen request |
| `technician` | Technician, TechnicianAvailability, Skill | manage technician, update availability |
| `discovery` | Place, GeoPoint, SearchRadius, MapResult | search nearby places, resolve coordinates |
| `serviceprovider` | Provider, ServiceOffering, ProviderLocation | manage provider and offerings |
| `notification` | Notification, NotificationPreference, Delivery | notify, mark read, retry delivery |
| `administration` | Permission, RolePolicy, AuditRecord | manage users/roles, review audit trail |
| `ai` | DiagnosisRequest, DiagnosisResult, AnomalyAlert | diagnose issue, detect utility anomaly |

## Important domain rules

- A room cannot have two active occupancies at the same time.
- A utility reading is immutable after approval; corrections create an
  auditable adjustment rather than silently changing history.
- A maintenance request has a controlled state transition; clients cannot set
  arbitrary statuses.
- AI diagnosis is advisory. A low-confidence or safety-sensitive result must
  recommend technician review.
- Nearby search always uses a provider adapter and records the source/time of
  the result so stale third-party data can be handled.
- Administrative actions produce audit records with actor, target, action,
  correlation ID, and timestamp.

## Suggested integration events

Events are published only after the owning transaction commits:

```text
OccupancyStarted
OccupancyEnded
UtilityReadingRecorded
UtilityBillIssued
MaintenanceRequestCreated
MaintenanceRequestAssigned
MaintenanceTaskCompleted
DiagnosisCompleted
UtilityAnomalyDetected
NotificationDeliveryFailed
```

Consumers should be idempotent. Event payloads should contain IDs and a schema
version, not entire mutable database entities.
