-- V6 FE-07 Electricity, FE-08 Water, FE-09 Utility Billing (owner: PhucNV)
-- Generated from SmartLivingDbContext by scripts/split_migrations.py, then committed.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [UtilityTariffs] (
    [Id] uniqueidentifier NOT NULL,
    [MiniHouseId] uniqueidentifier NOT NULL,
    [UtilityType] nvarchar(20) NOT NULL,
    [UnitPrice] decimal(18,2) NOT NULL,
    [Unit] nvarchar(10) NOT NULL,
    [EffectiveFrom] date NOT NULL,
    [EffectiveTo] date NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_UtilityTariffs] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_UtilityTariffs_Dates] CHECK (EffectiveTo IS NULL OR EffectiveTo >= EffectiveFrom),
    CONSTRAINT [CK_UtilityTariffs_UnitPrice] CHECK (UnitPrice >= 0),
    CONSTRAINT [CK_UtilityTariffs_UtilityType] CHECK (UtilityType IN ('Electricity', 'Water')),
    CONSTRAINT [FK_UtilityTariffs_MiniHouses_MiniHouseId] FOREIGN KEY ([MiniHouseId]) REFERENCES [MiniHouses] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UtilityTariffs_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_UtilityTariffs_CreatedBy] ON [UtilityTariffs] ([CreatedBy]);
GO
CREATE UNIQUE INDEX [IX_UtilityTariffs_MiniHouseId_UtilityType_EffectiveFrom] ON [UtilityTariffs] ([MiniHouseId], [UtilityType], [EffectiveFrom]);
GO

CREATE TABLE [MeterReadings] (
    [Id] uniqueidentifier NOT NULL,
    [RoomId] uniqueidentifier NOT NULL,
    [UtilityType] nvarchar(20) NOT NULL,
    [PeriodMonth] nchar(7) NOT NULL,
    [ReadingKind] nvarchar(20) NOT NULL,
    [PreviousIndex] decimal(12,2) NOT NULL,
    [CurrentIndex] decimal(12,2) NOT NULL,
    [PhotoUrl] nvarchar(500) NULL,
    [Note] nvarchar(300) NULL,
    [IsBilled] bit NOT NULL,
    [RecordedBy] uniqueidentifier NOT NULL,
    [RecordedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MeterReadings] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_MeterReadings_Index] CHECK (PreviousIndex >= 0 AND CurrentIndex >= PreviousIndex),
    CONSTRAINT [CK_MeterReadings_PeriodMonth] CHECK (PeriodMonth LIKE '____-__'),
    CONSTRAINT [CK_MeterReadings_ReadingKind] CHECK (ReadingKind IN ('Periodic', 'Starting', 'Closing')),
    CONSTRAINT [CK_MeterReadings_UtilityType] CHECK (UtilityType IN ('Electricity', 'Water')),
    CONSTRAINT [FK_MeterReadings_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_MeterReadings_Users_RecordedBy] FOREIGN KEY ([RecordedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_MeterReadings_RecordedBy] ON [MeterReadings] ([RecordedBy]);
GO
CREATE UNIQUE INDEX [IX_MeterReadings_RoomId_UtilityType_PeriodMonth_ReadingKind] ON [MeterReadings] ([RoomId], [UtilityType], [PeriodMonth], [ReadingKind]);
GO

CREATE TABLE [Invoices] (
    [Id] uniqueidentifier NOT NULL,
    [InvoiceNo] nvarchar(30) NOT NULL,
    [RoomId] uniqueidentifier NOT NULL,
    [OccupancyId] uniqueidentifier NULL,
    [PeriodMonth] nchar(7) NOT NULL,
    [SubtotalAmount] decimal(18,2) NOT NULL,
    [AdjustmentAmount] decimal(18,2) NOT NULL,
    [TotalAmount] decimal(18,2) NOT NULL,
    [DueDate] date NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [VoidReason] nvarchar(300) NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [IssuedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Invoices] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Invoices_Amounts] CHECK (SubtotalAmount >= 0 AND TotalAmount >= 0),
    CONSTRAINT [CK_Invoices_PeriodMonth] CHECK (PeriodMonth LIKE '____-__'),
    CONSTRAINT [CK_Invoices_Status] CHECK (Status IN ('Draft', 'Issued', 'Paid', 'Void')),
    CONSTRAINT [FK_Invoices_Occupancies_OccupancyId] FOREIGN KEY ([OccupancyId]) REFERENCES [Occupancies] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Invoices_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Invoices_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Invoices_CreatedBy] ON [Invoices] ([CreatedBy]);
GO
CREATE UNIQUE INDEX [IX_Invoices_InvoiceNo] ON [Invoices] ([InvoiceNo]);
GO
CREATE INDEX [IX_Invoices_OccupancyId] ON [Invoices] ([OccupancyId]);
GO
CREATE UNIQUE INDEX [UX_Invoices_RoomPeriod] ON [Invoices] ([RoomId], [PeriodMonth]) WHERE Status <> 'Void';
GO

CREATE TABLE [InvoiceItems] (
    [Id] uniqueidentifier NOT NULL,
    [InvoiceId] uniqueidentifier NOT NULL,
    [MeterReadingId] uniqueidentifier NULL,
    [ItemType] nvarchar(20) NOT NULL,
    [Description] nvarchar(200) NOT NULL,
    [Quantity] decimal(12,2) NOT NULL,
    [UnitPrice] decimal(18,2) NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_InvoiceItems] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_InvoiceItems_ItemType] CHECK (ItemType IN ('Electricity', 'Water', 'Service', 'Adjustment')),
    CONSTRAINT [CK_InvoiceItems_Quantity] CHECK (Quantity >= 0 AND UnitPrice >= 0),
    CONSTRAINT [FK_InvoiceItems_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_InvoiceItems_MeterReadings_MeterReadingId] FOREIGN KEY ([MeterReadingId]) REFERENCES [MeterReadings] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_InvoiceItems_InvoiceId] ON [InvoiceItems] ([InvoiceId]);
GO
CREATE UNIQUE INDEX [UX_InvoiceItems_MeterReading] ON [InvoiceItems] ([MeterReadingId]) WHERE MeterReadingId IS NOT NULL;
GO
