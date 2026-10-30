-- FE-11/FE-12: the technician's quote is agreed with the owner before the repair (materials + labour), so the price is
-- not disputed after the work. The owner may require a quote and set a cost limit when assigning.
-- Renumbered from V17 (that number was taken by V17_Resident_Requires_Room). Every statement is guarded, so a database that
-- already applied the old V17_Maintenance_Quotes runs this script again without changing anything.
IF COL_LENGTH(N'MaintenanceAssignments', N'QuoteRequired') IS NULL
    ALTER TABLE [MaintenanceAssignments] ADD [QuoteRequired] bit NOT NULL
        CONSTRAINT [DF_MaintenanceAssignments_QuoteRequired] DEFAULT CAST(0 AS bit);
GO
IF COL_LENGTH(N'MaintenanceAssignments', N'CostLimit') IS NULL
    ALTER TABLE [MaintenanceAssignments] ADD [CostLimit] decimal(18,2) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = N'CK_MaintenanceAssignments_CostLimit' AND parent_object_id = OBJECT_ID(N'MaintenanceAssignments'))
    ALTER TABLE [MaintenanceAssignments] ADD CONSTRAINT [CK_MaintenanceAssignments_CostLimit]
        CHECK (CostLimit IS NULL OR CostLimit >= 0);
GO

IF OBJECT_ID(N'MaintenanceQuotes', N'U') IS NULL
BEGIN
    CREATE TABLE [MaintenanceQuotes] (
        [Id] uniqueidentifier NOT NULL,
        [AssignmentId] uniqueidentifier NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [MaterialCost] decimal(18,2) NOT NULL,
        [LaborCost] decimal(18,2) NOT NULL,
        [TotalCost] decimal(18,2) NOT NULL,
        [Note] nvarchar(500) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [SubmittedBy] uniqueidentifier NOT NULL,
        [SubmittedAt] datetime2 NOT NULL,
        [DecidedBy] uniqueidentifier NULL,
        [DecidedAt] datetime2 NULL,
        [DecisionNote] nvarchar(300) NULL,
        CONSTRAINT [PK_MaintenanceQuotes] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_MaintenanceQuotes_Status] CHECK (Status IN ('Pending', 'Approved', 'Rejected', 'Cancelled')),
        CONSTRAINT [CK_MaintenanceQuotes_Cost] CHECK (MaterialCost >= 0 AND LaborCost >= 0 AND TotalCost = MaterialCost + LaborCost AND TotalCost > 0),
        CONSTRAINT [FK_MaintenanceQuotes_MaintenanceAssignments_AssignmentId] FOREIGN KEY ([AssignmentId]) REFERENCES [MaintenanceAssignments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceQuotes_MaintenanceRequests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [MaintenanceRequests] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceQuotes_Users_SubmittedBy] FOREIGN KEY ([SubmittedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceQuotes_Users_DecidedBy] FOREIGN KEY ([DecidedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_MaintenanceQuotes_PendingAssignment' AND object_id = OBJECT_ID(N'MaintenanceQuotes'))
    CREATE UNIQUE INDEX [UX_MaintenanceQuotes_PendingAssignment] ON [MaintenanceQuotes] ([AssignmentId]) WHERE Status = 'Pending';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MaintenanceQuotes_RequestId_SubmittedAt' AND object_id = OBJECT_ID(N'MaintenanceQuotes'))
    CREATE INDEX [IX_MaintenanceQuotes_RequestId_SubmittedAt] ON [MaintenanceQuotes] ([RequestId], [SubmittedAt]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MaintenanceQuotes_SubmittedBy' AND object_id = OBJECT_ID(N'MaintenanceQuotes'))
    CREATE INDEX [IX_MaintenanceQuotes_SubmittedBy] ON [MaintenanceQuotes] ([SubmittedBy]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MaintenanceQuotes_DecidedBy' AND object_id = OBJECT_ID(N'MaintenanceQuotes'))
    CREATE INDEX [IX_MaintenanceQuotes_DecidedBy] ON [MaintenanceQuotes] ([DecidedBy]);
GO

-- Timeline: quote submitted / approved / rejected (the constraint is replaced; the new definition is the same on a rerun).
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_MaintenanceEvents_Action' AND parent_object_id = OBJECT_ID(N'MaintenanceEvents'))
    ALTER TABLE [MaintenanceEvents] DROP CONSTRAINT [CK_MaintenanceEvents_Action];
GO
ALTER TABLE [MaintenanceEvents] ADD CONSTRAINT [CK_MaintenanceEvents_Action] CHECK (Action IN ('Created', 'Updated',
    'Cancelled', 'Assigned', 'Reassigned', 'AssignmentCancelled', 'Accepted', 'Progress', 'Completed', 'Failed', 'Assessed',
    'QuoteSubmitted', 'QuoteApproved', 'QuoteRejected'));
GO
