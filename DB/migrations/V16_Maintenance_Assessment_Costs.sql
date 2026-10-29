-- FE-13 UC-64 (BR-37): the owner approves the cost as materials + labour. The technician only reports the materials
-- they paid for (MaintenanceTasks.MaterialCost); MaintenanceTasks.LaborCost is no longer written and stays for old rows.
-- Assessments recorded before this version keep both columns NULL (no breakdown).
ALTER TABLE [MaintenanceAssessments] ADD
    [MaterialCost] decimal(18,2) NULL,
    [LaborCost] decimal(18,2) NULL;
GO
ALTER TABLE [MaintenanceAssessments] ADD CONSTRAINT [CK_MaintenanceAssessments_Breakdown]
    CHECK ((MaterialCost IS NULL AND LaborCost IS NULL)
        OR (MaterialCost >= 0 AND LaborCost >= 0 AND TotalCost = MaterialCost + LaborCost));
GO
