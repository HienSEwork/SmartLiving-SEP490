-- V8 FE-10/11/12 Maintenance (owner: AnNCH), FE-13 History & FE-14 Technician (owner: LocTT)
-- Generated from SmartLivingDbContext by scripts/split_migrations.py, then committed.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [Technicians] (
    [Id] uniqueidentifier NOT NULL,
    [OwnerId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NULL,
    [FullName] nvarchar(150) NOT NULL,
    [Phone] nvarchar(20) NOT NULL,
    [Specialty] nvarchar(80) NOT NULL,
    [Rating] decimal(3,2) NULL,
    [Availability] nvarchar(20) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Technicians] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Technicians_Availability] CHECK (Availability IN ('Available', 'Busy', 'Off')),
    CONSTRAINT [CK_Technicians_Rating] CHECK (Rating IS NULL OR (Rating BETWEEN 0 AND 5)),
    CONSTRAINT [CK_Technicians_Status] CHECK (Status IN ('Active', 'Inactive')),
    CONSTRAINT [FK_Technicians_Users_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Technicians_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Technicians_OwnerId] ON [Technicians] ([OwnerId]);
GO
CREATE UNIQUE INDEX [UX_Technicians_UserId] ON [Technicians] ([UserId]) WHERE UserId IS NOT NULL;
GO

CREATE TABLE [MaintenanceRequests] (
    [Id] uniqueidentifier NOT NULL,
    [RequestNo] nvarchar(30) NOT NULL,
    [RoomId] uniqueidentifier NOT NULL,
    [ResidentId] uniqueidentifier NOT NULL,
    [Category] nvarchar(50) NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    [Priority] nvarchar(10) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [PreferredTime] datetime2 NULL,
    [RejectReason] nvarchar(300) NULL,
    [CancelReason] nvarchar(300) NULL,
    [CompletedAt] datetime2 NULL,
    [ClosedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_MaintenanceRequests] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_MaintenanceRequests_Priority] CHECK (Priority IN ('Low', 'Medium', 'High', 'Urgent')),
    CONSTRAINT [CK_MaintenanceRequests_Status] CHECK (Status IN ('Pending', 'Assigned', 'InProgress', 'Completed', 'Closed', 'Rejected', 'Cancelled')),
    CONSTRAINT [FK_MaintenanceRequests_Residents_ResidentId] FOREIGN KEY ([ResidentId]) REFERENCES [Residents] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_MaintenanceRequests_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_MaintenanceRequests_RequestNo] ON [MaintenanceRequests] ([RequestNo]);
GO
CREATE INDEX [IX_MaintenanceRequests_ResidentId] ON [MaintenanceRequests] ([ResidentId]);
GO
CREATE INDEX [IX_MaintenanceRequests_RoomId_Status] ON [MaintenanceRequests] ([RoomId], [Status]);
GO

