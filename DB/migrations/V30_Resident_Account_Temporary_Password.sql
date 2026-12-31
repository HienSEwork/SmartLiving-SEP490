-- FE-05 / UC-21: adding a resident creates their sign-in account with a temporary password. The flag keeps such an
-- account limited to changing that password (and signing out) until its holder has chosen their own. Accounts that
-- exist before this script keep working unchanged. Guarded so a rerun changes nothing.
IF COL_LENGTH(N'Users', N'MustChangePassword') IS NULL
    ALTER TABLE [Users] ADD [MustChangePassword] bit NOT NULL CONSTRAINT [DF_Users_MustChangePassword] DEFAULT (0);
GO
