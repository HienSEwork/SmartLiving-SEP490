// FE-10 … FE-13 Maintenance — domain types mirroring the Core API DTOs (docs/api/maintenance.md) and the labels
// shown in the portal. Enum values are the exact strings the API returns.

import { t } from "../../../../shared/i18n/language";
import { hasAllowedContent } from "../../../../shared/lib/fileType";

export type RequestStatus =
  | "Pending" | "Assigned" | "Accepted" | "InProgress" | "Completed" | "Closed" | "Rejected" | "Cancelled";
/** "Low" only comes back on old requests and is shown as the normal level ("Medium"). */
export type Priority = "Low" | "Medium" | "High" | "Urgent";
/** The levels a person can choose, most urgent first. */
export const PRIORITIES: Priority[] = ["Urgent", "High", "Medium"];
export const priorityLevel = (priority: Priority): Priority => (priority === "Low" ? "Medium" : priority);
export type TaskProgress = "Assigned" | "Accepted" | "InProgress" | "Completed" | "Failed" | "Cancelled";
export type AssignmentStatus = "Active" | "Reassigned" | "Cancelled" | "Completed";
export type CostParty = "Owner" | "Resident" | "Shared";
export type Availability = "Available" | "Busy" | "Off";

export interface RequestSummary {
  id: string;
  requestNo: string;
  roomId: string;
  roomCode: string;
  miniHouseId: string;
  miniHouseName: string;
  residentName: string;
  category: string;
  title: string;
  priority: Priority;
  status: RequestStatus;
  technicianId: string | null;
  technicianName: string | null;
  createdAt: string;
  updatedAt: string;
  completedAt: string | null;
  /** Photos the resident attached to the report. */
  reportImageCount: number;
  /** A technician quote waits for the owner's decision (always false for residents). */
  hasPendingQuote: boolean;
  /** Resident share of the cost not collected or waived yet. */
  residentShareDue: number | null;
  /** BR-38: the resident has to agree (WaitingResident) or the owner has to answer a refusal (ResidentDisagreed). */
  costConsent: CostConsent | null;
  /** Residents: this account answers the cost (the room head, or the reporter when the room has none). */
  canAnswerCost?: boolean;
  /** Owner: who owes residentShareDue; not always the resident who reported. */
  shareDebtorName?: string | null;
  /** The technician accepted other work at that time; the owner should reassign or cancel and book another time. */
  scheduleConflict?: boolean;
  /** The price is settled after the appointment: the owner has to set the repair date. */
  needsRepairDate?: boolean;
}

/** What an appointment is for: work that needs a quote first is inspected, then repaired once the price is settled. */
export type VisitPurpose = "Inspection" | "Repair";

export interface VisitState {
  visitPurpose: VisitPurpose;
  needsRepairDate: boolean;
}

export type CostConsent = "WaitingResident" | "ResidentDisagreed" | "Unagreed";

/** BR-38 resident agreement to pay part of an approved quote before the repair. */
export type ResidentConsent = "NotNeeded" | "Pending" | "Agreed" | "Disagreed" | "OwnerDecided";

/** Days the owner waits for the resident before deciding alone (same as the API). */
export const CONSENT_WAIT_DAYS = 1;

export const RESIDENT_CONSENT_LABEL: Record<ResidentConsent, string> = {
  NotNeeded: t("Cư dân không phải trả"),
  Pending: t("Chờ cư dân đồng ý"),
  Agreed: t("Cư dân đã đồng ý"),
  Disagreed: t("Cư dân không đồng ý"),
  OwnerDecided: t("Chủ nhà quyết định sửa"),
};

export interface Attachment {
  id: string;
  stage: "Report" | "Before" | "After";
  fileUrl: string;
  contentType: string;
  eventId: string | null;
  uploadedBy: string;
  uploadedAt: string;
}

export interface AiDiagnosisSummary {
  id: string;
  imageUrl: string;
  equipmentType: string | null;
  faultLabel: string | null;
  confidence: number | null;
  guidance: string | null;
  createdAt: string;
}

/** Main reason a technician could not repair; the server keeps the same list (TaskFailureCode). */
export type FailureCode =
  | "MissingParts" | "MissingTools" | "NeedsReplacement" | "WrongSpecialty" | "UnknownCause" | "NoAccess" | "CostNotAgreed" | "Other";

