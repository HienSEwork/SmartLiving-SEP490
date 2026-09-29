-- V1 FE-01 Authentication (owner: HienNN)
-- Generated from SmartLivingDbContext by scripts/split_migrations.py, then committed.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [Roles] (
    [Id] uniqueidentifier NOT NULL,
    [Code] nvarchar(40) NOT NULL,
    [Name] nvarchar(80) NOT NULL,
    [Description] nvarchar(300) NULL,
    CONSTRAINT [PK_Roles] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Roles_Code] UNIQUE ([Code])
);
GO

INSERT INTO [Roles] ([Id], [Code], [Description], [Name])
VALUES ('10000000-0000-0000-0000-000000000001', N'ADMIN', N'Operates the platform, verifies Mini-Houses and providers.', N'Administrator'),
('10000000-0000-0000-0000-000000000002', N'OWNER', N'Manages Mini-Houses, rooms, residents, bills and maintenance.', N'Property Owner'),
('10000000-0000-0000-0000-000000000003', N'RESIDENT', N'Rents a room, pays dues and reports maintenance issues.', N'Resident'),
('10000000-0000-0000-0000-000000000004', N'TECHNICIAN', N'Performs assigned maintenance tasks.', N'Technician'),
('10000000-0000-0000-0000-000000000005', N'PROVIDER', N'Publishes nearby services for residents.', N'Local Service Provider');
GO

CREATE TABLE [Users] (
    [Id] uniqueidentifier NOT NULL,
    [Email] nvarchar(254) NOT NULL,
    [DisplayName] nvarchar(150) NOT NULL,
    [Phone] nvarchar(20) NULL,
    [Role] nvarchar(40) NOT NULL,
    [PasswordHash] nvarchar(255) NOT NULL,
    [Status] nvarchar(30) NOT NULL,
    [EmailVerifiedAt] datetime2 NULL,
    [LastLoginAt] datetime2 NULL,
    [LockedAt] datetime2 NULL,
    [LockReason] nvarchar(300) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Users_Status] CHECK (Status IN ('UNVERIFIED', 'ACTIVE', 'LOCKED')),
    CONSTRAINT [FK_Users_Roles_Role] FOREIGN KEY ([Role]) REFERENCES [Roles] ([Code]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
GO
CREATE INDEX [IX_Users_Role] ON [Users] ([Role]);
GO

CREATE TABLE [AuthOtps] (
    [Id] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [Purpose] nvarchar(30) NOT NULL,
    [CodeHash] nvarchar(64) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ExpiresAt] datetime2 NOT NULL,
    [ConsumedAt] datetime2 NULL,
    [FailedAttempts] int NOT NULL,
    CONSTRAINT [PK_AuthOtps] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AuthOtps_Purpose] CHECK (Purpose IN ('EMAIL_VERIFICATION', 'PASSWORD_RESET')),
    CONSTRAINT [FK_AuthOtps_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_AuthOtps_UserId_Purpose_CreatedAt] ON [AuthOtps] ([UserId], [Purpose], [CreatedAt]);
GO

CREATE TABLE [RefreshTokens] (
    [Id] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [TokenHash] nvarchar(64) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ExpiresAt] datetime2 NOT NULL,
    [RevokedAt] datetime2 NULL,
    [ReplacedByTokenId] uniqueidentifier NULL,
    CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RefreshTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);
GO

CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
GO
CREATE INDEX [IX_RefreshTokens_UserId] ON [RefreshTokens] ([UserId]);
GO
