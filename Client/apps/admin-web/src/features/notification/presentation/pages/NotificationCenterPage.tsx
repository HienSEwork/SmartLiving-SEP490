import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import type { NotificationItem, NotificationType } from "../../domain/entities/notification";
import { fetchNotifications } from "../../data/datasources/notificationApi";

export function NotificationCenterPage() {
  const [notifications, setNotifications] = useState<NotificationItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [typeFilter, setTypeFilter] = useState<"ALL" | NotificationType>("ALL");

  useEffect(() => {
    fetchNotifications().then((data) => {
      setNotifications(data);
      setLoading(false);
    });
  }, []);

  const unreadCount = notifications.filter((n) => !n.isRead).length;

  const handleMarkAllRead = () => {
    setNotifications(notifications.map((n) => ({ ...n, isRead: true })));
  };

  const filtered = notifications.filter((n) => {
    if (typeFilter === "ALL") return true;
    return n.type === typeFilter;
  });

  return (
    <div className="space-y-6">
      {/* Top Banner */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-[#18B878]">
            <span>Trung tâm Tin tức & Cảnh báo</span>
            <span>•</span>
            <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[#126B57]">FE-19</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">
            Thông Báo Hệ Thống
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Cập nhật biến động hóa đơn, tiến độ sửa chữa bảo trì, thời hạn hợp đồng và tin nhắn toàn tòa nhà.
          </p>
        </div>

        <div className="flex items-center gap-3">
          {unreadCount > 0 && (
            <button
              type="button"
              onClick={handleMarkAllRead}
              className="inline-flex items-center gap-2 rounded-xl border border-[#D5E5DD] bg-white px-4 py-2.5 text-xs font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
            >
              ✓ Đánh dấu tất cả đã đọc
            </button>
          )}
        </div>
      </div>

      {/* Filter Tabs */}
      <div className="flex items-center gap-2 border-b border-[#E1E9E6] pb-3">
        <button
          type="button"
          onClick={() => setTypeFilter("ALL")}
          className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
            typeFilter === "ALL"
              ? "bg-[#18B878] text-white shadow-sm"
              : "text-[#60758A] hover:bg-[#F4F8F6]"
          }`}
        >
          Tất cả ({notifications.length})
        </button>
        <button
          type="button"
          onClick={() => setTypeFilter("BILLING")}
          className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
            typeFilter === "BILLING"
              ? "bg-[#18B878] text-white shadow-sm"
              : "text-[#60758A] hover:bg-[#F4F8F6]"
          }`}
        >
          Hóa đơn & Tiền nhà
        </button>
        <button
          type="button"
          onClick={() => setTypeFilter("MAINTENANCE")}
          className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
            typeFilter === "MAINTENANCE"
              ? "bg-[#18B878] text-white shadow-sm"
              : "text-[#60758A] hover:bg-[#F4F8F6]"
          }`}
        >
          Bảo trì & Kỹ thuật
        </button>
        <button
          type="button"
          onClick={() => setTypeFilter("CONTRACT")}
          className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
            typeFilter === "CONTRACT"
              ? "bg-[#18B878] text-white shadow-sm"
              : "text-[#60758A] hover:bg-[#F4F8F6]"
          }`}
        >
          Hợp đồng & Cọc
        </button>
        <button
          type="button"
          onClick={() => setTypeFilter("GENERAL")}
          className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
            typeFilter === "GENERAL"
              ? "bg-[#18B878] text-white shadow-sm"
              : "text-[#60758A] hover:bg-[#F4F8F6]"
          }`}
        >
          Thông báo chung
        </button>
      </div>

      {/* Notifications List */}
      <div className="space-y-3">
        {loading ? (
          <div className="p-8 text-center text-sm text-[#60758A]">Đang tải thông báo...</div>
        ) : filtered.length === 0 ? (
          <div className="p-12 text-center rounded-3xl border border-[#E1E9E6] bg-white">
            <p className="text-sm font-semibold text-[#102A43]">Không có thông báo nào trong danh mục này</p>
          </div>
        ) : (
          filtered.map((item) => (
            <div
              key={item.id}
              className={`flex items-start justify-between rounded-2xl border p-4 transition-all ${
                item.isRead
                  ? "border-[#E1E9E6] bg-white"
                  : "border-emerald-200 bg-[#EEF7F2]/60 shadow-sm"
              }`}
            >
              <div className="flex items-start gap-3">
                <div
                  className={`mt-1 flex h-10 w-10 shrink-0 items-center justify-center rounded-xl ${
                    item.type === "BILLING"
                      ? "bg-blue-100 text-blue-700"
                      : item.type === "MAINTENANCE"
                      ? "bg-amber-100 text-amber-700"
                      : item.type === "CONTRACT"
                      ? "bg-purple-100 text-purple-700"
                      : "bg-emerald-100 text-emerald-700"
                  }`}
                >
                  {item.type === "BILLING" ? (
                    <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8c-1.657 0-3 .895-3 2s1.343 2 3 2 3 .895 3 2-1.343 2-3 2m0-8c1.11 0 2.08.402 2.599 1M12 8V7m0 1v8m0 0v1m0-1c-1.11 0-2.08-.402-2.599-1M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
                    </svg>
                  ) : item.type === "MAINTENANCE" ? (
                    <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z" />
                    </svg>
                  ) : (
                    <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9" />
                    </svg>
                  )}
                </div>

                <div>
                  <div className="flex items-center gap-2">
                    <h3 className="text-sm font-bold text-[#102A43]">{item.title}</h3>
                    {!item.isRead && (
                      <span className="h-2 w-2 rounded-full bg-[#18B878]"></span>
                    )}
                  </div>
                  <p className="mt-1 text-xs text-[#60758A] leading-relaxed">{item.content}</p>
                  <span className="mt-2 inline-block text-[11px] text-[#8C9BA8]">{item.createdAt}</span>
                </div>
              </div>

              {item.actionUrl && (
                <Link
                  to={item.actionUrl}
                  className="rounded-xl border border-[#D5E5DD] bg-white px-3 py-1.5 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6] shrink-0 ml-4"
                >
                  Xem chi tiết →
                </Link>
              )}
            </div>
          ))
        )}
      </div>
    </div>
  );
}
