-- FE-14: one technician login can work for several property owners. Each owner keeps their own roster entry, so the login
-- is unique per owner instead of across the whole table. A technician who already has an account now accepts or declines an
-- invitation after signing in, which adds the 'Declined' status. Every step is guarded so a rerun changes nothing.
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Technicians_UserId' AND object_id = OBJECT_ID(N'Technicians'))
    DROP INDEX [UX_Technicians_UserId] ON [Technicians];
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Technicians_OwnerId_UserId' AND object_id = OBJECT_ID(N'Technicians'))
    CREATE UNIQUE INDEX [UX_Technicians_OwnerId_UserId] ON [Technicians] ([OwnerId], [UserId]) WHERE UserId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Technicians_UserId' AND object_id = OBJECT_ID(N'Technicians'))
    CREATE INDEX [IX_Technicians_UserId] ON [Technicians] ([UserId]);
GO
IF COL_LENGTH(N'TechnicianInvitations', N'DeclinedAt') IS NULL
    ALTER TABLE [TechnicianInvitations] ADD [DeclinedAt] datetime2 NULL;
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_TechnicianInvitations_Status' AND parent_object_id = OBJECT_ID(N'TechnicianInvitations'))
    ALTER TABLE [TechnicianInvitations] DROP CONSTRAINT [CK_TechnicianInvitations_Status];
GO
ALTER TABLE [TechnicianInvitations] ADD CONSTRAINT [CK_TechnicianInvitations_Status]
    CHECK (Status IN ('Pending', 'Accepted', 'Declined', 'Revoked'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TechnicianInvitations_Email' AND object_id = OBJECT_ID(N'TechnicianInvitations'))
    CREATE INDEX [IX_TechnicianInvitations_Email] ON [TechnicianInvitations] ([Email]);
GO
