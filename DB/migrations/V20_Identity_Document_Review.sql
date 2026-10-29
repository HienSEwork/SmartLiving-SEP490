-- FE-02: from the second ID card on, the resident's managing owner verifies or rejects the new card.
-- Existing documents keep RequiresReview = 0, so nothing already uploaded becomes pending.

ALTER TABLE [IdentityDocuments] ADD
    [RequiresReview] bit NOT NULL CONSTRAINT [DF_IdentityDocuments_RequiresReview] DEFAULT 0,
    [RejectReason] nvarchar(300) NULL;
GO
