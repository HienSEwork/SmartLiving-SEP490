// FE-14 Technician Management — domain types mirroring the Core API DTOs (docs/api/maintenance.md).

import { t } from "../../../../shared/i18n/language";

export type TechnicianAvailability = "Available" | "Busy" | "Off";
export type TechnicianStatus = "Active" | "Inactive";
/** Whether the technician can sign in: linked login, invitation pending, invitation expired, or no account. */
export type TechnicianAccountStatus = "Linked" | "Invited" | "InvitationExpired" | "None";

export interface Technician {
  id: string;
  fullName: string;
  phone: string;
  specialty: string;
  rating: number | null;
  availability: TechnicianAvailability;
  status: TechnicianStatus;
  userId: string | null;
  openTaskCount: number;
  createdAt: string;
  updatedAt: string;
  accountStatus: TechnicianAccountStatus;
  /** Email of the pending invitation, when there is one. */
  invitedEmail: string | null;
  invitationExpiresAt: string | null;
}

/**
 * An invitation of the owner. `technicianId` is set only for an old roster entry without a login;
 * otherwise the entry is created when the technician accepts.
 */
export interface OwnerInvitation {
  id: string;
  email: string;
  technicianId: string | null;
  createdAt: string;
  expiresAt: string;
  expired: boolean;
}

/**
 * Result of an invitation. An existing technician account gets an in-app invitation it must accept;
 * a new email gets a one-time link (which may or may not have been sent).
 */
export interface InviteResult {
  invitation: OwnerInvitation;
  existingAccount: boolean;
  emailSent: boolean;
}

/**
 * What the public invitation page shows; the email is masked by the server. Name, phone and specialty
 * are only given for an old roster entry, to fill the form in.
 */
export interface InvitationPreview {
  technicianName: string | null;
  ownerName: string;
  email: string;
  expiresAt: string;
  phone: string | null;
  specialty: string | null;
}

/** Open assignment shown on the technician details (UC-66). */
export interface OpenAssignment {
  id: string;
  assignmentId: string;
  requestId: string;
  requestNo: string;
  category: string;
  title: string;
  priority: "Low" | "Medium" | "High" | "Urgent";
  progress: string;
  roomCode: string;
  miniHouseName: string;
  assignedAt: string;
  scheduledAt: string | null;
}

export interface TechnicianDetail {
  technician: Technician;
  openAssignments: OpenAssignment[];
}

export interface TechnicianQuery {
  search?: string;
  specialty?: string;
  status?: TechnicianStatus | "";
  availability?: TechnicianAvailability | "";
}

/** The technician's own profile, entered on the invitation page or edited on "Hồ sơ của tôi". */
export interface TechnicianInput {
  fullName: string;
  phone: string;
  specialty: string;
}

export const AVAILABILITY_LABEL: Record<TechnicianAvailability, string> = {
  Available: t("Sẵn sàng"),
  Busy: t("Đang bận"),
  Off: t("Nghỉ"),
};

export const STATUS_LABEL: Record<TechnicianStatus, string> = {
  Active: t("Đang hoạt động"),
  Inactive: t("Ngưng hoạt động"),
};

export const ACCOUNT_STATUS_LABEL: Record<TechnicianAccountStatus, string> = {
  Linked: t("Đã liên kết"),
  Invited: t("Đã mời, chờ tạo"),
  InvitationExpired: t("Lời mời hết hạn"),
  None: t("Chưa có tài khoản"),
};

export const PROGRESS_LABEL: Record<string, string> = {
  Assigned: t("Chờ nhận việc"),
  Accepted: t("Đã nhận việc"),
  InProgress: t("Đang thực hiện"),
};

/** Suggestions for the specialty field; the API accepts any text up to 80 characters. */
export const SPECIALTY_SUGGESTIONS = ["Electrical", "Plumbing", "AirConditioner", "Appliance", "Furniture", "Internet", "General"];

export class TechnicianApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly code: string,
    message: string,
    public readonly field: string | null = null,
  ) {
    super(message);
    this.name = "TechnicianApiError";
  }
}

const CODE_MESSAGE: Record<string, string> = {
  MSG02: t("Vui lòng nhập đầy đủ thông tin bắt buộc."),
  MSG03: t("Dữ liệu không hợp lệ, vui lòng kiểm tra lại."),
  MSG04: t("Kỹ thuật viên này đã có trong danh sách kỹ thuật viên của bạn."),
  NOT_FOUND: t("Không tìm thấy kỹ thuật viên hoặc lời mời."),
  ACCOUNT_LOCKED: t("Tài khoản của kỹ thuật viên này đang bị khoá. Vui lòng liên hệ quản trị viên."),
  TECHNICIAN_HAS_OPEN_TASKS: t("Kỹ thuật viên còn việc chưa hoàn thành. Hãy giao lại hoặc huỷ phân công trước."),
  INVALID_STATUS: t("Kỹ thuật viên đã ở trạng thái này."),
  TECHNICIAN_INACTIVE: t("Kỹ thuật viên đã ngưng hoạt động. Hãy kích hoạt lại trước khi mời."),
  TECHNICIAN_IN_ROSTER_INACTIVE: t("Kỹ thuật viên này đang ngưng hoạt động trong danh sách của bạn. Hãy chọn \"Kích hoạt lại\" trên thẻ của kỹ thuật viên."),
  TECHNICIAN_ALREADY_LINKED: t("Kỹ thuật viên này đã có tài khoản."),
  EMAIL_IN_USE: t("Email này đang được sử dụng cho tài khoản cư dân hoặc chủ nhà. Vui lòng dùng email khác của kỹ thuật viên."),
  INVITATION_INVALID: t("Lời mời không hợp lệ, đã được sử dụng hoặc đã hết hạn. Vui lòng liên hệ chủ nhà để được gửi lại."),
  CONCURRENCY_CONFLICT: t("Dữ liệu vừa được thay đổi bởi một thao tác khác. Vui lòng tải lại trang và thử lại."),
  PASSWORD_POLICY: t("Mật khẩu tối thiểu 8 ký tự, gồm cả chữ và số."),
  PASSWORD_MISMATCH: t("Mật khẩu xác nhận không khớp."),
  NETWORK: t("Không kết nối được máy chủ SmartLiving. Vui lòng thử lại sau."),
  HTTP_401: t("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại."),
  HTTP_403: t("Bạn không có quyền thực hiện thao tác này."),
};

const FIELD_LABEL: Record<string, string> = {
  fullName: t("họ tên"),
  phone: t("số điện thoại"),
  specialty: t("chuyên môn"),
  email: "email",
  password: t("mật khẩu"),
  confirmPassword: t("xác nhận mật khẩu"),
  status: t("trạng thái"),
};

export function describeTechnicianError(error: unknown): string {
  if (!(error instanceof TechnicianApiError)) return t("Đã xảy ra lỗi không mong muốn. Vui lòng thử lại.");
  // Name the field only for "missing" / "invalid"; the other messages already say what is wrong.
  // The invitation link is not a field the user can fix.
  const field = error.field && error.field !== "token" ? FIELD_LABEL[error.field] ?? error.field : null;
  if (field && error.code === "MSG02") return t("Vui lòng nhập {0}.", field);
  if (field && error.code === "MSG03") return t("Vui lòng kiểm tra lại {0}.", field);
  return CODE_MESSAGE[error.code] ?? error.message;
}
