import { useCallback, useEffect, useMemo, useState } from "react";
import { AlertCircle, CheckCircle2, Inbox as InboxIcon, Megaphone, Settings2, Trash2 } from "lucide-react";
import { Link, useSearchParams } from "react-router-dom";
import { useAuth } from "../../../auth";
import {
  actionUrl,
  ANNOUNCEMENT_RULES,
  CLEAN_UP_OPTIONS,
  cleanUpTargets,
  LOCKED_IN_APP_TYPE,
  NOTIFICATION_TYPES,
  TYPE_LABELS,
  validateAnnouncement,
  type AnnouncementErrors,
  type AnnouncementInput,
  type NotificationItem,
  type NotificationPreference,
  type NotificationType,
} from "../../domain/entities/notification";
import { notificationApi, NotificationApiError, type MiniHouseOption } from "../../data/datasources/notificationApi";
import { NOTIFICATIONS_CHANGED_EVENT, notifyNotificationsChanged } from "../useUnreadNotificationCount";
import { OPEN_NOTIFICATION_PARAM } from "../NewNotificationToaster";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { ConfirmDialog } from "../ConfirmDialog";
import { formatDateTime } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

type Tab = "inbox" | "preferences" | "announce";
type Toast = { kind: "success" | "error"; text: string };

const TYPE_STYLES: Record<NotificationType, string> = {
  Bill: "bg-blue-100 text-blue-700",
  Payment: "bg-sky-100 text-sky-700",
  Maintenance: "bg-amber-100 text-amber-700",
  Contract: "bg-purple-100 text-purple-700",
  Announcement: "bg-emerald-100 text-emerald-700",
  System: "bg-slate-100 text-slate-700",
};

function errorText(error: unknown): string {
  return error instanceof NotificationApiError ? error.message : t("Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.");
}

const formatTime = (value: string) => formatDateTime(value);

/** FE-19 Notification Management: UC-88 view, UC-89 mark read, UC-90 preferences, UC-91 building announcement (owner). */
export function NotificationCenterPage() {
  const { user } = useAuth();
  const [tab, setTab] = useState<Tab>("inbox");
  const [toast, setToast] = useState<Toast | null>(null);

  const showToast = useCallback((next: Toast) => {
    setToast(next);
    window.setTimeout(() => setToast(null), 3500);
  }, []);

  return (
    <div className="sl-account-page sl-notifications">
      {toast && (
        <div role="status" className="fixed bottom-6 right-6 z-[70] flex items-center gap-2.5 rounded-xl bg-slate-900 px-4 py-3 text-sm font-medium text-white shadow-xl">
          {toast.kind === "success"
            ? <CheckCircle2 className="h-4 w-4 text-emerald-400" aria-hidden="true" />
            : <AlertCircle className="h-4 w-4 text-rose-400" aria-hidden="true" />}
          {toast.text}
        </div>
      )}

      <header className="sl-account-heading">
        <h1 className="text-2xl font-bold text-slate-900 sm:text-3xl">{t("Thông báo")}</h1>
        <p className="mt-1 text-sm text-slate-500">{t("Theo dõi các thay đổi gần đây liên quan đến tài khoản của bạn.")}</p>
      </header>

      <div role="tablist" aria-label={t("Thông báo")} className="sl-account-tabs">
        <button type="button" role="tab" aria-selected={tab === "inbox"}  onClick={() => setTab("inbox")}>
          <InboxIcon className="h-4 w-4" aria-hidden="true" /> {t("Hộp thư")}
        </button>
        <button type="button" role="tab" aria-selected={tab === "preferences"}  onClick={() => setTab("preferences")}>
          <Settings2 className="h-4 w-4" aria-hidden="true" /> {t("Cài đặt nhận thông báo")}
        </button>
        {user?.role === "OWNER" && (
          <button type="button" role="tab" aria-selected={tab === "announce"}  onClick={() => setTab("announce")}>
            <Megaphone className="h-4 w-4" aria-hidden="true" /> {t("Đăng thông báo tòa nhà")}
          </button>
        )}
      </div>

      {tab === "inbox" && <Inbox showToast={showToast} />}
      {tab === "preferences" && <Preferences showToast={showToast} />}
      {tab === "announce" && user?.role === "OWNER" && <Announcement showToast={showToast} />}
    </div>
  );
}