/** Choices of the report form; `detail` = the technician has to write which part, tool or problem. */
export const FAILURE_REASONS: { code: FailureCode; label: string; detail: boolean; example: string }[] = [
  { code: "MissingParts", label: t("Thiếu linh kiện, vật tư"), detail: true, example: t("VD: Cần máy nén 1HP, gas R32") },
  { code: "MissingTools", label: t("Thiếu dụng cụ chuyên dụng"), detail: true, example: t("VD: Cần máy hút chân không") },
  { code: "NeedsReplacement", label: t("Hỏng nặng, cần thay thiết bị mới"), detail: false, example: t("VD: Dàn nóng mục, sửa tốn hơn mua mới") },
  { code: "WrongSpecialty", label: t("Không đúng chuyên môn"), detail: false, example: t("VD: Lỗi do đường điện, cần thợ điện") },
  { code: "UnknownCause", label: t("Chưa tìm ra nguyên nhân"), detail: false, example: t("VD: Lỗi chập chờn, lúc đến máy chạy bình thường") },
  { code: "NoAccess", label: t("Không vào được phòng hoặc không gặp cư dân"), detail: false, example: t("VD: Gọi hai lần không ai mở cửa") },
  { code: "CostNotAgreed", label: t("Chưa thống nhất được chi phí"), detail: false, example: t("VD: Chủ nhà muốn tham khảo giá thêm") },
  { code: "Other", label: t("Lý do khác"), detail: true, example: t("VD: Toà nhà đang cúp điện") },
];

export interface Assignment extends VisitState {
  id: string;
  technicianId: string;
  technicianName: string;
  /** Empty for a technician looking at someone else's earlier work. */
  technicianPhone: string;
  specialty: string;
  assignedAt: string;
  scheduledAt: string | null;
  /** How long the technician expects the work to take; null until they accept it. */
  durationMinutes: number | null;
  note: string | null;
  status: AssignmentStatus;
  updatedAt: string;
  taskId: string | null;
  taskProgress: TaskProgress | null;
  result: string | null;
  failureReason: string | null;
  /** Null on reports made before the reason list existed. */
  failureCode: FailureCode | null;
  materialCost: number | null;
  laborCost: number | null;
  startedAt: string | null;
  completedAt: string | null;
  /** The owner wants a quote approved before the repair starts. */
  quoteRequired: boolean;
  /** Amount (VND) the owner expects the repair to stay within; hidden from the resident. */
  costLimit: number | null;
  /** The technician accepted other work at that time, so this booking cannot be accepted. */
  scheduleConflict?: boolean;
}

export type QuoteStatus = "Pending" | "Approved" | "Rejected" | "Cancelled";

/**
 * Price the technician proposes before the repair and the owner's decision. The resident sees only the quotes they are asked
 * to pay part of (BR-38).
 */
export interface Quote {
  id: string;
  assignmentId: string;
  materialCost: number;
  laborCost: number;
  totalCost: number;
  note: string;
  status: QuoteStatus;
  submittedBy: string;
  submittedByName: string;
  submittedAt: string;
  decidedBy: string | null;
  decidedByName: string | null;
  decidedAt: string | null;
  decisionNote: string | null;
  /** Who pays, set when approved (null on older quotes). */
  costParty: CostParty | null;
  residentShare: number | null;
  residentConsent: ResidentConsent;
  consentRequestedAt: string | null;
  residentNote: string | null;
  residentRespondedAt: string | null;
  consentRevisions: number;
}

export interface TimelineEvent {
  id: string;
  assignmentId: string | null;
  action: string;
  fromStatus: string | null;
  toStatus: string | null;
  note: string | null;
  actorUserId: string;
  actorName: string;
  actorRole: string;
  createdAt: string;
  attachments: Attachment[];
}

export interface Assessment {
  id: string;
  costParty: CostParty;
  /** Owner-approved breakdown (total = materials + labour); null on assessments recorded before it existed. */
  materialCost: number | null;
  laborCost: number | null;
  totalCost: number;
  residentShare: number;
  note: string | null;
  assessedBy: string;
  assessedAt: string;
  /** Collection of the resident share: None (nothing owed), Pending, Collected or Waived. */
  shareStatus: ShareStatus;
  settledAt: string | null;
  settlementNote: string | null;
  /** The monthly due (FE-23) the share was added to, and when. */
  monthlyDueId: string | null;
  billedAt: string | null;
  /** BR-38 resident answer when the share needed their confirmation, and the owner's re-assessments (at most 1). */
  residentNote: string | null;
  residentRespondedAt: string | null;
  revisions: number;
}

