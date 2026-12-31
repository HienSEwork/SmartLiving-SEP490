-- FE-17 / FE-18: owners no longer confirm the listings of stations they invited; administrators review every listing.
-- Listings still waiting for an owner move to the administrators' queue. A rerun changes nothing.
UPDATE [LocalServices] SET [PublishStatus] = N'Pending' WHERE [PublishStatus] = N'AwaitingSponsor';
GO
