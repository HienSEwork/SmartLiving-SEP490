-- V10 FE-19 Notification (owner: PhucNV)
-- Generated from SmartLivingDbContext by scripts/split_migrations.py, then committed.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [Notifications] (
    [Id] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [Type] nvarchar(20) NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [Content] nvarchar(2000) NOT NULL,
    [ReferenceType] nvarchar(50) NULL,
    [ReferenceId] uniqueidentifier NULL,
    [IsRead] bit NOT NULL,
    [ReadAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Notifications_Type] CHECK (Type IN ('Maintenance', 'Bill', 'Payment', 'Contract', 'Announcement', 'System')),
    CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_Notifications_UserId_IsRead_CreatedAt] ON [Notifications] ([UserId], [IsRead], [CreatedAt]);
GO

CREATE TABLE [NotificationPreferences] (
    [UserId] uniqueidentifier NOT NULL,
    [Type] nvarchar(20) NOT NULL,
    [InApp] bit NOT NULL,
    [Push] bit NOT NULL,
    [Email] bit NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_NotificationPreferences] PRIMARY KEY ([UserId], [Type]),
    CONSTRAINT [CK_NotificationPreferences_Type] CHECK (Type IN ('Maintenance', 'Bill', 'Payment', 'Contract', 'Announcement', 'System')),
    CONSTRAINT [FK_NotificationPreferences_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);
GO
