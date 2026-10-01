import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { NotificationItem } from "../../domain/entities/notification";

const FALLBACK_NOTIFICATIONS: NotificationItem[] = [
  {
    id: "notif-01",
    type: "BILLING",
    title: "Phát hành hóa đơn tiền nhà Tháng 10 / 2026",
    content: "Hóa đơn tiền nhà và chỉ số điện nước kỳ này đã sẵn sàng. Hạn thanh toán đến ngày 05/10/2026.",
    isRead: false,
    createdAt: "Vừa xong",
    actionUrl: "/billing",
  },
  {
    id: "notif-02",
    type: "MAINTENANCE",
    title: "Kỹ thuật viên đã tiếp nhận phiếu MR-202610-001",
    content: "Trần Văn Bình (Điện Lạnh) đã hẹn có mặt lúc 14:00 hôm nay để kiểm tra điều hòa phòng 104.",
    isRead: false,
    createdAt: "10 phút trước",
    actionUrl: "/maintenance",
  },
  {
    id: "notif-03",
    type: "CONTRACT",
    title: "Hợp đồng HDT-2024/DN-201 sắp hết hạn",
    content: "Hợp đồng thuê phòng 201 của cư dân Lê Hoàng Cường sẽ hết hạn vào ngày 20/11/2026. Vui lòng gửi thông báo gia hạn.",
    isRead: false,
    createdAt: "Hôm qua",
    actionUrl: "/contracts",
  },
  {
    id: "notif-04",
    type: "GENERAL",
    title: "Bảo dưỡng định kỳ bể nước ngầm tòa nhà",
    content: "Ban quản lý sẽ tiến hành thau rửa bể nước sinh hoạt từ 23:00 ngày 05/10 đến 03:00 sáng ngày 06/10.",
    isRead: true,
    createdAt: "2 ngày trước",
  },
];

export async function fetchNotifications(): Promise<NotificationItem[]> {
  try {
    const res = await fetch(`${GATEWAY_API_URL}/notifications`, { credentials: "omit" });
    if (!res.ok) throw new Error(`Gateway returned HTTP ${res.status}`);
    const data = await res.json();
    if (Array.isArray(data?.data) && data.data.length > 0) {
      return data.data.map((n: any) => ({
        id: n.id,
        type: (n.type?.toUpperCase() as any) || "GENERAL",
        title: n.title,
        content: n.content,
        referenceType: n.referenceType,
        referenceId: n.referenceId,
        isRead: n.isRead || false,
        createdAt: n.createdAt ? new Date(n.createdAt).toLocaleDateString("vi-VN") : "Hôm nay",
      }));
    }
    return FALLBACK_NOTIFICATIONS;
  } catch {
    return FALLBACK_NOTIFICATIONS;
  }
}
