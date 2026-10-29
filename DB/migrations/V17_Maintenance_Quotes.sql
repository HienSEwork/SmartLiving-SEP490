-- FE-11/FE-12: the technician's quote is agreed with the owner before the repair (materials + labour), so the price is
-- not disputed after the work. The owner may require a quote and set a cost limit when assigning.
ALTER TABLE [MaintenanceAssignments] ADD
    [QuoteRequired] bit NOT NULL CONSTRAINT [DF_MaintenanceAssignments_QuoteRequired] DEFAULT CAST(0 AS bit),
    [CostLimit] decimal(18,2) NULL;
GO
ALTER TABLE [MaintenanceAssignments] ADD CONSTRAINT [CK_MaintenanceAssignments_CostLimit]
    CHECK (CostLimit IS NULL OR CostLimit >= 0);
GO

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
GO
CREATE UNIQUE INDEX [UX_MaintenanceQuotes_PendingAssignment] ON [MaintenanceQuotes] ([AssignmentId]) WHERE Status = 'Pending';
GO
CREATE INDEX [IX_MaintenanceQuotes_RequestId_SubmittedAt] ON [MaintenanceQuotes] ([RequestId], [SubmittedAt]);
GO
CREATE INDEX [IX_MaintenanceQuotes_SubmittedBy] ON [MaintenanceQuotes] ([SubmittedBy]);
GO
CREATE INDEX [IX_MaintenanceQuotes_DecidedBy] ON [MaintenanceQuotes] ([DecidedBy]);
GO

-- Timeline: quote submitted / approved / rejected.
ALTER TABLE [MaintenanceEvents] DROP CONSTRAINT [CK_MaintenanceEvents_Action];
GO
ALTER TABLE [MaintenanceEvents] ADD CONSTRAINT [CK_MaintenanceEvents_Action] CHECK (Action IN ('Created', 'Updated',
    'Cancelled', 'Assigned', 'Reassigned', 'AssignmentCancelled', 'Accepted', 'Progress', 'Completed', 'Failed', 'Assessed',
    'QuoteSubmitted', 'QuoteApproved', 'QuoteRejected'));
GO
