// FE-20 System Administration: types returned by /api/v1/admin and the review queues (UC-92 … UC-96).

import { RESIDENT_EVENT_LABEL } from "../../../shared/lib/residentHistory";
import type { BusinessProfile } from "../../serviceprovider";
import { t } from "../../../shared/i18n/language";

export type UserRole = "ADMIN" | "OWNER" | "RESIDENT" | "TECHNICIAN" | "PROVIDER";
export type UserStatus = "ACTIVE" | "LOCKED" | "UNVERIFIED";

export const ROLES: readonly UserRole[] = ["ADMIN", "OWNER", "RESIDENT", "TECHNICIAN", "PROVIDER"];

export const ROLE_LABEL: Record<UserRole, string> = {
  ADMIN: t("Quản trị viên"),
  OWNER: t("Chủ trọ"),
  RESIDENT: t("Cư dân"),
  TECHNICIAN: t("Kỹ thuật viên"),
  PROVIDER: t("Nhà cung cấp dịch vụ"),
};

export const STATUS_LABEL: Record<UserStatus, string> = {
  ACTIVE: t("Đang hoạt động"),
  LOCKED: t("Đã khoá"),
  UNVERIFIED: t("Chưa xác thực email"),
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
  /** leave out TOKEN_REFRESH rows unless that action is chosen */
  hideSessionRefresh?: boolean;
  page: number;
  pageSize: number;
}

/** Readable names of the audit actions written by the Core API; unknown actions are shown as their code. */
export const AUDIT_ACTION_LABEL: Record<string, string> = {
  REGISTER: t("Đăng ký tài khoản"),
  EMAIL_VERIFIED: t("Xác thực email"),
  LOGIN: t("Đăng nhập"),
  LOGIN_FAILED: t("Đăng nhập thất bại"),
  ACCOUNT_TEMPORARILY_LOCKED: t("Tạm khoá do sai mật khẩu"),
  TOKEN_REFRESH: t("Gia hạn phiên"),
  TOKEN_REUSE_DETECTED: t("Phát hiện dùng lại phiên"),
  LOGOUT: t("Đăng xuất"),
  PASSWORD_RESET_REQUESTED: t("Yêu cầu đặt lại mật khẩu"),
  PASSWORD_RESET: t("Đặt lại mật khẩu"),
  PASSWORD_CHANGED: t("Đổi mật khẩu"),
  RESIDENT_ACCOUNT_CREATED: t("Tạo tài khoản cư dân"),
  ...RESIDENT_EVENT_LABEL,
  USER_LOCKED: t("Khoá tài khoản"),
  LockUser: t("Khoá tài khoản"),
  USER_UNLOCKED: t("Mở khoá tài khoản"),
  USER_ROLE_CHANGED: t("Đổi vai trò"),
  MINIHOUSE_VERIFICATION_APPROVED: t("Duyệt hồ sơ nhà trọ"),
  MINIHOUSE_VERIFICATION_REJECTED: t("Từ chối hồ sơ nhà trọ"),
  MINIHOUSE_VERIFICATION_RESET: t("Huỷ xác minh do đổi địa chỉ"),
  MINIHOUSE_DEACTIVATED: t("Ngừng hoạt động nhà trọ"),
  MINIHOUSE_ACTIVATED: t("Mở lại hoạt động nhà trọ"),
  PROVIDER_APPROVED: t("Duyệt nhà cung cấp dịch vụ"),
  PROVIDER_REJECTED: t("Từ chối nhà cung cấp dịch vụ"),
  PROVIDER_SUSPENDED: t("Đình chỉ nhà cung cấp dịch vụ"),
  PROVIDER_REINSTATED: t("Gỡ đình chỉ nhà cung cấp dịch vụ"),
  VerifyMiniHouse: t("Duyệt hồ sơ nhà trọ (dữ liệu mẫu)"),
  VerifyIdentityDocument: t("Xác minh giấy tờ tuỳ thân"),
  RejectIdentityDocument: t("Từ chối giấy tờ tuỳ thân"),
  CONTRACT_CREATED: t("Tạo hợp đồng"),
  CONTRACT_ACTIVATED: t("Kích hoạt hợp đồng"),
  CONTRACT_RENEWED: t("Gia hạn hợp đồng"),
  CONTRACT_TERMINATED: t("Chấm dứt hợp đồng"),
  CONTRACT_HOLDER_CHANGED: t("Đổi người đứng tên"),
  CONTRACT_EXPIRED: t("Hợp đồng hết hạn"),
  CONTRACT_EXPIRY_REMINDED: t("Nhắc hợp đồng sắp hết hạn"),
  METER_READING_CORRECTED: t("Sửa chỉ số điện"),
  METER_REPLACED: t("Thay công tơ điện"),
  ConfigureUtilityRate: t("Cài đặt đơn giá điện nước"),
  GenerateUtilityBill: t("Xuất hoá đơn điện nước"),
  VoidUtilityBill: t("Huỷ hoá đơn điện nước"),
  GenerateDues: t("Tạo khoản phải thu tháng"),
  AddDueUtilities: t("Cộng hoá đơn vào khoản phải thu"),
  DeleteDue: t("Xoá khoản phải thu"),
  RemindDue: t("Nhắc đóng tiền"),
  RecordPayment: t("Ghi nhận thanh toán"),
  ConfirmPayment: t("Xác nhận thanh toán"),
  RejectPayment: t("Từ chối thanh toán"),
  UpdatePaymentAccount: t("Cập nhật tài khoản nhận tiền"),
  MAINTENANCE_REQUEST_CANCELLED: t("Huỷ yêu cầu bảo trì"),
  MAINTENANCE_ASSIGNMENT_CANCELLED: t("Huỷ phân công bảo trì"),
  MAINTENANCE_QUOTE_APPROVED: t("Duyệt báo giá sửa chữa"),
  MAINTENANCE_QUOTE_REJECTED: t("Từ chối báo giá sửa chữa"),
  MAINTENANCE_RESIDENT_SHARE_COLLECTED: t("Thu phần chi phí của cư dân"),
  MAINTENANCE_RESIDENT_SHARE_WAIVED: t("Miễn phần chi phí của cư dân"),
  MAINTENANCE_REQUEST_REJECTED: t("Chủ nhà từ chối yêu cầu sửa chữa"),
  MAINTENANCE_COST_OWNER_DECIDED: t("Chủ nhà tự quyết chi phí khi cư dân chưa đồng ý"),
  TECHNICIAN_INVITED: t("Mời kỹ thuật viên"),
  TECHNICIAN_INVITATION_ACCEPTED: t("Kỹ thuật viên nhận lời mời"),
  TECHNICIAN_INVITATION_DECLINED: t("Kỹ thuật viên từ chối lời mời"),
  TECHNICIAN_INVITATION_REVOKED: t("Thu hồi lời mời kỹ thuật viên"),
  TECHNICIAN_ACCOUNT_LINKED: t("Liên kết tài khoản kỹ thuật viên"),
  TECHNICIAN_DEACTIVATED: t("Ngừng kỹ thuật viên"),
  TECHNICIAN_REACTIVATED: t("Kích hoạt lại kỹ thuật viên"),
};

