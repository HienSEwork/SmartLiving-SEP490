-- V47 FE-18 A local service may belong to several categories (owner: VinhLT)
-- LocalServices.CategoryId stays the main category; this table holds the other ones.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [LocalServiceCategories] (
    [ServiceId] uniqueidentifier NOT NULL,
    [CategoryId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_LocalServiceCategories] PRIMARY KEY ([ServiceId], [CategoryId]),
    CONSTRAINT [FK_LocalServiceCategories_LocalServices_ServiceId] FOREIGN KEY ([ServiceId]) REFERENCES [LocalServices] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_LocalServiceCategories_ServiceCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [ServiceCategories] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_LocalServiceCategories_CategoryId] ON [LocalServiceCategories] ([CategoryId]);
GO
