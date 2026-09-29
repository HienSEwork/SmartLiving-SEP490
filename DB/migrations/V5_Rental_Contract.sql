-- V5 FE-22 Rental Contract (owner: HienNN)
-- Generated from SmartLivingDbContext by scripts/split_migrations.py, then committed.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [Contracts] (
    [Id] uniqueidentifier NOT NULL,
    [ContractNo] nvarchar(30) NOT NULL,
    [MiniHouseId] uniqueidentifier NOT NULL,
    [RoomId] uniqueidentifier NOT NULL,
    [ResidentId] uniqueidentifier NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NOT NULL,
    [MonthlyRent] decimal(18,2) NOT NULL,
    [DepositAmount] decimal(18,2) NOT NULL,
    [PaymentDueDay] int NOT NULL,
    [Terms] nvarchar(4000) NULL,
    [FileUrl] nvarchar(500) NULL,
    [RenewedFromId] uniqueidentifier NULL,
    [TerminationReason] nvarchar(300) NULL,
    [TerminatedAt] datetime2 NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Contracts] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Contracts_Amounts] CHECK (MonthlyRent >= 0 AND DepositAmount >= 0),
    CONSTRAINT [CK_Contracts_Dates] CHECK (EndDate > StartDate),
    CONSTRAINT [CK_Contracts_PaymentDueDay] CHECK (PaymentDueDay BETWEEN 1 AND 28),
    CONSTRAINT [CK_Contracts_Status] CHECK (Status IN ('Draft', 'Active', 'Renewed', 'Terminated', 'Expired')),
    CONSTRAINT [FK_Contracts_Contracts_RenewedFromId] FOREIGN KEY ([RenewedFromId]) REFERENCES [Contracts] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Contracts_MiniHouses_MiniHouseId] FOREIGN KEY ([MiniHouseId]) REFERENCES [MiniHouses] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Contracts_Residents_ResidentId] FOREIGN KEY ([ResidentId]) REFERENCES [Residents] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Contracts_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Contracts_Users_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_Contracts_ContractNo] ON [Contracts] ([ContractNo]);
GO
CREATE INDEX [IX_Contracts_CreatedBy] ON [Contracts] ([CreatedBy]);
GO
CREATE INDEX [IX_Contracts_MiniHouseId] ON [Contracts] ([MiniHouseId]);
GO
CREATE INDEX [IX_Contracts_RenewedFromId] ON [Contracts] ([RenewedFromId]);
GO
CREATE INDEX [IX_Contracts_ResidentId] ON [Contracts] ([ResidentId]);
GO
CREATE UNIQUE INDEX [UX_Contracts_ActiveRoom] ON [Contracts] ([RoomId]) WHERE Status = 'Active';
GO
