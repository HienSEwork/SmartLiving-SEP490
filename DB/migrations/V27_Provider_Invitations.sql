-- FE-17: a new service provider profile needs a one-time invitation code issued by an administrator or by an owner with a
-- verified Mini-House, so every station is vouched for by someone accountable. Profiles created before this keep no
-- inviter. Guarded so a rerun changes nothing.
IF OBJECT_ID(N'ProviderInvitations', N'U') IS NULL
BEGIN
    CREATE TABLE [ProviderInvitations] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(12) NOT NULL,
        [InvitedBy] uniqueidentifier NOT NULL,
        [Note] nvarchar(150) NULL,
        [Status] nvarchar(20) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [UsedByProviderId] uniqueidentifier NULL,
        [UsedAt] datetime2 NULL,
        CONSTRAINT [PK_ProviderInvitations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ProviderInvitations_Status] CHECK (Status IN ('Pending', 'Accepted', 'Revoked')),
        CONSTRAINT [FK_ProviderInvitations_Users_InvitedBy] FOREIGN KEY ([InvitedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProviderInvitations_ServiceProviders_UsedByProviderId] FOREIGN KEY ([UsedByProviderId]) REFERENCES [ServiceProviders] ([Id]) ON DELETE NO ACTION
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProviderInvitations_Code' AND object_id = OBJECT_ID(N'ProviderInvitations'))
    CREATE UNIQUE INDEX [IX_ProviderInvitations_Code] ON [ProviderInvitations] ([Code]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProviderInvitations_InvitedBy' AND object_id = OBJECT_ID(N'ProviderInvitations'))
    CREATE INDEX [IX_ProviderInvitations_InvitedBy] ON [ProviderInvitations] ([InvitedBy]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProviderInvitations_UsedByProviderId' AND object_id = OBJECT_ID(N'ProviderInvitations'))
    CREATE INDEX [IX_ProviderInvitations_UsedByProviderId] ON [ProviderInvitations] ([UsedByProviderId]);
GO
IF COL_LENGTH(N'ServiceProviders', N'InvitedBy') IS NULL
    ALTER TABLE [ServiceProviders] ADD [InvitedBy] uniqueidentifier NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ServiceProviders_Users_InvitedBy')
    ALTER TABLE [ServiceProviders] ADD CONSTRAINT [FK_ServiceProviders_Users_InvitedBy]
        FOREIGN KEY ([InvitedBy]) REFERENCES [Users] ([Id]);
GO
