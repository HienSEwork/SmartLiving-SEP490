export type NotificationType = "BILLING" | "MAINTENANCE" | "CONTRACT" | "GENERAL";

export interface NotificationItem {
  id: string;
  type: NotificationType;
  title: string;
  content: string;
  referenceType?: string;
  referenceId?: string;
  isRead: boolean;
  createdAt: string;
  actionUrl?: string;
}