// ------------------------------------------------------------------ UC-88 / UC-89

function Inbox({ showToast }: { showToast: (toast: Toast) => void }) {
  const { authFetch } = useAuth();
  const [items, setItems] = useState<NotificationItem[] | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [typeFilter, setTypeFilter] = useState<"ALL" | NotificationType>("ALL");
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [selectedId, setSelectedId] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoadError(null);
    try {
      setItems((await notificationApi.list(authFetch)).data);
    } catch (error) {
      setLoadError(errorText(error));
    }
  }, [authFetch]);

  useEffect(() => {
    void load();
  }, [load]);

  // A new notification popped up (or one was read elsewhere): show the current inbox.
  useEffect(() => {
    const onChanged = () => void load();
    window.addEventListener(NOTIFICATIONS_CHANGED_EVENT, onChanged);
    return () => window.removeEventListener(NOTIFICATIONS_CHANGED_EVENT, onChanged);
  }, [load]);

  // `?open=<id>` (from a pop-up) opens that notification's detail once the inbox is loaded.
  const [searchParams, setSearchParams] = useSearchParams();
  const openId = searchParams.get(OPEN_NOTIFICATION_PARAM);
  useEffect(() => {
    if (!openId || !items) return;
    const item = items.find((n) => n.id === openId);
    setSearchParams({}, { replace: true });
    if (item) openDetail(item);
    // openDetail is recreated each render; the effect only reacts to a new link or a loaded inbox.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [openId, items]);

  const replace = (updated: NotificationItem) =>
    setItems((current) => current?.map((n) => (n.id === updated.id ? updated : n)) ?? null);

  const markRead = async (item: NotificationItem) => {
    if (item.isRead) return;
    try {
      replace((await notificationApi.markRead(authFetch, item.id)).data);
      notifyNotificationsChanged();
    } catch (error) {
      // AC-03: the notification no longer exists, so the list is reloaded.
      if (error instanceof NotificationApiError && error.status === 404) void load();
      showToast({ kind: "error", text: errorText(error) });
    }
  };

  const markAllRead = async () => {
    try {
      const { data } = await notificationApi.markAllRead(authFetch);
      const now = new Date().toISOString();
      setItems((current) => current?.map((n) => (n.isRead ? n : { ...n, isRead: true, readAt: now })) ?? null);
      notifyNotificationsChanged();
      showToast({ kind: "success", text: t("Đã đánh dấu {0} thông báo là đã đọc.", data.markedCount) });
    } catch (error) {
      showToast({ kind: "error", text: errorText(error) });
    }
  };

  const [asking, setAsking] = useState<NotificationItem | null>(null);
  const [removing, setRemoving] = useState(false);

  const remove = async (item: NotificationItem) => {
    setRemoving(true);
    try {
      await notificationApi.remove(authFetch, item.id);
      setItems((current) => current?.filter((n) => n.id !== item.id) ?? null);
      if (selectedId === item.id) setSelectedId(null);
      setAsking(null);
      notifyNotificationsChanged();
      showToast({ kind: "success", text: t("Đã xóa thông báo.") });
    } catch (error) {
      setAsking(null);
      if (error instanceof NotificationApiError && error.status === 404) void load();
      showToast({ kind: "error", text: errorText(error) });
    } finally {
      setRemoving(false);
    }
  };

  const [cleaning, setCleaning] = useState(false);
  const [cleanDays, setCleanDays] = useState(CLEAN_UP_OPTIONS[3].days);
  const cleanCount = cleanUpTargets(items ?? [], cleanDays).length;

  const cleanUp = async () => {
    try {
      const { data } = await notificationApi.clearRead(authFetch, cleanDays);
      setCleaning(false);
      await load();
      notifyNotificationsChanged();
      showToast({ kind: "success", text: data.deletedCount ? t("Đã xóa {0} thông báo cũ.", data.deletedCount) : t("Không có thông báo nào cần xóa.") });
    } catch (error) {
      showToast({ kind: "error", text: errorText(error) });
    }
  };

  /** UC-89 AC-01: opening a notification marks it read. */
  const openDetail = (item: NotificationItem) => {
    setSelectedId(item.id);
    void markRead(item);
  };

  const unreadCount = items?.filter((n) => !n.isRead).length ?? 0;
  // Read from the list so the dialog reflects "mark as read" immediately.
  const selected = items?.find((n) => n.id === selectedId) ?? null;
  const filtered = useMemo(
    () => (items ?? []).filter((n) => (typeFilter === "ALL" || n.type === typeFilter) && (!unreadOnly || !n.isRead)),
    [items, typeFilter, unreadOnly],
  );
  const notificationPage = usePagination(filtered, 10);

  if (loadError) {
    return (
      <div className="rounded-2xl border border-slate-200 bg-white p-8 text-center">
        <p className="text-sm text-slate-500">{loadError}</p>
        <button type="button" onClick={() => void load()} className="mt-4 rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white">
          {t("Thử lại")}
        </button>
      </div>
    );
  }

  return (
    <div className="sl-account-card sl-inbox">
      <h2>{t("Hộp thông báo")}</h2>
      <div className="sl-inbox-toolbar">
        <div className="sl-inbox-filters" aria-label={t("Trạng thái thông báo")}>
          <button type="button" aria-pressed={!unreadOnly} onClick={() => setUnreadOnly(false)}>{t("Tất cả")}</button>
          <button type="button" aria-pressed={unreadOnly} onClick={() => setUnreadOnly(true)}>{t("Chưa đọc (")}{unreadCount})</button>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <select aria-label={t("Loại thông báo")}
            value={typeFilter}
            onChange={(e) => setTypeFilter(e.target.value as "ALL" | NotificationType)}
            className="rounded-lg border border-slate-300 bg-white px-3 py-2 text-xs font-bold text-slate-900"
          >
            <option value="ALL">{t("Tất cả loại (")}{items?.length ?? 0})</option>
            {NOTIFICATION_TYPES.map((row2) => (
              <option key={row2} value={row2}>
                {TYPE_LABELS[row2]}
              </option>
            ))}
          </select>

        </div>
        <div className="flex flex-wrap items-center gap-2">
          {unreadCount > 0 && (
            <button
              type="button"
              onClick={markAllRead}
              className="rounded-lg border border-slate-300 bg-white px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50"
            >
              {t("Đánh dấu tất cả đã đọc")}
            </button>
          )}
          {(items?.some((n) => n.isRead) ?? false) && (
            <button
              type="button"
              onClick={() => setCleaning((v) => !v)}
              className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 bg-white px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50"
            >
              <Trash2 className="h-3.5 w-3.5" aria-hidden="true" /> {t("Dọn thông báo cũ")}
            </button>
          )}
        </div>
      </div>

      {cleaning && (
        <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 text-xs sm:flex-row sm:items-center sm:justify-between">
          <div className="space-y-1">
            <label className="flex flex-wrap items-center gap-2 font-semibold text-slate-700">
              {t("Xóa")}
              <select value={cleanDays} onChange={(e) => setCleanDays(Number(e.target.value))}
                className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-xs font-bold text-slate-900">
                {CLEAN_UP_OPTIONS.map((o) => <option key={o.days} value={o.days}>{o.label}</option>)}
              </select>
              <span className="text-slate-500">({cleanCount} {t("thông báo)")}</span>
            </label>
            <p className="text-slate-500">{t("Thông báo chưa đọc không bị xóa. Chỉ xóa thông báo, không ảnh hưởng hóa đơn, khoản thu hay yêu cầu liên quan.")}</p>
          </div>
          <div className="flex shrink-0 gap-2">
            <button type="button" onClick={() => setCleaning(false)} className="rounded-lg border border-slate-300 px-3 py-1.5 font-bold text-slate-700 hover:bg-slate-50">{t("Hủy")}</button>
            <button type="button" disabled={cleanCount === 0} onClick={() => void cleanUp()}
              className="rounded-lg bg-red-600 px-3 py-1.5 font-semibold text-white hover:bg-red-700 disabled:opacity-50">
              {t("Xóa")} {cleanCount} {t("thông báo")}
            </button>
          </div>
        </div>
      )}

      {items === null ? (
        <div className="p-8 text-center text-sm text-slate-500">{t("Đang tải thông báo...")}</div>
      ) : filtered.length === 0 ? (
        // AC-02 (MSG01): no matching records
        <div className="rounded-2xl border border-slate-200 bg-white p-12 text-center">
          <p className="text-sm font-semibold text-slate-900">{t("Không có thông báo nào.")}</p>
        </div>
      ) : (
        <>
        <ul className="sl-notification-list">
          {notificationPage.items.map((item) => (
            <li
              key={item.id}
              role="button"
              tabIndex={0}
              onClick={() => openDetail(item)}
              onKeyDown={(e) => e.target === e.currentTarget && (e.key === "Enter" || e.key === " ") && (e.preventDefault(), openDetail(item))}
              className={`flex cursor-pointer items-start justify-between rounded-2xl border p-4 transition-all hover:border-blue-600/50 ${
                item.isRead ? "border-slate-200 bg-white" : "border-blue-200 bg-blue-50/60 shadow-sm"
              }`}
            >
              <div className="flex min-w-0 items-start gap-3">
                <span className={`mt-0.5 shrink-0 rounded-lg px-2 py-1 text-[10px] font-bold ${TYPE_STYLES[item.type] ?? TYPE_STYLES.System}`}>
                  {TYPE_LABELS[item.type] ?? item.type}
                </span>
                <div className="min-w-0">
                  <div className="flex items-center gap-2">
                    <h3 className="text-sm font-bold text-slate-900">{item.title}</h3>
                    {!item.isRead && <span className="h-2 w-2 shrink-0 rounded-full bg-blue-600" aria-label={t("Chưa đọc")} />}
                  </div>
                  <p className="mt-1 line-clamp-2 text-xs leading-relaxed text-slate-500">{item.content}</p>
                  <span className="mt-2 inline-block text-[11px] text-slate-400">{formatTime(item.createdAt)}</span>
                </div>
              </div>
              <div className="ml-4 flex shrink-0 items-center gap-3">
                {!item.isRead && (
                  <button
                    type="button"
                    onClick={(e) => {
                      e.stopPropagation();
                      void markRead(item);
                    }}
                    className="text-[11px] font-bold text-blue-700 hover:underline"
                  >
                    {t("Đánh dấu đã đọc")}
                  </button>
                )}
                <button
                  type="button"
                  aria-label={t("Xóa thông báo")}
                  title={t("Xóa thông báo")}
                  onClick={(e) => {
                    e.stopPropagation();
                    setAsking(item);
                  }}
                  className="rounded-lg p-1.5 text-slate-400 hover:bg-red-50 hover:text-red-600"
                >
                  <Trash2 className="h-4 w-4" aria-hidden="true" />
                </button>
              </div>
            </li>
          ))}
        </ul>
        <Pagination state={notificationPage} unit={t("thông báo")} />
        </>
      )}

      {selected && <NotificationDetail item={selected} onClose={() => setSelectedId(null)} onDelete={() => setAsking(selected)} />}

      {asking && (
        <ConfirmDialog
          title={t("Xóa thông báo này?")}
          confirmLabel={t("Xóa")}
          tone="danger"
          busy={removing}
          onClose={() => setAsking(null)}
          onConfirm={() => void remove(asking)}
        >
          <p className="font-semibold text-slate-900">{asking.title}</p>
          <p>{t("Thông báo đã xóa không khôi phục được. Hóa đơn, khoản thu hay yêu cầu liên quan không bị ảnh hưởng.")}</p>
        </ConfirmDialog>
      )}
    </div>
  );
}

