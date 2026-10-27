-- FE-23: mark of the "due soon" reminder, so each monthly due is reminded only once.

ALTER TABLE [MonthlyDues] ADD [ReminderSentAt] datetime2 NULL;
GO