export type ShareStatus = "None" | "Pending" | "Billed" | "Collected" | "Waived" | "Awaiting" | "Disputed" | "Unagreed";

export const SHARE_STATUS_LABEL: Record<ShareStatus, string> = {
  None: t("Không có"),
  Pending: t("Sẽ cộng vào hóa đơn tháng tới"),
  Billed: t("Đã cộng vào khoản thu tháng"),
  Collected: t("Đã thu"),
  Waived: t("Đã miễn"),
  Awaiting: t("Chờ cư dân xác nhận"),
  Disputed: t("Cư dân phản đối"),
  Unagreed: t("Đóng khi chưa đồng ý (không tự thu)"),
};

export interface RequestDetail {
  id: string;
  requestNo: string;
  category: string;
  title: string;
  description: string;
  priority: Priority;
  status: RequestStatus;
  preferredTime: string | null;
  cancelReason: string | null;
  createdAt: string;
  updatedAt: string;
  completedAt: string | null;
  closedAt: string | null;
  location: { miniHouseId: string; miniHouseName: string; roomId: string; roomCode: string };
  /** The phone is given to the owner and administrators only. */
  resident: { id: string; fullName: string; phone: string | null };
  /** Null for the owner. */
  owner: { fullName: string; phone: string | null } | null;
  attachments: Attachment[];
  aiDiagnosis: AiDiagnosisSummary | null;
  currentAssignment: Assignment | null;
  assignments: Assignment[];
  timeline: TimelineEvent[];
  assessment: Assessment | null;
  canEdit: boolean;
  canCancel: boolean;
  /** False once the owner has set the priority. */
  canChangePriority: boolean;
  quotes: Quote[];
  /** The viewer answers the cost the residents pay: the room head (contract holder living there), or the reporter when there is none. */
  canAnswerCost: boolean;
  /** The room head asked about the cost; null when the room has none. */
  costPayerName: string | null;
  /** Owner: someone else agreed to the cost, so the present room head has to confirm the share first. */
  costPayerChanged?: boolean;
}

export interface TaskSummary extends VisitState {
  id: string;
  assignmentId: string;
  assignmentStatus: AssignmentStatus;
  requestId: string;
  requestNo: string;
  category: string;
  title: string;
  priority: Priority;
  progress: TaskProgress;
  requestStatus: RequestStatus;
  roomCode: string;
  miniHouseName: string;
  address: string;
  assignedAt: string;
  scheduledAt: string | null;
  completedAt: string | null;
  /** The technician's quote waits for the owner's decision. */
  hasPendingQuote: boolean;
  /** BR-38: the approved quote waits for the resident to agree; the work cannot start. */
  awaitingResident?: boolean;
  /** The owner wants an approved quote before the repair and the technician has not sent one (or it was rejected). */
  needsQuote?: boolean;
  /** Clashes with work the technician already accepted (with any owner); it cannot be accepted. */
  scheduleConflict?: boolean;
}

export interface TaskDetail extends VisitState {
  id: string;
  assignmentId: string;
  assignmentStatus: AssignmentStatus;
  progress: TaskProgress;
  requestId: string;
  requestNo: string;
  category: string;
  title: string;
  description: string;
  priority: Priority;
  requestStatus: RequestStatus;
  preferredTime: string | null;
  location: {
    miniHouseId: string;
    miniHouseName: string;
    address: string;
    latitude: number | null;
    longitude: number | null;
    roomId: string;
    roomCode: string;
    floor: number | null;
  };
  residentName: string;
  residentPhone: string | null;
  ownerName: string;
  ownerPhone: string | null;
  assignedAt: string;
  scheduledAt: string | null;
  /** How long the technician expects the work to take; null until they accept it. */
  durationMinutes: number | null;
  assignmentNote: string | null;
  note: string | null;
  result: string | null;
  failureReason: string | null;
  materialCost: number | null;
  laborCost: number | null;
  startedAt: string | null;
  completedAt: string | null;
  attachments: Attachment[];
  aiDiagnosis: AiDiagnosisSummary | null;
  progressNotes: TimelineEvent[];
  quoteRequired: boolean;
  costLimit: number | null;
  quotes: Quote[];
  /** Earlier visits of this request that did not fix it (no price, no phone); missing from an API started before this field. */
  previousRepairs?: PreviousRepair[];
}

