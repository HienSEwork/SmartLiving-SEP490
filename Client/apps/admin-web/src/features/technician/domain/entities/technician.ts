// FE-14 Technician Management — domain types mirroring the Core API DTOs (docs/api/maintenance.md).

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

/** Result of an invitation: linked at once (existing technician account) or an email was (or could not be) sent. */
export interface InviteResult {
  technician: TechnicianDetail;
  linked: boolean;
  emailSent: boolean;
}

/** What the public invitation page shows; the email is masked by the server. */
export interface InvitationPreview {
  technicianName: string;
  ownerName: string;
  email: string;
  expiresAt: string;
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

export interface TechnicianInput {
  fullName: string;
  phone: string;
  specialty: string;
  /** UC-65 only: email of an existing account that already has the Technician role. */
  userEmail?: string;
}

export const AVAILABILITY_LABEL: Record<TechnicianAvailability, string> = {
  Available: "Sẵn sàng",
  Busy: "Đang bận",
  Off: "Nghỉ",
};

export const STATUS_LABEL: Record<TechnicianStatus, string> = {
  Active: "Đang hoạt động",
  Inactive: "Ngưng hoạt động",
};

export const ACCOUNT_STATUS_LABEL: Record<TechnicianAccountStatus, string> = {
  Linked: "Đã liên kết",
  Invited: "Đã mời, chờ tạo",
  InvitationExpired: "Lời mời hết hạn",
  None: "Chưa có",
};

export const PROGRESS_LABEL: Record<string, string> = {
  Assigned: "Chờ nhận việc",
  Accepted: "Đã nhận việc",
  InProgress: "Đang thực hiện",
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
  MSG02: "Vui lòng nhập đầy đủ thông tin bắt buộc.",
  MSG03: "Dữ liệu không hợp lệ, vui lòng kiểm tra lại.",
  MSG04: "Thông tin đã tồn tại (trùng số điện thoại hoặc tài khoản đã được liên kết).",
  NOT_FOUND: "Không tìm thấy kỹ thuật viên hoặc tài khoản.",
  TECHNICIAN_ROLE_REQUIRED: "Tài khoản liên kết chưa có vai trò Kỹ thuật viên. Hãy nhờ quản trị viên cấp quyền.",
  ACCOUNT_LOCKED: "Tài khoản liên kết đang bị khoá.",
  TECHNICIAN_HAS_OPEN_TASKS: "Kỹ thuật viên còn việc chưa hoàn thành. Hãy giao lại hoặc huỷ phân công trước.",
  INVALID_STATUS: "Kỹ thuật viên đã ở trạng thái này.",
  TECHNICIAN_INACTIVE: "Kỹ thuật viên đã ngưng hoạt động. Hãy kích hoạt lại trước khi mời.",
  TECHNICIAN_ALREADY_LINKED: "Kỹ thuật viên này đã có tài khoản.",
  EMAIL_IN_USE: "Email này đã thuộc một tài khoản SmartLiving khác (ví dụ cư dân hoặc chủ nhà) nên không dùng được cho lời mời này.",
  INVITATION_INVALID: "Lời mời không hợp lệ, đã được dùng hoặc đã hết hạn. Hãy nhờ chủ nhà gửi lại lời mời.",
  PASSWORD_POLICY: "Mật khẩu tối thiểu 8 ký tự, gồm cả chữ và số.",
  PASSWORD_MISMATCH: "Mật khẩu xác nhận không khớp.",
  NETWORK: "Không kết nối được máy chủ SmartLiving. Hãy kiểm tra API Gateway đang chạy.",
  HTTP_401: "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
  HTTP_403: "Bạn không có quyền thực hiện thao tác này.",
};

const FIELD_LABEL: Record<string, string> = {
  fullName: "họ tên",
  phone: "số điện thoại",
  specialty: "chuyên môn",
  userEmail: "email tài khoản",
  email: "email",
  password: "mật khẩu",
  confirmPassword: "xác nhận mật khẩu",
  status: "trạng thái",
};

export function describeTechnicianError(error: unknown): string {
  if (!(error instanceof TechnicianApiError)) return "Đã xảy ra lỗi không mong muốn. Vui lòng thử lại.";
  const base = CODE_MESSAGE[error.code] ?? error.message;
  // The invitation link is not a field the user can fix.
  const field = error.field && error.field !== "token" ? FIELD_LABEL[error.field] ?? error.field : null;
  return field ? `${base} (Trường: ${field})` : base;
}
