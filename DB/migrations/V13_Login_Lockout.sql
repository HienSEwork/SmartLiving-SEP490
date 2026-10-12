-- V13 FE-01 Login brute-force protection (owner: HienNN)
-- Temporary lockout after repeated wrong passwords; independent of the administrator lock (Users.Status = LOCKED).

ALTER TABLE [Users] ADD [FailedLoginAttempts] int NOT NULL CONSTRAINT [DF_Users_FailedLoginAttempts] DEFAULT 0;
GO
ALTER TABLE [Users] ADD [LockoutEndsAt] datetime2 NULL;
GO