export interface PreviousRepair {
  technicianName: string;
  specialty: string;
  completedAt: string | null;
  failureCode: FailureCode | null;
  failureReason: string | null;
  result: string | null;
  attachments: Attachment[];
}

export interface HistoryItem {
  id: string;
  requestNo: string;
  roomId: string;
  roomCode: string;
  miniHouseId: string;
  miniHouseName: string;
  category: string;
  title: string;
  description: string;
  priority: Priority;
  status: RequestStatus;
  technicianId: string | null;
  technicianName: string | null;
  taskProgress: TaskProgress | null;
  result: string | null;
  failureReason: string | null;
  createdAt: string;
  completedAt: string | null;
  closedAt: string | null;
}

/** Room the signed-in resident currently occupies and can report an issue for (UC-45, BR-08). */
export interface ReportableRoom {
  roomId: string;
  roomCode: string;
  floor: number | null;
  miniHouseId: string;
  miniHouseName: string;
  address: string;
}

/** Technician as returned by /technicians (used by the assignment picker and the technician's own screen). */
export interface TechnicianOption {
  id: string;
  fullName: string;
  phone: string;
  specialty: string;
  rating: number | null;
  availability: Availability;
  status: "Active" | "Inactive";
  userId: string | null;
  openTaskCount: number;
}

/** A time the signed-in technician entered as busy; the note is only theirs to see. */
export interface MyBusyTime {
  id: string;
  start: string;
  end: string;
  note: string | null;
}

/** A time the technician cannot be booked: work with any owner, or a busy time they entered. Which one is not told. */
export interface TechnicianBusySlot {
  start: string;
  end: string;
}

/** One owner's roster entry for the signed-in technician (one login can work for several owners). */
export interface MyTechnicianTeam {
  technicianId: string;
  ownerId: string;
  ownerName: string;
  fullName: string;
  phone: string;
  specialty: string;
  status: "Active" | "Inactive";
  openTaskCount: number;
}

/**
 * The signed-in technician. Name, phone, specialty and availability are their own and the same for every team;
 * `specialty` (and possibly `phone`) is null while the account is in no team yet.
 */
export interface MyTechnicianProfile {
  fullName: string;
  availability: Availability;
  openTaskCount: number;
  teams: MyTechnicianTeam[];
  email: string;
  phone: string | null;
  specialty: string | null;
}

/** A pending invitation to join an owner's team, shown to an existing technician account. */
export interface MyTechnicianInvitation {
  id: string;
  ownerName: string;
  createdAt: string;
  expiresAt: string;
}

/** Accepting an invitation: the roster entry the technician now has with that owner. */
export interface JoinedTeam {
  technicianId: string;
  profile: MyTechnicianProfile;
}

// ------------------------------------------------------------------ inputs
export interface RequestForm {
  roomId?: string;
  category: string;
  title: string;
  description: string;
  priority: Priority;
  /** ISO date-time (UTC) or empty. */
  preferredTime?: string;
  /** UC-48 only: report photos to delete; new photos are sent as files. */
  removeAttachmentIds?: string[];
}

export interface CompleteForm {
  outcome: "Success" | "Failed";
  result: string;
  failureCode?: FailureCode;
  /** Detail of the chosen reason. */
  failureReason?: string;
}

/** The technician's quote (materials + labour, VND) with a note describing the work and the materials. */
export interface QuoteForm {
  materialCost?: number;
  laborCost?: number;
  note: string;
}

/** UC-64: the owner finalises materials and labour (each defaults to the approved quote); total = materials + labour. */
export interface AssessmentForm {
  costParty: CostParty;
  materialCost?: number;
  laborCost?: number;
  residentShare?: number;
  note?: string;
}

/** BR-38 who pays an approved quote; <c>proceedNow</c> lets urgent work start before the resident agrees. */
export interface CostShareForm {
  costParty: CostParty;
  residentShare?: number;
  proceedNow?: boolean;
}

export interface HistoryFilter {
  miniHouseId?: string;
  roomId?: string;
  technicianId?: string;
  status?: RequestStatus | "";
  from?: string;
  to?: string;
}

