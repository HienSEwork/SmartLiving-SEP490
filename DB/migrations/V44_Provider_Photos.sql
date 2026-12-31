-- V44 FE-17 Photos of a service station, required before it is submitted for review (owner: VinhLT)
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [ProviderPhotos] (
    [Id] uniqueidentifier NOT NULL,
    [ProviderId] uniqueidentifier NOT NULL,
    [Kind] nvarchar(12) NOT NULL,
    [FileUrl] nvarchar(300) NOT NULL,
    [ContentType] nvarchar(50) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ProviderPhotos] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ProviderPhotos_Kind] CHECK (Kind IN ('Storefront', 'Closeup')),
    CONSTRAINT [FK_ProviderPhotos_ServiceProviders_ProviderId] FOREIGN KEY ([ProviderId]) REFERENCES [ServiceProviders] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_ProviderPhotos_ProviderId_Kind] ON [ProviderPhotos] ([ProviderId], [Kind]);
GO