/** Readable names of the record kinds (AuditLogs.EntityName); unknown kinds are shown as is. */
export const ENTITY_LABEL: Record<string, string> = {
  User: t("Tài khoản"),
  MiniHouse: t("Nhà trọ"),
  ServiceProvider: t("Nhà cung cấp dịch vụ"),
  IdentityDocument: t("Giấy tờ tuỳ thân"),
  RentalContract: t("Hợp đồng"),
  UtilityTariff: t("Đơn giá điện nước"),
  Invoice: t("Hoá đơn điện nước"),
  MonthlyDue: t("Khoản phải thu"),
  Payment: t("Thanh toán"),
  PaymentAccount: t("Tài khoản nhận tiền"),
  MaintenanceRequest: t("Yêu cầu bảo trì"),
  MaintenanceAssignment: t("Phân công bảo trì"),
  MaintenanceQuote: t("Báo giá sửa chữa"),
  MaintenanceAssessment: t("Đánh giá bảo trì"),
  Technician: t("Kỹ thuật viên"),
  TechnicianInvitation: t("Lời mời kỹ thuật viên"),
  MeterReading: t("Chỉ số điện"),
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

/** What the administrator checks before approving a provider. */
export interface ProviderReviewDetail {
  profile: BusinessProfile;
  warnings: string[];
}

export interface ReviewDocument {
  id: string;
  kind: string;
  fileUrl: string;
  uploadedAt: string;
}

export const DOCUMENT_KIND_LABEL: Record<string, string> = {
  Ownership: t("Giấy tờ sở hữu"),
  BusinessLicense: t("Giấy phép kinh doanh"),
  FireSafety: t("Chứng nhận PCCC"),
  Other: t("Tài liệu khác"),
};
