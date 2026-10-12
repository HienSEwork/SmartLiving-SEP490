// Public API of the maintenance feature (FE-10 … FE-13). Other features import only from here.
export * from "./domain/entities/maintenance";
export { createMaintenanceApi, type MaintenanceApi } from "./data/datasources/maintenanceApi";
export { MaintenanceManagementPage } from "./presentation/pages/MaintenanceManagementPage";
export { MaintenanceHistoryPage } from "./presentation/pages/MaintenanceHistoryPage";
export { ResidentMaintenancePage } from "./presentation/pages/ResidentMaintenancePage";
export { TechnicianTasksPage } from "./presentation/pages/TechnicianTasksPage";
