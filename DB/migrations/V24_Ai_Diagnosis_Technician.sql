IF COL_LENGTH(N'AiDiagnoses', N'RequiresTechnician') IS NULL
    ALTER TABLE [AiDiagnoses] ADD [RequiresTechnician] bit NOT NULL
        CONSTRAINT [DF_AiDiagnoses_RequiresTechnician] DEFAULT CAST(0 AS bit);
GO