// ------------------------------------------------------------------ labels
export const STATUS_LABEL: Record<RequestStatus, string> = {
  Pending: t("Chờ phân công"),
  Assigned: t("Đã phân công"),
  Accepted: t("Đã nhận việc"),
  InProgress: t("Đang sửa chữa"),
  Completed: t("Đã hoàn thành"),
  Closed: t("Đã đóng"),
  Rejected: t("Bị từ chối"),
  Cancelled: t("Đã huỷ"),
};

export const PRIORITY_LABEL: Record<Priority, string> = {
  Urgent: t("Khẩn cấp"),
  High: t("Cao"),
  Medium: t("Bình thường"),
  Low: t("Bình thường"),
};

export const PROGRESS_LABEL: Record<TaskProgress, string> = {
  Assigned: t("Chờ nhận việc"),
  Accepted: t("Đã nhận việc"),
  InProgress: t("Đang thực hiện"),
  Completed: t("Hoàn thành"),
  Failed: t("Không thành công"),
  Cancelled: t("Đã huỷ"),
};

export const ASSIGNMENT_LABEL: Record<AssignmentStatus, string> = {
  Active: t("Đang hiệu lực"),
  Reassigned: t("Đã chuyển giao"),
  Cancelled: t("Đã huỷ"),
  Completed: t("Đã hoàn thành"),
};

export const COST_PARTY_LABEL: Record<CostParty, string> = {
  Owner: t("Chủ nhà chịu"),
  Resident: t("Cư dân chịu"),
  Shared: t("Chia sẻ chi phí"),
};

export const AVAILABILITY_LABEL: Record<Availability, string> = {
  Available: t("Sẵn sàng"),
  Busy: t("Đang bận"),
  Off: t("Nghỉ"),
};

export const EVENT_LABEL: Record<string, string> = {
  Created: t("Cư dân tạo yêu cầu"),
  Updated: t("Cư dân cập nhật nội dung"),
  Cancelled: t("Yêu cầu bị huỷ"),
  Assigned: t("Phân công kỹ thuật viên"),
  Reassigned: t("Giao lại cho kỹ thuật viên khác"),
  AssignmentCancelled: t("Huỷ phân công"),
  Accepted: t("Kỹ thuật viên nhận việc"),
  Progress: t("Cập nhật tiến độ"),
  Completed: t("Hoàn thành sửa chữa"),
  Failed: t("Sửa chữa không thành công"),
  Assessed: t("Chủ nhà đánh giá chi phí"),
  QuoteSubmitted: t("Kỹ thuật viên gửi báo giá"),
  QuoteApproved: t("Chủ nhà duyệt báo giá"),
  QuoteRejected: t("Chủ nhà từ chối báo giá"),
  ShareCollected: t("Chủ nhà đã thu phần cư dân chịu"),
  ShareWaived: t("Chủ nhà miễn phần cư dân chịu"),
  ConsentRequested: t("Đề nghị cư dân chịu chi phí"),
  ResidentAgreed: t("Cư dân đồng ý chi phí"),
  ResidentDisagreed: t("Cư dân không đồng ý chi phí"),
  OwnerDecided: t("Chủ nhà quyết định"),
  Rejected: t("Chủ nhà từ chối yêu cầu"),
  PriorityChanged: t("Chủ nhà đổi mức ưu tiên"),
  Rescheduled: t("Chủ nhà đổi giờ hẹn"),
};

export const ROLE_LABEL: Record<string, string> = {
  RESIDENT: t("Cư dân"),
  OWNER: t("Chủ nhà"),
  TECHNICIAN: t("Kỹ thuật viên"),
  ADMIN: t("Quản trị viên"),
};

/** Equipment categories offered in the forms; the API accepts any text up to 50 characters. */
export const CATEGORIES: { value: string; label: string }[] = [
  { value: "Electrical", label: t("Điện & chiếu sáng") },
  { value: "Plumbing", label: t("Cấp thoát nước") },
  { value: "AirConditioner", label: t("Máy lạnh / điều hoà") },
  { value: "Appliance", label: t("Thiết bị gia dụng") },
  { value: "Furniture", label: t("Nội thất & cửa") },
  { value: "Internet", label: t("Internet & thiết bị mạng") },
  { value: "Other", label: t("Khác") },
];

export function categoryLabel(value: string): string {
  return CATEGORIES.find((c) => c.value.toLowerCase() === value.toLowerCase())?.label ?? value;
}

export const QUOTE_STATUS_LABEL: Record<QuoteStatus, string> = {
  Pending: t("Chờ chủ nhà duyệt"),
  Approved: t("Đã duyệt"),
  Rejected: t("Bị từ chối"),
  Cancelled: t("Đã huỷ (đổi kỹ thuật viên)"),
};

