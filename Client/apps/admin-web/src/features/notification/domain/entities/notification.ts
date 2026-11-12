// FE-19 Notification Management — domain types and client-side validation (the Core API re-checks everything).

/** Same values as the Core API (Notifications.Type CHECK constraint). */
export type NotificationType = "Maintenance" | "Bill" | "Payment" | "Contract" | "Announcement" | "System";

export const NOTIFICATION_TYPES: readonly NotificationType[] = ["Maintenance", "Bill", "Payment", "Contract", "Announcement", "System"];

export const TYPE_LABELS: Record<NotificationType, string> = {
  Maintenance: "Bảo trì & Kỹ thuật",
  Bill: "Hóa đơn",
  Payment: "Thanh toán",
  Contract: "Hợp đồng",
  Announcement: "Thông báo tòa nhà",
  System: "Hệ thống",
};

export interface NotificationItem {
  id: string;
  type: NotificationType;
  title: string;
  content: string;
  referenceType: string | null;
  referenceId: string | null;
  isRead: boolean;
  readAt: string | null;
  createdAt: string;
}

export interface NotificationPreference {
  type: NotificationType;
  inApp: boolean;
  push: boolean;
  email: boolean;
}

export interface AnnouncementInput {
  miniHouseId: string;
  title: string;
  content: string;
}

export interface AnnouncementResult {
  miniHouseId: string;
  title: string;
  recipientCount: number;
  publishedAt: string;
}

/** Query parameter that maintenance screens read to open a request's detail drawer directly. */
export const MAINTENANCE_REQUEST_PARAM = "request";

/** Query parameter that the payment screen (FE-23) reads to open a monthly due's detail directly. */
export const MONTHLY_DUE_PARAM = "due";

/**
 * Portal route that shows the record a notification refers to, for the viewer's role. Maintenance and monthly-due
 * links carry the record id so the detail opens directly. Residents see their maintenance requests and their dues;
 * technicians only their tasks, so other references get no link for them.
 */
export function actionUrl(item: NotificationItem, role?: string): string | null {
  const request = item.referenceType === "MaintenanceRequest" && item.referenceId
    ? `?${MAINTENANCE_REQUEST_PARAM}=${encodeURIComponent(item.referenceId)}`
    : "";
  const due = item.referenceType === "MonthlyDue" && item.referenceId
    ? `?${MONTHLY_DUE_PARAM}=${encodeURIComponent(item.referenceId)}`
    : "";
  if (role === "RESIDENT") {
    if (item.referenceType === "MaintenanceRequest") return `/my-maintenance${request}`;
    if (item.referenceType === "Invoice") return "/my-utilities";          // FE-09: the resident's utility bills
    if (item.referenceType === "IdentityDocument") return "/profile";
    if (item.referenceType === "AiAnomalyAlert") return "/ai?tab=anomalies";
    return item.referenceType === "MonthlyDue" ? `/payments${due}` : null;
  }
  if (role === "TECHNICIAN") return item.referenceType === "MaintenanceRequest" ? `/my-tasks${request}` : null;
  switch (item.referenceType) {
    case "IdentityDocument":
      // FE-02: a resident's new ID card waiting for the owner's verification.
      return item.referenceId ? `/identity-reviews?doc=${encodeURIComponent(item.referenceId)}` : "/identity-reviews";
    case "MaintenanceRequest":
      return `/maintenance${request}`;
    case "MonthlyDue":
      return `/payments${due}`;
    case "Payment":
      return "/payments";
    case "AiAnomalyAlert":
      return "/ai?tab=anomalies";
    case "Invoice":
      return "/billing";
    case "Contract":
      return "/contracts";
    case "MiniHouse":
      // Opens the Mini-House's documents & verification dialog.
      return item.referenceId ? `/minihouses?house=${encodeURIComponent(item.referenceId)}` : "/minihouses";
    default:
      return null;
  }
}

/** "Dọn thông báo cũ": read notifications older than these ages can be removed at once (0 = every read one). */
export const CLEAN_UP_OPTIONS: readonly { days: number; label: string }[] = [
  { days: 30, label: "Đã đọc, cũ hơn 30 ngày" },
  { days: 90, label: "Đã đọc, cũ hơn 3 tháng" },
  { days: 180, label: "Đã đọc, cũ hơn 6 tháng" },
  { days: 365, label: "Đã đọc, cũ hơn 1 năm" },
  { days: 0, label: "Tất cả thông báo đã đọc" },
];

/** Read notifications a clean-up of `days` would remove (same rule as the server). */
export function cleanUpTargets(items: NotificationItem[], days: number, now = new Date()): NotificationItem[] {
  const before = now.getTime() - days * 24 * 60 * 60 * 1000;
  return items.filter((n) => n.isRead && (days === 0 || new Date(n.createdAt).getTime() < before));
}

export type AnnouncementErrors = Partial<Record<keyof AnnouncementInput, string>>;

/** Same limits as NotificationService.PublishAnnouncementAsync. */
export const ANNOUNCEMENT_RULES = {
  title: { min: 3, max: 200 },
  content: { min: 10, max: 2000 },
} as const;

/** System notifications (account, security) are always shown in the app; the API rejects turning them off. */
export const LOCKED_IN_APP_TYPE: NotificationType = "System";

// Control characters other than line breaks and tabs.
// eslint-disable-next-line no-control-regex
const CONTROL_CHARS = /[\u0000-\u0008\u000B\u000C\u000E-\u001F\u007F]/;

/** UC-91: same rules as NotificationService.PublishAnnouncementAsync. */
export function validateAnnouncement(input: AnnouncementInput): AnnouncementErrors {
  const errors: AnnouncementErrors = {};
  const { title: t, content: c } = ANNOUNCEMENT_RULES;
  if (!input.miniHouseId) errors.miniHouseId = "Vui lòng chọn Mini-House.";

  const title = input.title.trim();
  if (!title) errors.title = "Vui lòng nhập tiêu đề.";
  else if (title.length < t.min || title.length > t.max) errors.title = `Tiêu đề phải từ ${t.min} đến ${t.max} ký tự.`;
  else if (/[\r\n\t]/.test(title) || CONTROL_CHARS.test(title)) errors.title = "Tiêu đề chỉ được viết trên một dòng.";

  const content = input.content.trim();
  if (!content) errors.content = "Vui lòng nhập nội dung.";
  else if (content.length < c.min || content.length > c.max) errors.content = `Nội dung phải từ ${c.min} đến ${c.max} ký tự.`;
  else if (CONTROL_CHARS.test(content)) errors.content = "Nội dung chứa ký tự không hợp lệ.";
  return errors;
}
