-- V12 FE-10..FE-14 Maintenance workflow (owner: PhucNV)
-- Task acceptance (Accepted request status, Assigned/Cancelled task progress), failed-outcome reason,
-- and the request timeline (who did what and when) with progress photos linked to timeline entries.

ALTER TABLE [MaintenanceRequests] DROP CONSTRAINT [CK_MaintenanceRequests_Status];
GO
ALTER TABLE [MaintenanceRequests] ADD CONSTRAINT [CK_MaintenanceRequests_Status]
    CHECK (Status IN ('Pending', 'Assigned', 'Accepted', 'InProgress', 'Completed', 'Closed', 'Rejected', 'Cancelled'));
GO

ALTER TABLE [MaintenanceTasks] DROP CONSTRAINT [CK_MaintenanceTasks_Progress];
GO
ALTER TABLE [MaintenanceTasks] ADD CONSTRAINT [CK_MaintenanceTasks_Progress]
    CHECK (Progress IN ('Assigned', 'Accepted', 'InProgress', 'Completed', 'Failed', 'Cancelled'));
GO
ALTER TABLE [MaintenanceTasks] ADD [FailureReason] nvarchar(500) NULL;
GO

CREATE TABLE [MaintenanceEvents] (
    [Id] uniqueidentifier NOT NULL,
    [RequestId] uniqueidentifier NOT NULL,
    [AssignmentId] uniqueidentifier NULL,
    [Action] nvarchar(30) NOT NULL,
    [FromStatus] nvarchar(20) NULL,
    [ToStatus] nvarchar(20) NULL,
    [Note] nvarchar(1000) NULL,
    [ActorUserId] uniqueidentifier NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MaintenanceEvents] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_MaintenanceEvents_Action] CHECK (Action IN ('Created', 'Updated', 'Cancelled', 'Assigned', 'Reassigned', 'AssignmentCancelled', 'Accepted', 'Progress', 'Completed', 'Failed', 'Assessed')),
    CONSTRAINT [FK_MaintenanceEvents_MaintenanceRequests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [MaintenanceRequests] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_MaintenanceEvents_MaintenanceAssignments_AssignmentId] FOREIGN KEY ([AssignmentId]) REFERENCES [MaintenanceAssignments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_MaintenanceEvents_Users_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_MaintenanceEvents_RequestId_CreatedAt] ON [MaintenanceEvents] ([RequestId], [CreatedAt]);
GO
CREATE INDEX [IX_MaintenanceEvents_AssignmentId] ON [MaintenanceEvents] ([AssignmentId]);
GO
CREATE INDEX [IX_MaintenanceEvents_ActorUserId] ON [MaintenanceEvents] ([ActorUserId]);
GO

ALTER TABLE [MaintenanceAttachments] ADD [EventId] uniqueidentifier NULL;
GO
ALTER TABLE [MaintenanceAttachments] ADD CONSTRAINT [FK_MaintenanceAttachments_MaintenanceEvents_EventId]
    FOREIGN KEY ([EventId]) REFERENCES [MaintenanceEvents] ([Id]) ON DELETE NO ACTION;
GO
CREATE INDEX [IX_MaintenanceAttachments_EventId] ON [MaintenanceAttachments] ([EventId]);
GO
