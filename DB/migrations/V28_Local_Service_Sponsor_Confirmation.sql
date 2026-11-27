-- FE-18: a station invited by an owner (FE-17 invitation) needs that owner to confirm each listing it submits before an
-- administrator reviews it. Adds the AwaitingSponsor status and records who confirmed and when. Existing listings keep
-- their status. Guarded so a rerun changes nothing.
IF COL_LENGTH(N'LocalServices', N'SponsorConfirmedBy') IS NULL
BEGIN
    ALTER TABLE [LocalServices] ADD
        [SponsorConfirmedBy] uniqueidentifier NULL,
        [SponsorConfirmedAt] datetime2 NULL;
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_LocalServices_PublishStatus' AND parent_object_id = OBJECT_ID(N'LocalServices'))
    ALTER TABLE [LocalServices] DROP CONSTRAINT [CK_LocalServices_PublishStatus];
GO
ALTER TABLE [LocalServices] ADD CONSTRAINT [CK_LocalServices_PublishStatus]
    CHECK (PublishStatus IN ('Draft', 'AwaitingSponsor', 'Pending', 'Published', 'Unpublished', 'Rejected'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_LocalServices_Users_SponsorConfirmedBy')
    ALTER TABLE [LocalServices] ADD CONSTRAINT [FK_LocalServices_Users_SponsorConfirmedBy]
        FOREIGN KEY ([SponsorConfirmedBy]) REFERENCES [Users] ([Id]);
GO
