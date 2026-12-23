-- FE-10: the owner is alerted on Zalo once per urgency level of a request. The highest level already alerted is kept, so
-- lowering and raising the priority again does not repeat the alert. Requests that are High or Urgent now were alerted before
-- this change. Guarded so a rerun changes nothing.
IF COL_LENGTH(N'MaintenanceRequests', N'AlertedPriority') IS NULL
    ALTER TABLE [MaintenanceRequests] ADD [AlertedPriority] nvarchar(10) NULL;
GO
UPDATE [MaintenanceRequests] SET [AlertedPriority] = [Priority]
WHERE [AlertedPriority] IS NULL AND [Priority] IN ('High', 'Urgent');
GO
