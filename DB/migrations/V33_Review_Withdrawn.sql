-- V33 FE-18 A resident can withdraw their own review (owner: VinhLT)
-- Adds the Withdrawn status to ServiceReviews. The row stays, so reports and photos keep their history,
-- and the resident can post again later (the same row comes back as Visible).
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

ALTER TABLE [ServiceReviews] DROP CONSTRAINT [CK_ServiceReviews_Status];
GO

ALTER TABLE [ServiceReviews] ADD CONSTRAINT [CK_ServiceReviews_Status] CHECK (Status IN ('Visible', 'Hidden', 'Withdrawn'));
GO
