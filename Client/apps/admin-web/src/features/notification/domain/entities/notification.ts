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

/**
 * Portal route that shows the record a notification refers to, for the viewer's role. Maintenance links carry the
 * request id so the detail opens directly. Residents and technicians only have their own maintenance screens, so
 * other references get no link for them.
 */
export function actionUrl(item: NotificationItem, role?: string): string | null {
  const request = item.referenceType === "MaintenanceRequest" && item.referenceId
    ? `?${MAINTENANCE_REQUEST_PARAM}=${encodeURIComponent(item.referenceId)}`
    : "";
  if (role === "RESIDENT") return item.referenceType === "MaintenanceRequest" ? `/my-maintenance${request}` : null;
  if (role === "TECHNICIAN") return item.referenceType === "MaintenanceRequest" ? `/my-tasks${request}` : null;
  switch (item.referenceType) {
    case "MaintenanceRequest":
      return `/maintenance${request}`;
    case "MonthlyDue":
    case "Payment":
      return "/payments";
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
