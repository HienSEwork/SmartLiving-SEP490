-- V42 FE-18 Service contacts, reviews and review reports (owner: VinhLT)
-- Residents rate a local service after contacting it through the app; the provider may reply and report a review,
-- and an administrator decides the report.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [ServiceContacts] (
    [Id] uniqueidentifier NOT NULL,
    [ServiceId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [Channel] nvarchar(10) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ServiceContacts] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ServiceContacts_Channel] CHECK (Channel IN ('Call', 'Chat')),
    CONSTRAINT [FK_ServiceContacts_LocalServices_ServiceId] FOREIGN KEY ([ServiceId]) REFERENCES [LocalServices] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ServiceContacts_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_ServiceContacts_ServiceId_UserId] ON [ServiceContacts] ([ServiceId], [UserId]);
GO
CREATE INDEX [IX_ServiceContacts_UserId] ON [ServiceContacts] ([UserId]);
GO

CREATE TABLE [ServiceReviews] (
    [Id] uniqueidentifier NOT NULL,
    [ServiceId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [Rating] int NOT NULL,
    [Comment] nvarchar(1000) NULL,
    [Status] nvarchar(10) NOT NULL,
    [ReplyText] nvarchar(500) NULL,
    [RepliedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ServiceReviews] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ServiceReviews_Rating] CHECK (Rating BETWEEN 1 AND 5),
    CONSTRAINT [CK_ServiceReviews_Status] CHECK (Status IN ('Visible', 'Hidden')),
    CONSTRAINT [FK_ServiceReviews_LocalServices_ServiceId] FOREIGN KEY ([ServiceId]) REFERENCES [LocalServices] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ServiceReviews_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_ServiceReviews_ServiceId_UserId] ON [ServiceReviews] ([ServiceId], [UserId]);
GO
CREATE INDEX [IX_ServiceReviews_ServiceId_Status] ON [ServiceReviews] ([ServiceId], [Status]);
GO
CREATE INDEX [IX_ServiceReviews_UserId] ON [ServiceReviews] ([UserId]);
GO

CREATE TABLE [ReviewReports] (
    [Id] uniqueidentifier NOT NULL,
    [ReviewId] uniqueidentifier NOT NULL,
    [ReportedBy] uniqueidentifier NOT NULL,
    [Reason] nvarchar(300) NOT NULL,
    [Status] nvarchar(10) NOT NULL,
    [ResolvedBy] uniqueidentifier NULL,
    [ResolvedAt] datetime2 NULL,
    [ResolveNote] nvarchar(300) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ReviewReports] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ReviewReports_Status] CHECK (Status IN ('Open', 'Upheld', 'Dismissed')),
    CONSTRAINT [FK_ReviewReports_ServiceReviews_ReviewId] FOREIGN KEY ([ReviewId]) REFERENCES [ServiceReviews] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ReviewReports_Users_ReportedBy] FOREIGN KEY ([ReportedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ReviewReports_Users_ResolvedBy] FOREIGN KEY ([ResolvedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_ReviewReports_ReportedBy] ON [ReviewReports] ([ReportedBy]);
GO
CREATE INDEX [IX_ReviewReports_ResolvedBy] ON [ReviewReports] ([ResolvedBy]);
GO
CREATE INDEX [IX_ReviewReports_ReviewId] ON [ReviewReports] ([ReviewId]);
GO
CREATE INDEX [IX_ReviewReports_Status_CreatedAt] ON [ReviewReports] ([Status], [CreatedAt]);
GO
