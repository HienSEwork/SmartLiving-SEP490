-- V31 FE-18 Photos attached to service reviews (owner: VinhLT)
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [ServiceReviewImages] (
    [Id] uniqueidentifier NOT NULL,
    [ReviewId] uniqueidentifier NOT NULL,
    [FileUrl] nvarchar(300) NOT NULL,
    [ContentType] nvarchar(50) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ServiceReviewImages] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ServiceReviewImages_ServiceReviews_ReviewId] FOREIGN KEY ([ReviewId]) REFERENCES [ServiceReviews] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_ServiceReviewImages_ReviewId] ON [ServiceReviewImages] ([ReviewId]);
GO
