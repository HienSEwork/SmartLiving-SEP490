-- V48 FE-18 Address of each local service: a provider may offer services in different places (owner: VinhLT)
-- NULL: the service uses the address stored on the provider profile (services created before this change).
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

ALTER TABLE [LocalServices] ADD [Address] nvarchar(300) NULL;
GO
