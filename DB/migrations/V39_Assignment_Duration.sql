-- FE-12: the technician says how long the work will take when accepting it, and that time (plus the rest) is blocked in their
-- schedule. NULL while the work waits to be accepted. Work already accepted was planned as 2 hours, so it keeps that length.
-- Guarded so a rerun changes nothing.
IF COL_LENGTH(N'MaintenanceAssignments', N'DurationMinutes') IS NULL
    ALTER TABLE [MaintenanceAssignments] ADD [DurationMinutes] int NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = N'CK_MaintenanceAssignments_Duration' AND parent_object_id = OBJECT_ID(N'MaintenanceAssignments'))
    ALTER TABLE [MaintenanceAssignments] ADD CONSTRAINT [CK_MaintenanceAssignments_Duration]
        CHECK (DurationMinutes BETWEEN 30 AND 480);
GO
UPDATE a SET a.[DurationMinutes] = 120
FROM [MaintenanceAssignments] a
JOIN [MaintenanceTasks] t ON t.[AssignmentId] = a.[Id]
WHERE a.[DurationMinutes] IS NULL AND a.[Status] = 'Active' AND t.[Progress] IN ('Accepted', 'InProgress');
GO
