-- FE-23: mark of the "due soon" reminder, so each monthly due is reminded only once.
-- Guarded: some dev databases already got the column from an earlier local numbering of this script.

IF COL_LENGTH('dbo.MonthlyDues', 'ReminderSentAt') IS NULL
    ALTER TABLE [MonthlyDues] ADD [ReminderSentAt] datetime2 NULL;
GO
