-- FE-23: bank account of each Mini-House shown to residents for transfers, and when the owner last sent a payment
-- reminder for a monthly due (one manual reminder per due per day).

CREATE TABLE [PaymentAccounts] (
    [MiniHouseId] uniqueidentifier NOT NULL,
    [BankName] nvarchar(100) NOT NULL,
    [AccountNumber] nvarchar(30) NOT NULL,
    [AccountHolder] nvarchar(100) NOT NULL,
    [Note] nvarchar(200) NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_PaymentAccounts] PRIMARY KEY ([MiniHouseId]),
    CONSTRAINT [FK_PaymentAccounts_MiniHouses_MiniHouseId] FOREIGN KEY ([MiniHouseId]) REFERENCES [MiniHouses] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_PaymentAccounts_Users_UpdatedBy] FOREIGN KEY ([UpdatedBy]) REFERENCES [Users] ([Id])
);
GO

CREATE INDEX [IX_PaymentAccounts_UpdatedBy] ON [PaymentAccounts] ([UpdatedBy]);
GO

ALTER TABLE [MonthlyDues] ADD [LastRemindedAt] datetime2 NULL;
GO
