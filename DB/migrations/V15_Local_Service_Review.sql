-- FE-18: retain review decisions and allow a listing-specific location.
ALTER TABLE [LocalServices] ADD
    [RejectReason] nvarchar(300) NULL,
    [ReviewedBy] uniqueidentifier NULL,
    [ReviewedAt] datetime2 NULL,
    [Latitude] decimal(9,6) NULL,
    [Longitude] decimal(9,6) NULL;
GO
ALTER TABLE [LocalServices] ADD CONSTRAINT [CK_LocalServices_Latitude]
    CHECK (Latitude IS NULL OR Latitude BETWEEN -90 AND 90);
ALTER TABLE [LocalServices] ADD CONSTRAINT [CK_LocalServices_Longitude]
    CHECK (Longitude IS NULL OR Longitude BETWEEN -180 AND 180);
GO
