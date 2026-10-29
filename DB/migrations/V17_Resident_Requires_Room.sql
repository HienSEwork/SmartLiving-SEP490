-- FE-05 / FE-06: a resident is added together with the room they rent, and leaving the room (check-out or cancelled
-- assignment) ends the resident record. Records created before that rule that are still Active but have no current
-- stay (Assigned / Active occupancy) and no open contract are marked Inactive; their history is kept.
UPDATE r
SET r.[Status] = N'Inactive', r.[UpdatedAt] = SYSUTCDATETIME()
FROM [Residents] r
WHERE r.[Status] = N'Active'
  AND NOT EXISTS (SELECT 1 FROM [Occupancies] o WHERE o.[ResidentId] = r.[Id] AND o.[Status] IN (N'Assigned', N'Active'))
  AND NOT EXISTS (SELECT 1 FROM [Contracts] c WHERE c.[ResidentId] = r.[Id] AND c.[Status] IN (N'Draft', N'Active'));
GO
