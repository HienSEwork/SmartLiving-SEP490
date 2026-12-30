-- FE-13: the residents' share of a repair goes on the room head's monthly due. The room head is the holder of the room's
-- running contract who still lives there; that contract is stored on the assessment when the cost is set or agreed. NULL:
-- the room had no such contract, so the owner collects the share directly.
-- Shares recorded before keep the old rule: the running contract of the reporter in that room.
-- Guarded so a rerun changes nothing.
IF COL_LENGTH(N'MaintenanceAssessments', N'ContractId') IS NULL
    ALTER TABLE [MaintenanceAssessments] ADD [ContractId] uniqueidentifier NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_MaintenanceAssessments_Contracts_ContractId' AND parent_object_id = OBJECT_ID(N'MaintenanceAssessments'))
    ALTER TABLE [MaintenanceAssessments] ADD CONSTRAINT [FK_MaintenanceAssessments_Contracts_ContractId]
        FOREIGN KEY ([ContractId]) REFERENCES [Contracts] ([Id]) ON DELETE NO ACTION;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_MaintenanceAssessments_ContractId' AND object_id = OBJECT_ID(N'MaintenanceAssessments'))
    CREATE INDEX [IX_MaintenanceAssessments_ContractId] ON [MaintenanceAssessments] ([ContractId]);
GO
UPDATE a SET a.[ContractId] = (
        SELECT TOP 1 c.[Id] FROM [Contracts] c
        WHERE c.[RoomId] = r.[RoomId] AND c.[ResidentId] = r.[ResidentId]
        ORDER BY CASE c.[Status] WHEN 'Active' THEN 0 WHEN 'Renewed' THEN 1 ELSE 2 END, c.[StartDate] DESC)
FROM [MaintenanceAssessments] a
JOIN [MaintenanceRequests] r ON r.[Id] = a.[RequestId]
WHERE a.[ContractId] IS NULL AND a.[ResidentShare] > 0;
GO
