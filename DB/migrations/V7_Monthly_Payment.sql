-- V7 FE-23 Monthly Payment (owner: PhucNV)
-- Generated from SmartLivingDbContext by scripts/split_migrations.py, then committed.
-- Never edit after it has been applied anywhere: add a new V{n}_ script instead.

CREATE TABLE [MonthlyDues] (
    [Id] uniqueidentifier NOT NULL,
    [ContractId] uniqueidentifier NOT NULL,
    [InvoiceId] uniqueidentifier NULL,
    [PeriodMonth] nchar(7) NOT NULL,
    [RentAmount] decimal(18,2) NOT NULL,
    [UtilityAmount] decimal(18,2) NOT NULL,
    [OtherAmount] decimal(18,2) NOT NULL,
    [TotalAmount] decimal(18,2) NOT NULL,
    [PaidAmount] decimal(18,2) NOT NULL,
    [DueDate] date NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_MonthlyDues] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_MonthlyDues_Amounts] CHECK (RentAmount >= 0 AND UtilityAmount >= 0 AND OtherAmount >= 0 AND TotalAmount = RentAmount + UtilityAmount + OtherAmount AND PaidAmount >= 0),
    CONSTRAINT [CK_MonthlyDues_PeriodMonth] CHECK (PeriodMonth LIKE '____-__'),
    CONSTRAINT [CK_MonthlyDues_Status] CHECK (Status IN ('Unpaid', 'PartiallyPaid', 'Paid', 'Overdue', 'Cancelled')),
    CONSTRAINT [FK_MonthlyDues_Contracts_ContractId] FOREIGN KEY ([ContractId]) REFERENCES [Contracts] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_MonthlyDues_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_MonthlyDues_ContractId_PeriodMonth] ON [MonthlyDues] ([ContractId], [PeriodMonth]);
GO
CREATE INDEX [IX_MonthlyDues_InvoiceId] ON [MonthlyDues] ([InvoiceId]);
GO

CREATE TABLE [Payments] (
    [Id] uniqueidentifier NOT NULL,
    [MonthlyDueId] uniqueidentifier NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Method] nvarchar(20) NOT NULL,
    [ReferenceCode] nvarchar(100) NULL,
    [EvidenceUrl] nvarchar(500) NULL,
    [PaidAt] datetime2 NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [RecordedBy] uniqueidentifier NOT NULL,
    [ConfirmedBy] uniqueidentifier NULL,
    [ConfirmedAt] datetime2 NULL,
    [RejectReason] nvarchar(300) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Payments] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Payments_Amount] CHECK (Amount > 0),
    CONSTRAINT [CK_Payments_Method] CHECK (Method IN ('Cash', 'BankTransfer')),
    CONSTRAINT [CK_Payments_Status] CHECK (Status IN ('Pending', 'Confirmed', 'Rejected')),
    CONSTRAINT [FK_Payments_MonthlyDues_MonthlyDueId] FOREIGN KEY ([MonthlyDueId]) REFERENCES [MonthlyDues] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Payments_Users_ConfirmedBy] FOREIGN KEY ([ConfirmedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Payments_Users_RecordedBy] FOREIGN KEY ([RecordedBy]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Payments_ConfirmedBy] ON [Payments] ([ConfirmedBy]);
GO
CREATE INDEX [IX_Payments_MonthlyDueId] ON [Payments] ([MonthlyDueId]);
GO
CREATE INDEX [IX_Payments_RecordedBy] ON [Payments] ([RecordedBy]);
GO
