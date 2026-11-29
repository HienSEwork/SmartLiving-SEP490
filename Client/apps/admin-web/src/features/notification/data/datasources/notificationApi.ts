// FE-19 Notification Management — HTTP data source for /api/v1/notifications (through the API Gateway only).

import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type {
  AnnouncementInput,
  AnnouncementResult,
  NotificationItem,
  NotificationPreference,
} from "../../domain/entities/notification";
import { t } from "../../../../shared/i18n/language";

/** `useAuth().authFetch`: adds the bearer token and refreshes it once on 401. */
export type AuthFetch = (input: string, init?: RequestInit) => Promise<Response>;

/** Error returned by the Core API (`code` follows the Report 3 message list: MSG02, MSG03, MSG10 …). */
export class NotificationApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly code: string,
    message: string,
    public readonly field: string | null = null,
  ) {
    super(message);
    this.name = "NotificationApiError";
  }
}

/** Mini-House the owner can announce to (from GET /minihouses). */
export interface MiniHouseOption {
  id: string;
  name: string;
}

const MSG15 = t("Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.");
const OFFLINE = t("Không kết nối được máy chủ SmartLiving. Vui lòng kiểm tra mạng và thử lại.");

async function call<T>(authFetch: AuthFetch, path: string, method = "GET", body?: unknown): Promise<{ data: T; message: string | null }> {
  const headers: Record<string, string> = { Accept: "application/json" };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  let response: Response;
  try {
    response = await authFetch(`${GATEWAY_API_URL}/${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new NotificationApiError(0, "NETWORK", OFFLINE);
  }
  const payload = (await response.json().catch(() => null)) as
    | { data: T; message: string | null; code?: string; field?: string | null; errors?: Record<string, string[]> }
    | null;
  if (!response.ok) {
    // ASP.NET rejects malformed JSON before the API code runs and answers with ProblemDetails ({ errors }).
    if (payload?.errors) throw new NotificationApiError(response.status, "MSG03", t("Dữ liệu không hợp lệ. Vui lòng kiểm tra lại."));
    const message = response.status === 403 && !payload?.message ? t("Bạn không có quyền thực hiện thao tác này.") : payload?.message ?? MSG15;
    throw new NotificationApiError(response.status, payload?.code ?? `HTTP_${response.status}`, message, payload?.field ?? null);
  }
  return { data: payload?.data as T, message: payload?.message ?? null };
}

export const notificationApi = {
  /** UC-88 */
  list: (authFetch: AuthFetch, unreadOnly = false) =>
    call<NotificationItem[]>(authFetch, `notifications${unreadOnly ? "?unreadOnly=true" : ""}`),

  unreadCount: (authFetch: AuthFetch) => call<{ unreadCount: number }>(authFetch, "notifications/unread-count"),

  /** UC-89 */
  markRead: (authFetch: AuthFetch, id: string) => call<NotificationItem>(authFetch, `notifications/${id}/read`, "PUT"),
  markAllRead: (authFetch: AuthFetch) => call<{ markedCount: number }>(authFetch, "notifications/read-all", "PUT"),

  /** Deletes one of the user's notifications (the record it points to is not touched). */
  remove: (authFetch: AuthFetch, id: string) => call<null>(authFetch, `notifications/${id}`, "DELETE"),

  /** Deletes read notifications older than `olderThanDays` days (0 = every read one); unread ones are kept. */
  clearRead: (authFetch: AuthFetch, olderThanDays: number) =>
    call<{ deletedCount: number }>(authFetch, `notifications/read?olderThanDays=${olderThanDays}`, "DELETE"),

  /** UC-90 */
  getPreferences: (authFetch: AuthFetch) => call<NotificationPreference[]>(authFetch, "notifications/preferences"),
  savePreferences: (authFetch: AuthFetch, preferences: NotificationPreference[]) =>
    call<NotificationPreference[]>(authFetch, "notifications/preferences", "PUT", { preferences }),

  /** UC-91 (Property Owner) */
  publishAnnouncement: (authFetch: AuthFetch, input: AnnouncementInput) =>
    call<AnnouncementResult>(authFetch, "notifications/announcements", "POST", {
      miniHouseId: input.miniHouseId,
      title: input.title.trim(),
      content: input.content.trim(),
    }),

  /** Target list of the announcement form. The Core API still checks that the owner owns the Mini-House (BR-10). */
  listMiniHouses: async (authFetch: AuthFetch): Promise<MiniHouseOption[]> =>
    (await call<MiniHouseOption[]>(authFetch, "minihouses")).data.map((m) => ({ id: m.id, name: m.name })),
};
