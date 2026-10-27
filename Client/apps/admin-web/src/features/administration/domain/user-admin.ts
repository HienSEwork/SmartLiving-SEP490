// FE-20 System Administration: types returned by /api/v1/admin and the review queues (UC-92 … UC-96).

export type UserRole = "ADMIN" | "OWNER" | "RESIDENT" | "TECHNICIAN" | "PROVIDER";
export type UserStatus = "ACTIVE" | "LOCKED" | "UNVERIFIED";

export const ROLES: readonly UserRole[] = ["ADMIN", "OWNER", "RESIDENT", "TECHNICIAN", "PROVIDER"];

export const ROLE_LABEL: Record<UserRole, string> = {
  ADMIN: "Quản trị viên",
  OWNER: "Chủ trọ",
  RESIDENT: "Cư dân",
  TECHNICIAN: "Kỹ thuật viên",
  PROVIDER: "Nhà cung cấp dịch vụ",
};

export const STATUS_LABEL: Record<UserStatus, string> = {
  ACTIVE: "Đang hoạt động",
  LOCKED: "Đã khoá",
  UNVERIFIED: "Chưa xác thực email",
};

export interface UserAdminItem {
  id: string;
  email: string;
  displayName: string;
  phone: string | null;
  role: UserRole;
  status: UserStatus;
  lastLoginAt: string | null;
  createdAt: string;
  lockedAt: string | null;
  lockReason: string | null;
}

export interface UserFilters {
  search?: string;
  role?: UserRole | "";
  status?: UserStatus | "";
}

export interface AuditLogItem {
  id: string;
  actorUserId: string | null;
  actorEmail: string | null;
  actorName: string | null;
  action: string;
  entityName: string;
  entityId: string;
  detail: string | null;
  ipAddress: string | null;
  createdAt: string;
}

export interface AuditLogPage {
  items: AuditLogItem[];
  page: number;
  pageSize: number;
  total: number;
}

export interface AuditLogFilters {
  action?: string;
  search?: string;
  /** yyyy-mm-dd, inclusive */
  from?: string;
  /** yyyy-mm-dd, inclusive */
  to?: string;
  page: number;
  pageSize: number;
}

/** Readable names of the audit actions written by the Core API; unknown actions are shown as their code. */
export const AUDIT_ACTION_LABEL: Record<string, string> = {
  REGISTER: "Đăng ký tài khoản",
  EMAIL_VERIFIED: "Xác thực email",
  LOGIN: "Đăng nhập",
  LOGIN_FAILED: "Đăng nhập thất bại",
  ACCOUNT_TEMPORARILY_LOCKED: "Tạm khoá do sai mật khẩu",
  TOKEN_REFRESH: "Gia hạn phiên",
  TOKEN_REUSE_DETECTED: "Phát hiện dùng lại phiên",
  LOGOUT: "Đăng xuất",
  PASSWORD_RESET_REQUESTED: "Yêu cầu đặt lại mật khẩu",
  PASSWORD_RESET: "Đặt lại mật khẩu",
  PASSWORD_CHANGED: "Đổi mật khẩu",
  USER_LOCKED: "Khoá tài khoản",
  USER_UNLOCKED: "Mở khoá tài khoản",
  USER_ROLE_CHANGED: "Đổi vai trò",
};

export type ReviewKind = "minihouse" | "provider";

/** A Mini-House or service provider waiting for an administrator decision (UC-95). */
export interface PendingReview {
  kind: ReviewKind;
  id: string;
  name: string;
  address: string;
  submittedAt: string;
}

export interface ReviewDocument {
  id: string;
  kind: string;
  fileUrl: string;
  uploadedAt: string;
}

export const DOCUMENT_KIND_LABEL: Record<string, string> = {
  Ownership: "Giấy tờ sở hữu",
  BusinessLicense: "Giấy phép kinh doanh",
  FireSafety: "Chứng nhận PCCC",
  Other: "Tài liệu khác",
};