/** Full content of one notification (the caller marks it read when it is opened). */
function NotificationDetail({ item, onClose, onDelete }: { item: NotificationItem; onClose: () => void; onDelete: () => void }) {
  const { user } = useAuth();
  const link = actionUrl(item, user?.role);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-sm"
      onClick={onClose}
      role="dialog"
      aria-modal="true"
      aria-labelledby="notification-detail-title"
    >
      <div className="w-full max-w-lg rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl" onClick={(e) => e.stopPropagation()}>
        <div className="flex items-start justify-between gap-4">
          <span className={`rounded-lg px-2 py-1 text-[10px] font-bold ${TYPE_STYLES[item.type] ?? TYPE_STYLES.System}`}>
            {TYPE_LABELS[item.type] ?? item.type}
          </span>
          <button type="button" onClick={onClose} aria-label={t("Đóng")} className="text-lg leading-none text-slate-400 hover:text-slate-900">
            ×
          </button>
        </div>

        <h3 id="notification-detail-title" className="mt-3 text-lg font-bold text-slate-900">
          {item.title}
        </h3>
        <p className="mt-1 text-[11px] text-slate-400">
          {formatTime(item.createdAt)} ·{" "}
          {item.isRead ? t("Đã đọc{0}", item.readAt ? t(" lúc {0}", formatTime(item.readAt)) : "") : <span className="font-bold text-blue-700">{t("Chưa đọc")}</span>}
        </p>

        <p className="mt-4 max-h-[50vh] overflow-y-auto whitespace-pre-line rounded-2xl bg-slate-50 p-4 text-sm leading-relaxed text-slate-900">
          {item.content}
        </p>

        <div className="mt-5 flex flex-wrap justify-end gap-3 border-t border-slate-200 pt-4">
          <button type="button" onClick={onDelete}
            className="mr-auto inline-flex items-center gap-1.5 rounded-lg border border-red-200 px-4 py-2 text-xs font-bold text-red-700 hover:bg-red-50">
            <Trash2 className="h-3.5 w-3.5" aria-hidden="true" /> {t("Xóa")}
          </button>
          {link && (
            <Link to={link} className="rounded-lg border border-slate-300 px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50">
              {t("Mở trang liên quan →")}
            </Link>
          )}
          <button type="button" onClick={onClose} className="rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white hover:bg-blue-700">
            {t("Đóng")}
          </button>
        </div>
      </div>
    </div>
  );
}

