-- V9 FE-15..FE-18 Nearby / Provider / Local Service (owner: VinhLT)
-- Generated from SmartLivingDbContext by scripts/split_migrations.py, then committed.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [ServiceCategories] (
    [Id] uniqueidentifier NOT NULL,
    [Code] nvarchar(40) NOT NULL,
    [Name] nvarchar(80) NOT NULL,
    [Icon] nvarchar(80) NULL,
    [SortOrder] int NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_ServiceCategories] PRIMARY KEY ([Id])
);
GO

CREATE UNIQUE INDEX [IX_ServiceCategories_Code] ON [ServiceCategories] ([Code]);
GO

CREATE TABLE [ServiceProviders] (
    [Id] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [BusinessName] nvarchar(150) NOT NULL,
    [TaxCode] nvarchar(20) NULL,
    [Phone] nvarchar(20) NOT NULL,
    [Address] nvarchar(300) NOT NULL,
    [Latitude] decimal(9,6) NULL,
    [Longitude] decimal(9,6) NULL,
    [Description] nvarchar(2000) NULL,
    [LogoUrl] nvarchar(500) NULL,
    [Status] nvarchar(20) NOT NULL,
    [RejectReason] nvarchar(300) NULL,
    [ReviewedBy] uniqueidentifier NULL,
    [ReviewedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ServiceProviders] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ServiceProviders_Latitude] CHECK (Latitude IS NULL OR (Latitude BETWEEN -90 AND 90)),
    CONSTRAINT [CK_ServiceProviders_Longitude] CHECK (Longitude IS NULL OR (Longitude BETWEEN -180 AND 180)),
    CONSTRAINT [CK_ServiceProviders_Status] CHECK (Status IN ('Draft', 'Pending', 'Approved', 'Rejected', 'Suspended')),
    CONSTRAINT [FK_ServiceProviders_Users_ReviewedBy] FOREIGN KEY ([ReviewedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ServiceProviders_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_ServiceProviders_ReviewedBy] ON [ServiceProviders] ([ReviewedBy]);
GO
CREATE UNIQUE INDEX [IX_ServiceProviders_UserId] ON [ServiceProviders] ([UserId]);
GO

CREATE TABLE [LocalServices] (
    [Id] uniqueidentifier NOT NULL,
    [ProviderId] uniqueidentifier NOT NULL,
    [CategoryId] uniqueidentifier NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [PriceFrom] decimal(18,2) NULL,
    [PriceTo] decimal(18,2) NULL,
    [PriceNote] nvarchar(80) NULL,
    [OpeningHours] nvarchar(80) NULL,
    [ImageUrl] nvarchar(500) NULL,
    [PublishStatus] nvarchar(20) NOT NULL,
    [IsActive] bit NOT NULL,
    [PublishedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_LocalServices] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_LocalServices_Price] CHECK ((PriceFrom IS NULL OR PriceFrom >= 0) AND (PriceTo IS NULL OR PriceFrom IS NULL OR PriceTo >= PriceFrom)),
    CONSTRAINT [CK_LocalServices_PublishStatus] CHECK (PublishStatus IN ('Draft', 'Pending', 'Published', 'Unpublished', 'Rejected')),
    CONSTRAINT [FK_LocalServices_ServiceCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [ServiceCategories] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LocalServices_ServiceProviders_ProviderId] FOREIGN KEY ([ProviderId]) REFERENCES [ServiceProviders] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_LocalServices_CategoryId_PublishStatus] ON [LocalServices] ([CategoryId], [PublishStatus]);
GO
CREATE INDEX [IX_LocalServices_ProviderId] ON [LocalServices] ([ProviderId]);
GO
