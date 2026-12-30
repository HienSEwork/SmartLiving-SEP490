-- FE-11: the owner can move the appointment of the current technician; only the timeline action is added.
-- The constraint is replaced with the same definition on a rerun.
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_MaintenanceEvents_Action' AND parent_object_id = OBJECT_ID(N'MaintenanceEvents'))
    ALTER TABLE [MaintenanceEvents] DROP CONSTRAINT [CK_MaintenanceEvents_Action];
GO
ALTER TABLE [MaintenanceEvents] ADD CONSTRAINT [CK_MaintenanceEvents_Action] CHECK (Action IN ('Created', 'Updated',
    'Cancelled', 'Assigned', 'Reassigned', 'AssignmentCancelled', 'Accepted', 'Progress', 'Completed', 'Failed', 'Assessed',
    'QuoteSubmitted', 'QuoteApproved', 'QuoteRejected', 'ShareCollected', 'ShareWaived', 'ConsentRequested', 'ResidentAgreed',
    'ResidentDisagreed', 'OwnerDecided', 'Rejected', 'PriorityChanged', 'Rescheduled'));
GO