// ------------------------------------------------------------------ UC-90

function Preferences({ showToast }: { showToast: (toast: Toast) => void }) {
  const { authFetch } = useAuth();
  const [saved, setSaved] = useState<NotificationPreference[] | null>(null);
  const [draft, setDraft] = useState<NotificationPreference[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    notificationApi
      .getPreferences(authFetch)
      .then(({ data }) => {
        setSaved(data);
        setDraft(data);
      })
      .catch((e) => setError(errorText(e)));
  }, [authFetch]);

  const dirty = JSON.stringify(saved) !== JSON.stringify(draft);

  const toggle = (type: NotificationType, channel: "inApp" | "push" | "email") =>
    setDraft((current) => current.map((p) => (p.type === type ? { ...p, [channel]: !p[channel] } : p)));

  const save = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload = draft.map((p) => (p.type === LOCKED_IN_APP_TYPE ? { ...p, inApp: true } : p));
      const { data, message } = await notificationApi.savePreferences(authFetch, payload);
      setSaved(data);
      setDraft(data);
      showToast({ kind: "success", text: message ?? t("Đã lưu cài đặt.") });
    } catch (e) {
      setError(errorText(e));
    } finally {
      setSaving(false);
    }
  };

  if (!saved) {
    return <div className="p-8 text-center text-sm text-slate-500">{error ?? t("Đang tải cài đặt...")}</div>;
  }

  return (
    <div className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
      <p className="text-xs text-slate-500">
        {t("Chọn kênh nhận cho từng loại thông báo. Thông báo đẩy chưa gửi tới trình duyệt. Thông báo hệ thống (tài khoản, bảo mật) luôn hiển thị trong ứng dụng.")}
      </p>
      <table className="w-full text-left text-sm">
        <thead>
          <tr className="border-b border-slate-200 text-[11px] uppercase text-slate-500">
            <th className="py-2">{t("Loại thông báo")}</th>
            <th className="py-2 text-center">{t("Trong ứng dụng")}</th>
            <th className="py-2 text-center">{t("Đẩy (push)")}</th>
            <th className="py-2 text-center">Email</th>
          </tr>
        </thead>
        <tbody>
          {draft.map((p) => (
            <tr key={p.type} className="border-b border-slate-100">
              <td className="py-3 font-semibold text-slate-900">{TYPE_LABELS[p.type] ?? p.type}</td>
              {(["inApp", "push", "email"] as const).map((channel) => {
                const locked = channel === "inApp" && p.type === LOCKED_IN_APP_TYPE;
                return (
                  <td key={channel} className="py-3 text-center">
                    <input
                      type="checkbox"
                      checked={locked || p[channel]}
                      disabled={locked}
                      onChange={() => toggle(p.type, channel)}
                      aria-label={`${TYPE_LABELS[p.type]} - ${channel}`}
                      title={locked ? t("Thông báo hệ thống luôn hiển thị trong ứng dụng") : undefined}
                    />
                  </td>
                );
              })}
            </tr>
          ))}
        </tbody>
      </table>
      {error && <p className="text-xs font-semibold text-red-600">{error}</p>}
      <div className="flex justify-end gap-3">
        <button
          type="button"
          disabled={!dirty || saving}
          onClick={() => setDraft(saved)}
          className="rounded-lg border border-slate-300 px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50 disabled:opacity-50"
        >
          {t("Hủy thay đổi")}
        </button>
        <button
          type="button"
          disabled={!dirty || saving}
          onClick={save}
          className="rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-50"
        >
          {saving ? t("Đang lưu...") : t("Lưu cài đặt")}
        </button>
      </div>
    </div>
  );
}

