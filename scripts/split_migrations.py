"""Split the EF Core generated SQL Server DDL (create.sql) into feature-versioned migration scripts.

Usage: python scripts/split_migrations.py <create.sql> DB/migrations
The EF model (SmartLivingDbContext) is the design source; the emitted V{n}_*.sql files are what runs.
"""
import pathlib
import re
import sys

VERSIONS = [
    (1, "Authentication", "FE-01 Authentication (owner: HienNN)",
     ["Roles", "Users", "AuthOtps", "RefreshTokens"]),
    (2, "Profile_Administration", "FE-02 Profile (owner: LocTT), FE-20 System Administration (owner: HienNN)",
     ["UserProfiles", "IdentityDocuments", "AuditLogs"]),
    (3, "MiniHouse_Room", "FE-03 Mini-House (owner: HienNN), FE-04 Room (owner: VinhLT)",
     ["MiniHouses", "MiniHouseDocuments", "Rooms"]),
    (4, "Resident_Occupancy", "FE-05 Resident (owner: LocTT), FE-06 Occupancy (owner: HienNN)",
     ["Residents", "Occupancies"]),
    (5, "Rental_Contract", "FE-22 Rental Contract (owner: HienNN)",
     ["Contracts"]),
    (6, "Utility_Billing", "FE-07 Electricity, FE-08 Water, FE-09 Utility Billing (owner: PhucNV)",
     ["UtilityTariffs", "MeterReadings", "Invoices", "InvoiceItems"]),
    (7, "Monthly_Payment", "FE-23 Monthly Payment (owner: PhucNV)",
     ["MonthlyDues", "Payments"]),
    (8, "Maintenance", "FE-10/11/12 Maintenance (owner: AnNCH), FE-13 History & FE-14 Technician (owner: LocTT)",
     ["Technicians", "MaintenanceRequests", "MaintenanceAttachments", "MaintenanceAssignments",
      "MaintenanceTasks", "MaintenanceAssessments"]),
    (9, "Local_Service", "FE-15..FE-18 Nearby / Provider / Local Service (owner: VinhLT)",
     ["ServiceCategories", "ServiceProviders", "LocalServices"]),
    (10, "Notification", "FE-19 Notification (owner: PhucNV)",
     ["Notifications", "NotificationPreferences"]),
    (11, "AI", "FE-21 AI diagnosis and anomaly alerts (owner: AnNCH)",
     ["AiDiagnoses", "AiAnomalyAlerts"]),
]

src, out = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])
statements = [s.strip() for s in re.split(r"^GO\s*$", src.read_text(encoding="utf-8-sig"), flags=re.M) if s.strip()]

tables, indexes, seeds = {}, {}, {}
for s in statements:
    if m := re.match(r"CREATE TABLE \[(\w+)\]", s):
        tables[m.group(1)] = s
    elif m := re.match(r"CREATE (?:UNIQUE )?INDEX \[\w+\] ON \[(\w+)\]", s):
        indexes.setdefault(m.group(1), []).append(s)
    elif "INSERT INTO [" in s:
        table = re.search(r"INSERT INTO \[(\w+)\]", s).group(1)
        # Drop EF's IDENTITY_INSERT guard (no identity columns in this schema).
        body = "\n".join(l for l in s.splitlines() if "identity_columns" not in l and "IDENTITY_INSERT" not in l)
        seeds.setdefault(table, []).append(body.strip())
    else:
        raise SystemExit(f"Unhandled statement:\n{s[:200]}")

placed = [t for _, _, _, ts in VERSIONS for t in ts]
missing = set(tables) - set(placed)
assert not missing, f"Tables without a version: {missing}"

for old in out.glob("V*.sql"):
    old.unlink()

for version, name, header, ts in VERSIONS:
    parts = [f"-- V{version} {header}",
             "-- Generated from SmartLivingDbContext by scripts/split_migrations.py, then committed.",
             "-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.", ""]
    for t in ts:
        parts += [tables[t] + "\nGO", ""]
        parts += [i + "\nGO" for i in indexes.get(t, [])]
        parts += [s + "\nGO" for s in seeds.get(t, [])]
        parts.append("")
    (out / f"V{version}_{name}.sql").write_text("\n".join(parts).rstrip() + "\n", encoding="utf-8")
    print(f"V{version}_{name}.sql: {', '.join(ts)}")
