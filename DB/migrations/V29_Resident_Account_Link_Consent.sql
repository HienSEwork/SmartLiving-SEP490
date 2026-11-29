-- FE-05 / BR-05 / BR-09: an owner can only propose linking a resident record to an app account. The account is kept in
-- PendingUserId until its holder accepts in the app; only then is it moved to UserId, which is what grants access to
-- the tenancy and lets the owner see the holder's identity documents. Links made before this script stay accepted.
-- Guarded so a rerun changes nothing.
IF COL_LENGTH(N'Residents', N'PendingUserId') IS NULL
BEGIN
    ALTER TABLE [Residents] ADD
        [PendingUserId] uniqueidentifier NULL,
        [LinkRequestedAt] datetime2 NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Residents_Users_PendingUserId')
    ALTER TABLE [Residents] ADD CONSTRAINT [FK_Residents_Users_PendingUserId]
        FOREIGN KEY ([PendingUserId]) REFERENCES [Users] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Residents_PendingUserId' AND object_id = OBJECT_ID(N'Residents'))
    CREATE INDEX [IX_Residents_PendingUserId] ON [Residents] ([PendingUserId]);
GO