// ------------------------------------------------------------------ UC-91

const EMPTY_ANNOUNCEMENT: AnnouncementInput = { miniHouseId: "", title: "", content: "" };

function Announcement({ showToast }: { showToast: (toast: Toast) => void }) {
  const { authFetch } = useAuth();
  const [houses, setHouses] = useState<MiniHouseOption[] | null>(null);
  const [form, setForm] = useState<AnnouncementInput>(EMPTY_ANNOUNCEMENT);
  const [errors, setErrors] = useState<AnnouncementErrors>({});
  const [error, setError] = useState<string | null>(null);
  const [sending, setSending] = useState(false);
  const [confirming, setConfirming] = useState(false);

  useEffect(() => {
    notificationApi
      .listMiniHouses(authFetch)
      .then(setHouses)
      .catch((e) => {
        setHouses([]);
        setError(errorText(e));
      });
  }, [authFetch]);

  /** Updates one field and clears its error. */
  const edit = (key: keyof AnnouncementInput, value: string) => {
    setForm((current) => ({ ...current, [key]: value }));
    setErrors((current) => ({ ...current, [key]: undefined }));
    setError(null);
  };

  /** Step 1: validate, then ask for confirmation (MSG06) because an announcement cannot be recalled. */
  const submit = (event: React.FormEvent) => {
    event.preventDefault();
    const found = validateAnnouncement(form);
    setErrors(found);
    setError(null);
    if (Object.keys(found).length === 0) setConfirming(true);
  };

  /** Step 2: send. */
  const publish = async () => {
    setSending(true);
    try {
      const { message } = await notificationApi.publishAnnouncement(authFetch, form);
      setForm(EMPTY_ANNOUNCEMENT);
      setConfirming(false);
      showToast({ kind: "success", text: message ?? t("Đã đăng thông báo.") });
    } catch (e) {
      setConfirming(false);
      if (e instanceof NotificationApiError && e.field && e.field in form) setErrors({ [e.field]: e.message });
      else setError(errorText(e));
    } finally {
      setSending(false);
    }
  };

  const houseName = houses?.find((h) => h.id === form.miniHouseId)?.name ?? "";
  const { title: titleRule, content: contentRule } = ANNOUNCEMENT_RULES;
  const border = (field: keyof AnnouncementInput) => (errors[field] ? "border-red-400" : "border-slate-300 focus:border-blue-500 focus:ring-2 focus:ring-blue-100");

  return (
    <form onSubmit={submit} noValidate className="max-w-2xl space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
      <p className="text-xs text-slate-500">
        {t("Thông báo được gửi tới tất cả cư dân đang ở trong nhà trọ (ví dụ: cúp điện, lịch vệ sinh).")}
      </p>
      <label className="block">
        <span className="text-xs font-bold text-slate-900">{t("Nhà trọ *")}</span>
        <select
          value={form.miniHouseId}
          onChange={(e) => edit("miniHouseId", e.target.value)}
          className={`mt-1 w-full rounded-lg border p-2.5 text-xs text-slate-900 focus:outline-none ${border("miniHouseId")}`}
        >
          <option value="">{houses === null ? t("Đang tải...") : t("— Chọn nhà trọ —")}</option>
          {houses?.map((h) => (
            <option key={h.id} value={h.id}>
              {h.name}
            </option>
          ))}
        </select>
        {errors.miniHouseId && <span className="mt-1 block text-[11px] font-semibold text-red-600">{errors.miniHouseId}</span>}
      </label>
      <label className="block">
        <span className="text-xs font-bold text-slate-900">
          {t("Tiêu đề * (")}{form.title.trim().length}/{titleRule.max}{t(", tối thiểu")} {titleRule.min})
        </span>
        <input
          type="text"
          maxLength={titleRule.max}
          value={form.title}
          onChange={(e) => edit("title", e.target.value)}
          className={`mt-1 w-full rounded-lg border p-2.5 text-xs text-slate-900 focus:outline-none ${border("title")}`}
        />
        {errors.title && <span className="mt-1 block text-[11px] font-semibold text-red-600">{errors.title}</span>}
      </label>
      <label className="block">
        <span className="text-xs font-bold text-slate-900">
          {t("Nội dung * (")}{form.content.trim().length}/{contentRule.max}{t(", tối thiểu")} {contentRule.min})
        </span>
        <textarea
          rows={5}
          maxLength={contentRule.max}
          value={form.content}
          onChange={(e) => edit("content", e.target.value)}
          className={`mt-1 w-full rounded-lg border p-2.5 text-xs text-slate-900 focus:outline-none ${border("content")}`}
        />
        {errors.content && <span className="mt-1 block text-[11px] font-semibold text-red-600">{errors.content}</span>}
      </label>
      {error && <p className="text-xs font-semibold text-red-600">{error}</p>}
      <div className="flex justify-end gap-3 border-t border-slate-200 pt-3">
        <button
          type="button"
          onClick={() => {
            setForm(EMPTY_ANNOUNCEMENT); // AC-03: cancelling sends nothing
            setErrors({});
            setError(null);
          }}
          className="rounded-lg border border-slate-300 px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50"
        >
          {t("Hủy")}
        </button>
        <button
          type="submit"
          disabled={sending || houses === null}
          className="rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-60"
        >
          {t("Đăng thông báo")}
        </button>
      </div>

      {confirming && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-sm" role="dialog" aria-modal="true">
          <div className="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
            <h3 className="text-lg font-bold text-slate-900">{t("Xác nhận đăng thông báo")}</h3>
            <p className="mt-2 text-sm text-slate-500">
              {t("Thông báo")} <b className="text-slate-900">“{form.title.trim()}”</b> {t("sẽ được gửi tới tất cả cư dân đang ở tại")}{" "}
              <b className="text-slate-900">{houseName}</b>{t(". Thông báo đã gửi không thể thu hồi. Bạn có chắc muốn tiếp tục?")}
            </p>
            <div className="mt-5 flex justify-end gap-3">
              <button
                type="button"
                disabled={sending}
                onClick={() => setConfirming(false)}
                className="rounded-lg border border-slate-300 px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50 disabled:opacity-60"
              >
                {t("Quay lại")}
              </button>
              <button
                type="button"
                disabled={sending}
                onClick={() => void publish()}
                className="rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-60"
              >
                {sending ? t("Đang gửi...") : t("Xác nhận gửi")}
              </button>
            </div>
          </div>
        </div>
      )}
    </form>
  );
}
