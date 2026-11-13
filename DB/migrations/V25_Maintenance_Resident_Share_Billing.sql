-- FE-13 / FE-23: a pending resident share of a repair cost is added to the resident's next new monthly due (Billed) and
-- becomes Collected when that due is paid in full, or Pending again when the due is deleted. Guarded so a rerun
-- changes nothing.
IF COL_LENGTH(N'MaintenanceAssessments', N'MonthlyDueId') IS NULL
BEGIN
    ALTER TABLE [MaintenanceAssessments] ADD
        [MonthlyDueId] uniqueidentifier NULL,
        [BilledAt] datetime2 NULL;
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_MaintenanceAssessments_ShareStatus' AND parent_object_id = OBJECT_ID(N'MaintenanceAssessments'))
    ALTER TABLE [MaintenanceAssessments] DROP CONSTRAINT [CK_MaintenanceAssessments_ShareStatus];
GO
ALTER TABLE [MaintenanceAssessments] ADD CONSTRAINT [CK_MaintenanceAssessments_ShareStatus]
    CHECK (ShareStatus IN ('None', 'Pending', 'Billed', 'Collected', 'Waived'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MaintenanceAssessments_MonthlyDues_MonthlyDueId')
    ALTER TABLE [MaintenanceAssessments] ADD CONSTRAINT [FK_MaintenanceAssessments_MonthlyDues_MonthlyDueId]
        FOREIGN KEY ([MonthlyDueId]) REFERENCES [MonthlyDues] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MaintenanceAssessments_MonthlyDueId' AND object_id = OBJECT_ID(N'MaintenanceAssessments'))
    CREATE INDEX [IX_MaintenanceAssessments_MonthlyDueId] ON [MaintenanceAssessments] ([MonthlyDueId]);
GO
