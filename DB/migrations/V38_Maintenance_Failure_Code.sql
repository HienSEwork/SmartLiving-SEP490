-- FE-12: when a technician cannot repair, they choose a main reason from a list, so the owner and the next technician know what
-- to prepare. FailureReason keeps the readable text (the reason with its detail). Older reports have no code and keep their
-- text. Guarded so a rerun changes nothing.
IF COL_LENGTH(N'MaintenanceTasks', N'FailureCode') IS NULL
    ALTER TABLE [MaintenanceTasks] ADD [FailureCode] nvarchar(30) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = N'CK_MaintenanceTasks_FailureCode' AND parent_object_id = OBJECT_ID(N'MaintenanceTasks'))
    ALTER TABLE [MaintenanceTasks] ADD CONSTRAINT [CK_MaintenanceTasks_FailureCode]
        CHECK (FailureCode IN ('MissingParts', 'MissingTools', 'NeedsReplacement', 'WrongSpecialty', 'UnknownCause', 'NoAccess', 'CostNotAgreed', 'Other'));
GO
