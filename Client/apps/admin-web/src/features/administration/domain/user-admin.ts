export type UserRole = "ADMIN" | "OWNER" | "RESIDENT" | "TECHNICIAN" | "PROVIDER";
export type UserStatus = "ACTIVE" | "LOCKED" | "PENDING";

export interface UserAdminItem {
  id: string;
  email: string;
  displayName: string;
  phone?: string | null;
  role: UserRole;
  status: UserStatus;
  lastLoginAt?: string | null;
  createdAt: string;
  department?: string;
  assignedPropertiesCount?: number;
}

export interface SecurityAuditLog {
  id: string;
  userId: string;
  userEmail: string;
  action: "LOGIN" | "LOGOUT" | "ROLE_CHANGED" | "ACCOUNT_LOCKED" | "ACCOUNT_UNLOCKED" | "PASSWORD_RESET" | "TOKEN_REFRESH";
  targetResource?: string;
  ipAddress: string;
  userAgent: string;
  status: "SUCCESS" | "FAILED" | "WARNING";
  details: string;
  timestamp: string;
}

export interface CreateUserPayload {
  email: string;
  displayName: string;
  phone?: string;
  role: UserRole;
  password?: string;
}
