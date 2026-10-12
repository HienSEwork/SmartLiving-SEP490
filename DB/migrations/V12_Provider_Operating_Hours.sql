-- FE-17: optional business operating hours; existing profiles and history are preserved.
ALTER TABLE [ServiceProviders] ADD [OperatingHours] nvarchar(100) NULL;
GO
