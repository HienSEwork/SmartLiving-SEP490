-- V3 FE-03 Mini-House (owner: HienNN), FE-04 Room (owner: VinhLT)
-- Generated from SmartLivingDbContext by scripts/split_migrations.py, then committed.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [MiniHouses] (
    [Id] uniqueidentifier NOT NULL,
    [OwnerId] uniqueidentifier NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [Address] nvarchar(300) NOT NULL,
    [Ward] nvarchar(100) NULL,
    [District] nvarchar(100) NULL,
    [City] nvarchar(100) NULL,
    [Latitude] decimal(9,6) NULL,
    [Longitude] decimal(9,6) NULL,
    [Description] nvarchar(2000) NULL,
    [VerificationStatus] nvarchar(20) NOT NULL,
    [RejectReason] nvarchar(300) NULL,
    [VerifiedBy] uniqueidentifier NULL,
    [VerifiedAt] datetime2 NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MiniHouses] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_MiniHouses_Latitude] CHECK (Latitude IS NULL OR (Latitude BETWEEN -90 AND 90)),
    CONSTRAINT [CK_MiniHouses_Longitude] CHECK (Longitude IS NULL OR (Longitude BETWEEN -180 AND 180)),
    CONSTRAINT [CK_MiniHouses_Status] CHECK (Status IN ('Active', 'Inactive')),
    CONSTRAINT [CK_MiniHouses_VerificationStatus] CHECK (VerificationStatus IN ('Draft', 'Pending', 'Verified', 'Rejected')),
    CONSTRAINT [FK_MiniHouses_Users_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_MiniHouses_Users_VerifiedBy] FOREIGN KEY ([VerifiedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_MiniHouses_OwnerId_Name] ON [MiniHouses] ([OwnerId], [Name]);
GO
CREATE INDEX [IX_MiniHouses_VerifiedBy] ON [MiniHouses] ([VerifiedBy]);
GO

CREATE TABLE [MiniHouseDocuments] (
    [Id] uniqueidentifier NOT NULL,
    [MiniHouseId] uniqueidentifier NOT NULL,
    [Kind] nvarchar(30) NOT NULL,
    [FileUrl] nvarchar(500) NOT NULL,
    [UploadedBy] uniqueidentifier NOT NULL,
    [UploadedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MiniHouseDocuments] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_MiniHouseDocuments_Kind] CHECK (Kind IN ('Ownership', 'BusinessLicense', 'FireSafety', 'Other')),
    CONSTRAINT [FK_MiniHouseDocuments_MiniHouses_MiniHouseId] FOREIGN KEY ([MiniHouseId]) REFERENCES [MiniHouses] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_MiniHouseDocuments_Users_UploadedBy] FOREIGN KEY ([UploadedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_MiniHouseDocuments_MiniHouseId] ON [MiniHouseDocuments] ([MiniHouseId]);
GO
CREATE INDEX [IX_MiniHouseDocuments_UploadedBy] ON [MiniHouseDocuments] ([UploadedBy]);
GO

CREATE TABLE [Rooms] (
    [Id] uniqueidentifier NOT NULL,
    [MiniHouseId] uniqueidentifier NOT NULL,
    [RoomCode] nvarchar(30) NOT NULL,
    [Floor] int NULL,
    [Area] decimal(8,2) NULL,
    [MonthlyPrice] decimal(18,2) NOT NULL,
    [Capacity] int NOT NULL,
    [ElectricMeterCode] nvarchar(50) NULL,
    [WaterMeterCode] nvarchar(50) NULL,
    [Description] nvarchar(1000) NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Rooms] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Rooms_Area] CHECK (Area IS NULL OR Area > 0),
    CONSTRAINT [CK_Rooms_Capacity] CHECK (Capacity BETWEEN 1 AND 20),
    CONSTRAINT [CK_Rooms_MonthlyPrice] CHECK (MonthlyPrice >= 0),
    CONSTRAINT [CK_Rooms_Status] CHECK (Status IN ('Vacant', 'Occupied', 'Maintenance', 'Inactive')),
    CONSTRAINT [FK_Rooms_MiniHouses_MiniHouseId] FOREIGN KEY ([MiniHouseId]) REFERENCES [MiniHouses] ([Id]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_Rooms_MiniHouseId_RoomCode] ON [Rooms] ([MiniHouseId], [RoomCode]);
GO
