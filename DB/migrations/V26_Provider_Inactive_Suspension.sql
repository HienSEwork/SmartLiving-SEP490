-- FE-17: separate a provider's own pause (Inactive, reversible by the provider) from an administrator suspension
-- (Suspended, with a recorded reason). Existing rows keep their status. Guarded so a rerun changes nothing.
IF COL_LENGTH(N'ServiceProviders', N'SuspendReason') IS NULL
BEGIN
    ALTER TABLE [ServiceProviders] ADD
        [SuspendReason] nvarchar(300) NULL,
        [SuspendedBy] uniqueidentifier NULL,
        [SuspendedAt] datetime2 NULL;
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_ServiceProviders_Status' AND parent_object_id = OBJECT_ID(N'ServiceProviders'))
    ALTER TABLE [ServiceProviders] DROP CONSTRAINT [CK_ServiceProviders_Status];
GO
ALTER TABLE [ServiceProviders] ADD CONSTRAINT [CK_ServiceProviders_Status]
    CHECK (Status IN ('Draft', 'Pending', 'Approved', 'Rejected', 'Inactive', 'Suspended'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ServiceProviders_Users_SuspendedBy')
    ALTER TABLE [ServiceProviders] ADD CONSTRAINT [FK_ServiceProviders_Users_SuspendedBy]
        FOREIGN KEY ([SuspendedBy]) REFERENCES [Users] ([Id]);
GO
