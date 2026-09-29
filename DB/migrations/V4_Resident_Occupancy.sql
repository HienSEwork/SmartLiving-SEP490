-- V4 FE-05 Resident (owner: LocTT), FE-06 Occupancy (owner: HienNN)
-- Generated from SmartLivingDbContext by scripts/split_migrations.py, then committed.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [Residents] (
    [Id] uniqueidentifier NOT NULL,
    [OwnerId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NULL,
    [FullName] nvarchar(150) NOT NULL,
    [IdentityNo] nvarchar(20) NOT NULL,
    [Phone] nvarchar(20) NULL,
    [Email] nvarchar(254) NULL,
    [DateOfBirth] date NULL,
    [Gender] nvarchar(10) NULL,
    [HometownAddress] nvarchar(300) NULL,
    [EmergencyContactName] nvarchar(150) NULL,
    [EmergencyContactPhone] nvarchar(20) NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Residents] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Residents_Gender] CHECK (Gender IS NULL OR Gender IN ('Male', 'Female', 'Other')),
    CONSTRAINT [CK_Residents_Status] CHECK (Status IN ('Active', 'Inactive')),
    CONSTRAINT [FK_Residents_Users_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Residents_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_Residents_OwnerId_IdentityNo] ON [Residents] ([OwnerId], [IdentityNo]);
GO
CREATE INDEX [IX_Residents_UserId] ON [Residents] ([UserId]);
GO

CREATE TABLE [Occupancies] (
    [Id] uniqueidentifier NOT NULL,
    [RoomId] uniqueidentifier NOT NULL,
    [ResidentId] uniqueidentifier NOT NULL,
    [CheckInDate] date NOT NULL,
    [CheckOutDate] date NULL,
    [IsRepresentative] bit NOT NULL,
    [TempResidenceNote] nvarchar(300) NULL,
    [TransferredFromId] uniqueidentifier NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Occupancies] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Occupancies_Dates] CHECK (CheckOutDate IS NULL OR CheckOutDate >= CheckInDate),
    CONSTRAINT [CK_Occupancies_Status] CHECK (Status IN ('Assigned', 'Active', 'CheckedOut', 'Transferred')),
    CONSTRAINT [FK_Occupancies_Occupancies_TransferredFromId] FOREIGN KEY ([TransferredFromId]) REFERENCES [Occupancies] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Occupancies_Residents_ResidentId] FOREIGN KEY ([ResidentId]) REFERENCES [Residents] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Occupancies_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Occupancies_ResidentId] ON [Occupancies] ([ResidentId]);
GO
CREATE INDEX [IX_Occupancies_RoomId] ON [Occupancies] ([RoomId]);
GO
CREATE INDEX [IX_Occupancies_TransferredFromId] ON [Occupancies] ([TransferredFromId]);
GO
CREATE UNIQUE INDEX [UX_Occupancies_CurrentResident] ON [Occupancies] ([ResidentId]) WHERE Status IN ('Assigned', 'Active');
GO
CREATE UNIQUE INDEX [UX_Occupancies_Representative] ON [Occupancies] ([RoomId]) WHERE IsRepresentative = 1 AND Status IN ('Assigned', 'Active');
GO
