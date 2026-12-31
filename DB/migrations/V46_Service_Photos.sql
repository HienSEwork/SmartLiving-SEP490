-- V46 FE-18 Photos of each local service, separate from the shop photos of the provider profile (owner: VinhLT)
-- ServiceId is empty between the upload and the moment the provider saves the service.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [ServicePhotos] (
    [Id] uniqueidentifier NOT NULL,
    [ProviderId] uniqueidentifier NOT NULL,
    [ServiceId] uniqueidentifier NULL,
    [SortOrder] int NOT NULL,
    [FileUrl] nvarchar(300) NOT NULL,
    [ContentType] nvarchar(50) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ServicePhotos] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ServicePhotos_ServiceProviders_ProviderId] FOREIGN KEY ([ProviderId]) REFERENCES [ServiceProviders] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ServicePhotos_LocalServices_ServiceId] FOREIGN KEY ([ServiceId]) REFERENCES [LocalServices] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_ServicePhotos_ServiceId_SortOrder] ON [ServicePhotos] ([ServiceId], [SortOrder]);
GO
CREATE INDEX [IX_ServicePhotos_ProviderId] ON [ServicePhotos] ([ProviderId]);
GO
