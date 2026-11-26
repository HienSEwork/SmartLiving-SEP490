// FE-20 System Administration: types returned by /api/v1/admin and the review queues (UC-92 … UC-96).

export type UserRole = "ADMIN" | "OWNER" | "RESIDENT" | "TECHNICIAN" | "PROVIDER";
export type UserStatus = "ACTIVE" | "LOCKED" | "UNVERIFIED";

export const ROLES: readonly UserRole[] = ["ADMIN", "OWNER", "RESIDENT", "TECHNICIAN", "PROVIDER"];

export const ROLE_LABEL: Record<UserRole, string> = {
  ADMIN: "Quản trị viên",
  OWNER: "Chủ trọ",
  RESIDENT: "Cư dân",
  TECHNICIAN: "Kỹ thuật viên",
  PROVIDER: "Trạm dịch vụ",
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

/** UC-96 detail of one entry: the actor's role and the request correlation id in addition to the list columns. */
export interface AuditLogDetail extends AuditLogItem {
  actorRole: UserRole | null;
  correlationId: string | null;
}

/** An action code present in the log, offered as a filter (GET /admin/audit-logs/actions). */
export interface AuditActionOption {
  action: string;
  entityName: string;
  count: number;
}

export interface AuditLogFilters {
  action?: string;
  /** Kind of record, e.g. MiniHouse, Payment */
  entityName?: string;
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
  MINIHOUSE_VERIFICATION_APPROVED: "Duyệt hồ sơ nhà trọ",
  MINIHOUSE_VERIFICATION_REJECTED: "Từ chối hồ sơ nhà trọ",
  MINIHOUSE_DEACTIVATED: "Ngừng hoạt động nhà trọ",
  MINIHOUSE_ACTIVATED: "Mở lại hoạt động nhà trọ",
  PROVIDER_APPROVED: "Duyệt nhà cung cấp dịch vụ",
  PROVIDER_REJECTED: "Từ chối nhà cung cấp dịch vụ",
  VerifyMiniHouse: "Duyệt hồ sơ nhà trọ (dữ liệu mẫu)",
  VerifyIdentityDocument: "Xác minh giấy tờ tuỳ thân",
  RejectIdentityDocument: "Từ chối giấy tờ tuỳ thân",
  CONTRACT_CREATED: "Tạo hợp đồng",
  CONTRACT_ACTIVATED: "Kích hoạt hợp đồng",
  CONTRACT_RENEWED: "Gia hạn hợp đồng",
  CONTRACT_TERMINATED: "Chấm dứt hợp đồng",
  ConfigureUtilityRate: "Cài đặt đơn giá điện nước",
  GenerateUtilityBill: "Xuất hoá đơn điện nước",
  VoidUtilityBill: "Huỷ hoá đơn điện nước",
  GenerateDues: "Tạo khoản phải thu tháng",
  AddDueUtilities: "Cộng hoá đơn vào khoản phải thu",
  DeleteDue: "Xoá khoản phải thu",
  RemindDue: "Nhắc đóng tiền",
  RecordPayment: "Ghi nhận thanh toán",
  ConfirmPayment: "Xác nhận thanh toán",
  RejectPayment: "Từ chối thanh toán",
  UpdatePaymentAccount: "Cập nhật tài khoản nhận tiền",
  MAINTENANCE_REQUEST_CANCELLED: "Huỷ yêu cầu bảo trì",
  MAINTENANCE_ASSIGNMENT_CANCELLED: "Huỷ phân công bảo trì",
  MAINTENANCE_QUOTE_APPROVED: "Duyệt báo giá sửa chữa",
  MAINTENANCE_QUOTE_REJECTED: "Từ chối báo giá sửa chữa",
  MAINTENANCE_RESIDENT_SHARE_COLLECTED: "Thu phần chi phí của cư dân",
  MAINTENANCE_RESIDENT_SHARE_WAIVED: "Miễn phần chi phí của cư dân",
  TECHNICIAN_INVITED: "Mời kỹ thuật viên",
  TECHNICIAN_INVITATION_ACCEPTED: "Kỹ thuật viên nhận lời mời",
  TECHNICIAN_INVITATION_REVOKED: "Thu hồi lời mời kỹ thuật viên",
  TECHNICIAN_ACCOUNT_LINKED: "Liên kết tài khoản kỹ thuật viên",
  TECHNICIAN_DEACTIVATED: "Ngừng kỹ thuật viên",
  TECHNICIAN_REACTIVATED: "Kích hoạt lại kỹ thuật viên",
};

/** Readable names of the record kinds (AuditLogs.EntityName); unknown kinds are shown as is. */
export const ENTITY_LABEL: Record<string, string> = {
  User: "Tài khoản",
  MiniHouse: "Nhà trọ",
  ServiceProvider: "Nhà cung cấp dịch vụ",
  IdentityDocument: "Giấy tờ tuỳ thân",
  RentalContract: "Hợp đồng",
  UtilityTariff: "Đơn giá điện nước",
  Invoice: "Hoá đơn điện nước",
  MonthlyDue: "Khoản phải thu",
  Payment: "Thanh toán",
  PaymentAccount: "Tài khoản nhận tiền",
  MaintenanceRequest: "Yêu cầu bảo trì",
  MaintenanceAssignment: "Phân công bảo trì",
  MaintenanceQuote: "Báo giá sửa chữa",
  MaintenanceAssessment: "Đánh giá bảo trì",
  Technician: "Kỹ thuật viên",
};

export type ReviewKind = "minihouse" | "provider";

/** AuditLogs.EntityName of each review kind, used to show the review history of a file. */
export const REVIEW_ENTITY: Record<ReviewKind, string> = { minihouse: "MiniHouse", provider: "ServiceProvider" };

/** A Mini-House or service provider waiting for an administrator decision (UC-95, GET /admin/verifications). */
export interface PendingReview {
  kind: ReviewKind;
  id: string;
  name: string;
  address: string;
  ownerName: string | null;
  ownerEmail: string | null;
  submittedAt: string;
  waitingDays: number;
  documentCount: number;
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
