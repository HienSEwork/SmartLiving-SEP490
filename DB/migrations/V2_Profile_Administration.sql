-- V2 FE-02 Profile (owner: LocTT), FE-20 System Administration (owner: HienNN)
-- Generated from SmartLivingDbContext by scripts/split_migrations.py, then committed.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [UserProfiles] (
    [UserId] uniqueidentifier NOT NULL,
    [AvatarUrl] nvarchar(500) NULL,
    [DateOfBirth] date NULL,
    [Gender] nvarchar(10) NULL,
    [Address] nvarchar(300) NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_UserProfiles] PRIMARY KEY ([UserId]),
    CONSTRAINT [CK_UserProfiles_Gender] CHECK (Gender IS NULL OR Gender IN ('Male', 'Female', 'Other')),
    CONSTRAINT [FK_UserProfiles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [IdentityDocuments] (
    [Id] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [DocType] nvarchar(20) NOT NULL,
    [FileUrl] nvarchar(500) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [ReviewedBy] uniqueidentifier NULL,
    [ReviewedAt] datetime2 NULL,
    [UploadedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_IdentityDocuments] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_IdentityDocuments_DocType] CHECK (DocType IN ('IdCard', 'Passport', 'StudentCard', 'Other')),
    CONSTRAINT [CK_IdentityDocuments_Status] CHECK (Status IN ('Uploaded', 'Reviewed', 'Rejected')),
    CONSTRAINT [FK_IdentityDocuments_Users_ReviewedBy] FOREIGN KEY ([ReviewedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_IdentityDocuments_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_IdentityDocuments_ReviewedBy] ON [IdentityDocuments] ([ReviewedBy]);
GO
CREATE INDEX [IX_IdentityDocuments_UserId] ON [IdentityDocuments] ([UserId]);
GO

CREATE TABLE [AuditLogs] (
    [Id] uniqueidentifier NOT NULL,
    [ActorUserId] uniqueidentifier NULL,
    [Action] nvarchar(80) NOT NULL,
    [EntityName] nvarchar(80) NOT NULL,
    [EntityId] nvarchar(64) NOT NULL,
    [Detail] nvarchar(max) NULL,
    [IpAddress] nvarchar(45) NULL,
    [CorrelationId] nvarchar(64) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AuditLogs_Users_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_AuditLogs_ActorUserId] ON [AuditLogs] ([ActorUserId]);
GO
CREATE INDEX [IX_AuditLogs_CreatedAt] ON [AuditLogs] ([CreatedAt]);
GO
CREATE INDEX [IX_AuditLogs_EntityName_EntityId] ON [AuditLogs] ([EntityName], [EntityId]);
GO
