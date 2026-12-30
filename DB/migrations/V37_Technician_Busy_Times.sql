-- FE-12: a technician enters the times they are not free (a few hours, or whole days). The time belongs to the login, so it
-- is blocked for every owner the technician works for. Times are UTC. Guarded so a rerun changes nothing.
IF OBJECT_ID(N'TechnicianBusyTimes', N'U') IS NULL
    CREATE TABLE [TechnicianBusyTimes] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [StartAt] datetime2 NOT NULL,
        [EndAt] datetime2 NOT NULL,
        [Note] nvarchar(200) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TechnicianBusyTimes] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TechnicianBusyTimes_Range] CHECK (EndAt > StartAt),
        CONSTRAINT [FK_TechnicianBusyTimes_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TechnicianBusyTimes_UserId_EndAt' AND object_id = OBJECT_ID(N'TechnicianBusyTimes'))
    CREATE INDEX [IX_TechnicianBusyTimes_UserId_EndAt] ON [TechnicianBusyTimes] ([UserId], [EndAt]);
GO
