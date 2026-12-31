-- FE-11 / FE-13 BR-38: a resident who has to pay part of a repair agrees before it starts. When approving a quote the
-- owner says who pays; a resident share waits for the resident (the technician may not start). A share assessed above
-- what the resident agreed waits for the resident's confirmation before the record is closed. Without agreement nothing
-- is billed automatically (Unagreed). Every statement is guarded, so a rerun changes nothing.
IF COL_LENGTH(N'MaintenanceQuotes', N'ResidentConsent') IS NULL
BEGIN
    ALTER TABLE [MaintenanceQuotes] ADD
        [CostParty] nvarchar(10) NULL,
        [ResidentShare] decimal(18,2) NULL,
        [ResidentConsent] nvarchar(20) NOT NULL CONSTRAINT [DF_MaintenanceQuotes_ResidentConsent] DEFAULT N'NotNeeded',
        [ConsentRequestedAt] datetime2 NULL,
        [ResidentNote] nvarchar(300) NULL,
        [ResidentRespondedAt] datetime2 NULL,
        [ConsentRevisions] int NOT NULL CONSTRAINT [DF_MaintenanceQuotes_ConsentRevisions] DEFAULT 0;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = N'CK_MaintenanceQuotes_ResidentConsent' AND parent_object_id = OBJECT_ID(N'MaintenanceQuotes'))
    ALTER TABLE [MaintenanceQuotes] ADD CONSTRAINT [CK_MaintenanceQuotes_ResidentConsent]
        CHECK (ResidentConsent IN ('NotNeeded', 'Pending', 'Agreed', 'Disagreed', 'OwnerDecided'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = N'CK_MaintenanceQuotes_CostParty' AND parent_object_id = OBJECT_ID(N'MaintenanceQuotes'))
    ALTER TABLE [MaintenanceQuotes] ADD CONSTRAINT [CK_MaintenanceQuotes_CostParty]
        CHECK (CostParty IS NULL OR CostParty IN ('Owner', 'Resident', 'Shared'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = N'CK_MaintenanceQuotes_ResidentShare' AND parent_object_id = OBJECT_ID(N'MaintenanceQuotes'))
    ALTER TABLE [MaintenanceQuotes] ADD CONSTRAINT [CK_MaintenanceQuotes_ResidentShare]
        CHECK (ResidentShare IS NULL OR (ResidentShare >= 0 AND ResidentShare <= TotalCost));
GO

IF COL_LENGTH(N'MaintenanceAssessments', N'Revisions') IS NULL
BEGIN
    ALTER TABLE [MaintenanceAssessments] ADD
        [ResidentNote] nvarchar(300) NULL,
        [ResidentRespondedAt] datetime2 NULL,
        [Revisions] int NOT NULL CONSTRAINT [DF_MaintenanceAssessments_Revisions] DEFAULT 0;
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_MaintenanceAssessments_ShareStatus' AND parent_object_id = OBJECT_ID(N'MaintenanceAssessments'))
    ALTER TABLE [MaintenanceAssessments] DROP CONSTRAINT [CK_MaintenanceAssessments_ShareStatus];
GO
ALTER TABLE [MaintenanceAssessments] ADD CONSTRAINT [CK_MaintenanceAssessments_ShareStatus]
    CHECK (ShareStatus IN ('None', 'Pending', 'Billed', 'Collected', 'Waived', 'Awaiting', 'Disputed', 'Unagreed'));
GO

-- Timeline: consent requested / agreed / disagreed and the owner deciding alone (same definition on a rerun).
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_MaintenanceEvents_Action' AND parent_object_id = OBJECT_ID(N'MaintenanceEvents'))
    ALTER TABLE [MaintenanceEvents] DROP CONSTRAINT [CK_MaintenanceEvents_Action];
GO
ALTER TABLE [MaintenanceEvents] ADD CONSTRAINT [CK_MaintenanceEvents_Action] CHECK (Action IN ('Created', 'Updated',
    'Cancelled', 'Assigned', 'Reassigned', 'AssignmentCancelled', 'Accepted', 'Progress', 'Completed', 'Failed', 'Assessed',
    'QuoteSubmitted', 'QuoteApproved', 'QuoteRejected', 'ShareCollected', 'ShareWaived', 'ConsentRequested', 'ResidentAgreed',
    'ResidentDisagreed', 'OwnerDecided'));
GO
