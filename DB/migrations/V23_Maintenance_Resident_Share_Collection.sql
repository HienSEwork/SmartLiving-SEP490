-- FE-13 UC-64 (BR-37): the owner records whether the resident's part of a repair cost was collected or waived.
-- None = the resident pays nothing; Pending until settled; Collected or Waived afterwards. It is collected directly by the
-- owner and is not posted to the monthly dues (FE-23). Guarded so a rerun changes nothing.
IF COL_LENGTH(N'MaintenanceAssessments', N'ShareStatus') IS NULL
BEGIN
    ALTER TABLE [MaintenanceAssessments] ADD
        [ShareStatus] nvarchar(10) NOT NULL CONSTRAINT [DF_MaintenanceAssessments_ShareStatus] DEFAULT N'None',
        [SettledBy] uniqueidentifier NULL,
        [SettledAt] datetime2 NULL,
        [SettlementNote] nvarchar(300) NULL;
END
GO
-- Earlier assessments with a resident share have no settlement on record yet: the owner reviews them as Pending.
UPDATE [MaintenanceAssessments] SET [ShareStatus] = N'Pending' WHERE [ResidentShare] > 0 AND [ShareStatus] = N'None';
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = N'CK_MaintenanceAssessments_ShareStatus' AND parent_object_id = OBJECT_ID(N'MaintenanceAssessments'))
    ALTER TABLE [MaintenanceAssessments] ADD CONSTRAINT [CK_MaintenanceAssessments_ShareStatus]
        CHECK (ShareStatus IN ('None', 'Pending', 'Collected', 'Waived'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MaintenanceAssessments_Users_SettledBy')
    ALTER TABLE [MaintenanceAssessments] ADD CONSTRAINT [FK_MaintenanceAssessments_Users_SettledBy]
        FOREIGN KEY ([SettledBy]) REFERENCES [Users] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MaintenanceAssessments_SettledBy' AND object_id = OBJECT_ID(N'MaintenanceAssessments'))
    CREATE INDEX [IX_MaintenanceAssessments_SettledBy] ON [MaintenanceAssessments] ([SettledBy]);
GO

-- Timeline: resident share collected / waived (the constraint is replaced; the new definition is the same on a rerun).
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_MaintenanceEvents_Action' AND parent_object_id = OBJECT_ID(N'MaintenanceEvents'))
    ALTER TABLE [MaintenanceEvents] DROP CONSTRAINT [CK_MaintenanceEvents_Action];
GO
ALTER TABLE [MaintenanceEvents] ADD CONSTRAINT [CK_MaintenanceEvents_Action] CHECK (Action IN ('Created', 'Updated',
    'Cancelled', 'Assigned', 'Reassigned', 'AssignmentCancelled', 'Accepted', 'Progress', 'Completed', 'Failed', 'Assessed',
    'QuoteSubmitted', 'QuoteApproved', 'QuoteRejected', 'ShareCollected', 'ShareWaived'));
GO
