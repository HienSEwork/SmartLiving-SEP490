-- FE-14: an owner invites a technician of their roster to create their own login. The technician opens a one-time link
-- (7 days) and sets the password; only the SHA-256 hash of the token is stored. Guarded so a rerun changes nothing.
IF OBJECT_ID(N'TechnicianInvitations', N'U') IS NULL
BEGIN
    CREATE TABLE [TechnicianInvitations] (
        [Id] uniqueidentifier NOT NULL,
        [TechnicianId] uniqueidentifier NOT NULL,
        [Email] nvarchar(254) NOT NULL,
        [TokenHash] nvarchar(64) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [InvitedBy] uniqueidentifier NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [AcceptedAt] datetime2 NULL,
        [AcceptedUserId] uniqueidentifier NULL,
        [RevokedAt] datetime2 NULL,
        CONSTRAINT [PK_TechnicianInvitations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TechnicianInvitations_Status] CHECK (Status IN ('Pending', 'Accepted', 'Revoked')),
        CONSTRAINT [FK_TechnicianInvitations_Technicians_TechnicianId] FOREIGN KEY ([TechnicianId]) REFERENCES [Technicians] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TechnicianInvitations_Users_InvitedBy] FOREIGN KEY ([InvitedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TechnicianInvitations_Users_AcceptedUserId] FOREIGN KEY ([AcceptedUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TechnicianInvitations_TokenHash' AND object_id = OBJECT_ID(N'TechnicianInvitations'))
    CREATE UNIQUE INDEX [IX_TechnicianInvitations_TokenHash] ON [TechnicianInvitations] ([TokenHash]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_TechnicianInvitations_PendingTechnician' AND object_id = OBJECT_ID(N'TechnicianInvitations'))
    CREATE UNIQUE INDEX [UX_TechnicianInvitations_PendingTechnician] ON [TechnicianInvitations] ([TechnicianId]) WHERE Status = 'Pending';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TechnicianInvitations_InvitedBy' AND object_id = OBJECT_ID(N'TechnicianInvitations'))
    CREATE INDEX [IX_TechnicianInvitations_InvitedBy] ON [TechnicianInvitations] ([InvitedBy]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TechnicianInvitations_AcceptedUserId' AND object_id = OBJECT_ID(N'TechnicianInvitations'))
    CREATE INDEX [IX_TechnicianInvitations_AcceptedUserId] ON [TechnicianInvitations] ([AcceptedUserId]);
GO