/** Same limits as the server: accepted work takes 30 minutes to 8 hours, then 30 minutes to travel and rest. */
export const WORK_RULES = { minMinutes: 30, maxMinutes: 480, restMinutes: 30 } as const;

/** 90 → "1 giờ 30 phút". */
export function formatDuration(minutes: number | null | undefined): string {
  if (minutes == null) return "—";
  const hours = Math.floor(minutes / 60);
  const rest = minutes % 60;
  if (hours === 0) return t("{0} phút", rest);
  return rest === 0 ? t("{0} giờ", hours) : t("{0} giờ {1} phút", hours, rest);
}

/** MSG01 (Report 3 §5.3): shown when a list or filter has no matching records. */
export const MSG01 = t("Không tìm thấy dữ liệu phù hợp.");

/** Client-side mirror of the server image rules (BR-31 attachments): JPEG / PNG / WebP, 5 MB, at most 5 per request. */
export const IMAGE_RULES = { maxFiles: 5, maxBytes: 5 * 1024 * 1024, types: ["image/jpeg", "image/png", "image/webp"] } as const;

/**
 * True when the first bytes of the file are a JPEG, PNG or WebP signature. The browser derives `file.type` from the file
 * extension, so a renamed document passes that check; the server checks the content again and stays the authority.
 */
export function hasImageSignature(file: Blob): Promise<boolean> {
  return hasAllowedContent(file, IMAGE_RULES.types);
}

// ------------------------------------------------------------------ errors
/** Error returned by the Core API: `{ success: false, code, message, field }`. */
export class MaintenanceApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly code: string,
    message: string,
    public readonly field: string | null = null,
  ) {
    super(message);
    this.name = "MaintenanceApiError";
  }
}

/** Vietnamese text for the business error codes (docs/api/maintenance.md); the API message is the fallback. */
const CODE_MESSAGE: Record<string, string> = {
  MSG02: t("Vui lòng nhập đầy đủ thông tin bắt buộc."),
  MSG03: t("Dữ liệu không hợp lệ, vui lòng kiểm tra lại."),
  MSG04: t("Bản ghi này đã tồn tại."),
  NOT_FOUND: t("Không tìm thấy dữ liệu hoặc bạn không có quyền xem."),
  FORBIDDEN: t("Bạn không có quyền thực hiện thao tác này."),
  ROOM_NOT_OCCUPIED: t("Bạn chỉ có thể báo sự cố cho phòng mình đang ở."),
  PRIORITY_LOCKED: t("Chủ nhà đã chỉnh mức ưu tiên nên bạn không đổi được nữa."),
  REQUEST_LOCKED: t("Yêu cầu đã được phân công nên không thể chỉnh sửa nữa."),
  INVALID_STATUS: t("Thao tác không hợp lệ với trạng thái hiện tại."),
  TECHNICIAN_INACTIVE: t("Kỹ thuật viên đã ngưng hoạt động."),
  TECHNICIAN_UNAVAILABLE: t("Kỹ thuật viên hiện không sẵn sàng nhận việc mới."),
  TECHNICIAN_TIME_CONFLICT: t("Kỹ thuật viên đã có lịch hẹn khác trong khoảng thời gian này. Vui lòng chọn giờ khác."),
  TECHNICIAN_BUSY: t("Giờ hẹn nằm trong lịch bận kỹ thuật viên đã khai."),
  BUSY_TIME_OVERLAP: t("Khoảng thời gian này trùng với lịch bận bạn đã khai. Hãy xoá lịch cũ hoặc chọn giờ khác."),
  SCHEDULE_OUTSIDE_HOURS: t("Lịch hẹn phải bắt đầu trong giờ làm việc 07:00–19:30. Chỉ việc khẩn cấp mới được hẹn buổi tối, đến 21:30."),
  TECHNICIAN_NO_ACCOUNT: t("Kỹ thuật viên chưa có tài khoản SmartLiving nên không thể nhận việc. Hãy mời họ tạo tài khoản ở trang Kỹ thuật viên."),
  ASSIGNMENT_COMPLETED: t("Công việc đã hoàn thành, không thể giao lại hoặc huỷ."),
  TASK_NOT_ASSIGNED_TO_YOU: t("Công việc này được giao cho kỹ thuật viên khác."),
  TASK_NOT_ACCEPTED: t("Bạn cần nhận việc trước khi cập nhật hoặc hoàn thành."),
  TASK_CLOSED: t("Công việc này đã được chuyển giao hoặc huỷ."),
  TECHNICIAN_HAS_OPEN_TASKS: t("Kỹ thuật viên còn việc chưa hoàn thành. Hãy giao lại hoặc huỷ trước."),
  TECHNICIAN_ROLE_REQUIRED: t("Tài khoản liên kết chưa có vai trò Kỹ thuật viên. Hãy nhờ quản trị viên cấp quyền."),
  ACCOUNT_LOCKED: t("Tài khoản liên kết đang bị khoá."),
  CONCURRENCY_CONFLICT: t("Dữ liệu vừa được người khác thay đổi. Vui lòng tải lại và thử lại."),
  QUOTE_REQUIRED: t("Chủ nhà yêu cầu báo giá được duyệt trước khi sửa. Hãy gửi báo giá trước."),
  QUOTE_NOT_APPROVED: t("Chủ nhà chưa duyệt báo giá của bạn. Hãy chờ quyết định hoặc gửi báo giá mới."),
  QUOTE_PENDING: t("Báo giá trước của bạn đang chờ chủ nhà duyệt. Hãy chờ quyết định."),
  RESIDENT_CONSENT_PENDING: t("Cư dân chưa đồng ý phần chi phí của báo giá. Hãy chờ chủ nhà báo bắt đầu sửa."),
  COST_CHANGED: t("Chủ nhà vừa thay đổi số tiền. Vui lòng tải lại và xem số tiền mới."),
  REVISION_LIMIT: t("Đã điều chỉnh 1 lần. Bạn chỉ có thể tự chịu chi phí hoặc quyết định tiếp tục."),
  TOO_EARLY: t("Cư dân vẫn còn thời gian trả lời (1 ngày)."),
  NETWORK: t("Không kết nối được máy chủ SmartLiving. Hãy kiểm tra API Gateway đang chạy."),
  HTTP_401: t("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại."),
  HTTP_403: t("Bạn không có quyền thực hiện thao tác này."),
};