CREATE TABLE [MaintenanceAttachments] (
    [Id] uniqueidentifier NOT NULL,
    [RequestId] uniqueidentifier NOT NULL,
    [Stage] nvarchar(10) NOT NULL,
    [FileUrl] nvarchar(500) NOT NULL,
    [ContentType] nvarchar(100) NOT NULL,
    [UploadedBy] uniqueidentifier NOT NULL,
    [UploadedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MaintenanceAttachments] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_MaintenanceAttachments_Stage] CHECK (Stage IN ('Report', 'Before', 'After')),
    CONSTRAINT [FK_MaintenanceAttachments_MaintenanceRequests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [MaintenanceRequests] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_MaintenanceAttachments_Users_UploadedBy] FOREIGN KEY ([UploadedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_MaintenanceAttachments_RequestId] ON [MaintenanceAttachments] ([RequestId]);
GO
CREATE INDEX [IX_MaintenanceAttachments_UploadedBy] ON [MaintenanceAttachments] ([UploadedBy]);
GO

CREATE TABLE [MaintenanceAssignments] (
    [Id] uniqueidentifier NOT NULL,
    [RequestId] uniqueidentifier NOT NULL,
    [TechnicianId] uniqueidentifier NOT NULL,
    [AssignedBy] uniqueidentifier NOT NULL,
    [AssignedAt] datetime2 NOT NULL,
    [ScheduledAt] datetime2 NULL,
    [Note] nvarchar(300) NULL,
    [Status] nvarchar(20) NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MaintenanceAssignments] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_MaintenanceAssignments_Status] CHECK (Status IN ('Active', 'Reassigned', 'Cancelled', 'Completed')),
    CONSTRAINT [FK_MaintenanceAssignments_MaintenanceRequests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [MaintenanceRequests] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_MaintenanceAssignments_Technicians_TechnicianId] FOREIGN KEY ([TechnicianId]) REFERENCES [Technicians] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_MaintenanceAssignments_Users_AssignedBy] FOREIGN KEY ([AssignedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_MaintenanceAssignments_AssignedBy] ON [MaintenanceAssignments] ([AssignedBy]);
GO
CREATE INDEX [IX_MaintenanceAssignments_TechnicianId_Status] ON [MaintenanceAssignments] ([TechnicianId], [Status]);
GO
CREATE UNIQUE INDEX [UX_MaintenanceAssignments_ActiveRequest] ON [MaintenanceAssignments] ([RequestId]) WHERE Status = 'Active';
GO

CREATE TABLE [MaintenanceTasks] (
    [Id] uniqueidentifier NOT NULL,
    [AssignmentId] uniqueidentifier NOT NULL,
    [Progress] nvarchar(20) NOT NULL,
    [Note] nvarchar(500) NULL,
    [Result] nvarchar(500) NULL,
    [MaterialCost] decimal(18,2) NULL,
    [LaborCost] decimal(18,2) NULL,
    [StartedAt] datetime2 NULL,
    [CompletedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MaintenanceTasks] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_MaintenanceTasks_Cost] CHECK ((MaterialCost IS NULL OR MaterialCost >= 0) AND (LaborCost IS NULL OR LaborCost >= 0)),
    CONSTRAINT [CK_MaintenanceTasks_Progress] CHECK (Progress IN ('Accepted', 'InProgress', 'Completed', 'Failed')),
    CONSTRAINT [FK_MaintenanceTasks_MaintenanceAssignments_AssignmentId] FOREIGN KEY ([AssignmentId]) REFERENCES [MaintenanceAssignments] ([Id]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_MaintenanceTasks_AssignmentId] ON [MaintenanceTasks] ([AssignmentId]);
GO

CREATE TABLE [MaintenanceAssessments] (
    [Id] uniqueidentifier NOT NULL,
    [RequestId] uniqueidentifier NOT NULL,
    [CostParty] nvarchar(10) NOT NULL,
    [TotalCost] decimal(18,2) NOT NULL,
    [ResidentShare] decimal(18,2) NOT NULL,
    [Note] nvarchar(300) NULL,
    [AssessedBy] uniqueidentifier NOT NULL,
    [AssessedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MaintenanceAssessments] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_MaintenanceAssessments_Cost] CHECK (TotalCost >= 0 AND ResidentShare >= 0 AND ResidentShare <= TotalCost),
    CONSTRAINT [CK_MaintenanceAssessments_CostParty] CHECK (CostParty IN ('Owner', 'Resident', 'Shared')),
    CONSTRAINT [FK_MaintenanceAssessments_MaintenanceRequests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [MaintenanceRequests] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_MaintenanceAssessments_Users_AssessedBy] FOREIGN KEY ([AssessedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_MaintenanceAssessments_AssessedBy] ON [MaintenanceAssessments] ([AssessedBy]);
GO
CREATE UNIQUE INDEX [IX_MaintenanceAssessments_RequestId] ON [MaintenanceAssessments] ([RequestId]);
GO
