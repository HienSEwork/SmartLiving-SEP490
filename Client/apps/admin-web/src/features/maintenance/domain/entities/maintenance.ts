export type MaintenanceCategory = "HVAC" | "PLUMBING" | "ELECTRICAL" | "FURNITURE" | "SMART_LOCK";
export type MaintenancePriority = "EMERGENCY" | "HIGH" | "MEDIUM" | "LOW";
export type MaintenanceStatus = "SUBMITTED" | "ASSIGNED" | "IN_PROGRESS" | "COMPLETED" | "CANCELLED";

export interface MaintenanceRequestItem {
  id: string;
  requestNo: string;
  roomId: string;
  roomCode: string;
  miniHouseName: string;
  residentName: string;
  residentPhone: string;
  category: MaintenanceCategory;
  title: string;
  description: string;
  priority: MaintenancePriority;
  status: MaintenanceStatus;
  createdAt: string;
  scheduledTime?: string;
  assignedTechnicianId?: string;
  assignedTechnicianName?: string;
  aiDiagnosis?: {
    faultLabel: string;
    confidence: number;
    suggestedFix: string;
  };
  costEstimate?: number;
  completedAt?: string;
}
