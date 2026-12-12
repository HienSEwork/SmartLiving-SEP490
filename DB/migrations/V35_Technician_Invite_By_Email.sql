-- FE-14: the owner adds a technician by email only. The invitation now belongs to the owner, and the roster entry is created
-- when the technician accepts, with the name, phone and specialty from the technician's own profile. Invitations sent for an
-- entry that already exists (entries added before this change, still without a login) keep their TechnicianId.
-- Existing data is kept: OwnerId is filled from the roster entry of each invitation. Every step is guarded so a rerun changes nothing.
IF COL_LENGTH(N'TechnicianInvitations', N'OwnerId') IS NULL
    ALTER TABLE [TechnicianInvitations] ADD [OwnerId] uniqueidentifier NULL;
GO
UPDATE i SET i.[OwnerId] = t.[OwnerId]
FROM [TechnicianInvitations] i
JOIN [Technicians] t ON t.[Id] = i.[TechnicianId]
WHERE i.[OwnerId] IS NULL;
GO
-- An owner may have invited the same email for two old entries: keep only the newest pending one.
UPDATE i SET i.[Status] = 'Revoked', i.[RevokedAt] = SYSUTCDATETIME()
FROM [TechnicianInvitations] i
WHERE i.[Status] = 'Pending'
  AND EXISTS (SELECT 1 FROM [TechnicianInvitations] n
              WHERE n.[Status] = 'Pending' AND n.[OwnerId] = i.[OwnerId] AND n.[Email] = i.[Email]
                AND (n.[CreatedAt] > i.[CreatedAt] OR (n.[CreatedAt] = i.[CreatedAt] AND n.[Id] > i.[Id])));
GO
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'TechnicianInvitations') AND name = N'OwnerId' AND is_nullable = 1)
    ALTER TABLE [TechnicianInvitations] ALTER COLUMN [OwnerId] uniqueidentifier NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TechnicianInvitations_Users_OwnerId')
    ALTER TABLE [TechnicianInvitations] ADD CONSTRAINT [FK_TechnicianInvitations_Users_OwnerId]
        FOREIGN KEY ([OwnerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_TechnicianInvitations_PendingOwnerEmail' AND object_id = OBJECT_ID(N'TechnicianInvitations'))
    CREATE UNIQUE INDEX [UX_TechnicianInvitations_PendingOwnerEmail] ON [TechnicianInvitations] ([OwnerId], [Email]) WHERE Status = 'Pending';
GO
-- TechnicianId becomes optional. The index and the foreign key on it are rebuilt around the change; the "one pending
-- invitation per entry" index must skip NULL, otherwise two new invitations of different emails would collide.
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'TechnicianInvitations') AND name = N'TechnicianId' AND is_nullable = 0)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_TechnicianInvitations_PendingTechnician' AND object_id = OBJECT_ID(N'TechnicianInvitations'))
        DROP INDEX [UX_TechnicianInvitations_PendingTechnician] ON [TechnicianInvitations];
    IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TechnicianInvitations_Technicians_TechnicianId')
        ALTER TABLE [TechnicianInvitations] DROP CONSTRAINT [FK_TechnicianInvitations_Technicians_TechnicianId];
    ALTER TABLE [TechnicianInvitations] ALTER COLUMN [TechnicianId] uniqueidentifier NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TechnicianInvitations_Technicians_TechnicianId')
    ALTER TABLE [TechnicianInvitations] ADD CONSTRAINT [FK_TechnicianInvitations_Technicians_TechnicianId]
        FOREIGN KEY ([TechnicianId]) REFERENCES [Technicians] ([Id]) ON DELETE NO ACTION;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_TechnicianInvitations_PendingTechnician' AND object_id = OBJECT_ID(N'TechnicianInvitations'))
    CREATE UNIQUE INDEX [UX_TechnicianInvitations_PendingTechnician] ON [TechnicianInvitations] ([TechnicianId])
        WHERE Status = 'Pending' AND TechnicianId IS NOT NULL;
GO
