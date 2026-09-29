-- V11 FE-21 AI diagnosis and anomaly alerts (owner: AnNCH)
-- Generated from SmartLivingDbContext by scripts/split_migrations.py, then committed.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [AiDiagnoses] (
    [Id] uniqueidentifier NOT NULL,
    [ResidentId] uniqueidentifier NOT NULL,
    [RoomId] uniqueidentifier NOT NULL,
    [RequestId] uniqueidentifier NULL,
    [ImageUrl] nvarchar(500) NOT NULL,
    [EquipmentType] nvarchar(80) NULL,
    [FaultLabel] nvarchar(100) NULL,
    [Confidence] decimal(5,4) NULL,
    [Guidance] nvarchar(4000) NULL,
    [ModelVersion] nvarchar(50) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_AiDiagnoses] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AiDiagnoses_Confidence] CHECK (Confidence IS NULL OR (Confidence BETWEEN 0 AND 1)),
    CONSTRAINT [FK_AiDiagnoses_MaintenanceRequests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [MaintenanceRequests] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AiDiagnoses_Residents_ResidentId] FOREIGN KEY ([ResidentId]) REFERENCES [Residents] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AiDiagnoses_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_AiDiagnoses_RequestId] ON [AiDiagnoses] ([RequestId]);
GO
CREATE INDEX [IX_AiDiagnoses_ResidentId_CreatedAt] ON [AiDiagnoses] ([ResidentId], [CreatedAt]);
GO
CREATE INDEX [IX_AiDiagnoses_RoomId] ON [AiDiagnoses] ([RoomId]);
GO

CREATE TABLE [AiAnomalyAlerts] (
    [Id] uniqueidentifier NOT NULL,
    [RoomId] uniqueidentifier NOT NULL,
    [MeterReadingId] uniqueidentifier NOT NULL,
    [UtilityType] nvarchar(20) NOT NULL,
    [BaselineValue] decimal(12,2) NOT NULL,
    [CurrentValue] decimal(12,2) NOT NULL,
    [DeviationPercent] decimal(7,2) NOT NULL,
    [Severity] nvarchar(10) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [AcknowledgedBy] uniqueidentifier NULL,
    [AcknowledgedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_AiAnomalyAlerts] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AiAnomalyAlerts_Severity] CHECK (Severity IN ('Low', 'Medium', 'High')),
    CONSTRAINT [CK_AiAnomalyAlerts_Status] CHECK (Status IN ('Open', 'Acknowledged', 'Dismissed')),
    CONSTRAINT [CK_AiAnomalyAlerts_UtilityType] CHECK (UtilityType IN ('Electricity', 'Water')),
    CONSTRAINT [FK_AiAnomalyAlerts_MeterReadings_MeterReadingId] FOREIGN KEY ([MeterReadingId]) REFERENCES [MeterReadings] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AiAnomalyAlerts_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AiAnomalyAlerts_Users_AcknowledgedBy] FOREIGN KEY ([AcknowledgedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_AiAnomalyAlerts_AcknowledgedBy] ON [AiAnomalyAlerts] ([AcknowledgedBy]);
GO
CREATE UNIQUE INDEX [IX_AiAnomalyAlerts_MeterReadingId] ON [AiAnomalyAlerts] ([MeterReadingId]);
GO
CREATE INDEX [IX_AiAnomalyAlerts_RoomId_Status] ON [AiAnomalyAlerts] ([RoomId], [Status]);
GO
