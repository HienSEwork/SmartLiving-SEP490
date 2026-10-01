export type TechnicianSpecialty = "HVAC" | "PLUMBING" | "ELECTRICAL" | "SMART_LOCK" | "GENERAL";
export type TechnicianAvailability = "AVAILABLE" | "ON_DUTY" | "OFF";

export interface TechnicianItem {
  id: string;
  fullName: string;
  phone: string;
  email?: string;
  specialty: TechnicianSpecialty;
  specialtyLabel: string;
  rating: number;
  jobsCompleted: number;
  availability: TechnicianAvailability;
  avatarUrl: string;
  status: "ACTIVE" | "INACTIVE";
}