const FIELD_LABEL: Record<string, string> = {
  roomId: t("phòng"),
  category: t("hạng mục"),
  title: t("tiêu đề"),
  description: t("mô tả"),
  priority: t("mức ưu tiên"),
  preferredTime: t("thời gian mong muốn"),
  images: t("hình ảnh"),
  removeAttachmentIds: t("ảnh cần xoá"),
  technicianId: t("kỹ thuật viên"),
  scheduledAt: t("lịch hẹn"),
  durationMinutes: t("thời gian làm"),
  note: t("ghi chú"),
  reason: t("lý do"),
  costLimit: t("hạn mức chi phí"),
  decision: t("quyết định"),
  outcome: t("kết quả"),
  result: t("kết quả xử lý"),
  failureCode: t("lý do không sửa được"),
  failureReason: t("chi tiết lý do"),
  materialCost: t("tiền vật tư"),
  laborCost: t("tiền công thợ"),
  costParty: t("bên chịu chi phí"),
  residentShare: t("phần cư dân chịu"),
  fullName: t("họ tên"),
  phone: t("số điện thoại"),
  specialty: t("chuyên môn"),
  userEmail: t("email tài khoản"),
  availability: t("trạng thái sẵn sàng"),
  status: t("trạng thái"),
  to: t("đến ngày"),
};

export function describeError(error: unknown): string {
  if (!(error instanceof MaintenanceApiError)) return t("Đã xảy ra lỗi không mong muốn. Vui lòng thử lại.");
  // The server checks the file content, so the generic MSG03 text would hide why the photo was refused.
  if (error.code === "MSG03" && error.field === "images") {
    return t("Ảnh đính kèm không hợp lệ: chỉ nhận ảnh JPG, PNG hoặc WebP, mỗi ảnh tối đa 5 MB và tối đa 5 ảnh.");
  }
  // Accepting a task: the server says which time is in the way, the general text would hide it.
  if (error.field === "durationMinutes") return error.message;
  const base = CODE_MESSAGE[error.code] ?? error.message;
  const field = error.field ? FIELD_LABEL[error.field] ?? error.field : null;
  return field && (error.code === "MSG02" || error.code === "MSG03") ? t("{0} (Trường: {1})", base, field) : base;
}
