// FE-02 Profile Management — HTTP data source for /api/v1/profile (through the API Gateway only).

import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import {
  collapseSpaces,
  normalizePhone,
  type IdentityDocType,
  type IdentityDocument,
  type IdentityReview,
  type UpdateProfileInput,
  type UserProfile,
} from "../../domain/entities/profile";
import { t } from "../../../../shared/i18n/language";

/** `useAuth().authFetch`: adds the bearer token and refreshes it once on 401. */
export type AuthFetch = (input: string, init?: RequestInit) => Promise<Response>;

/** Error returned by the Core API (`code` follows the Report 3 message list: MSG02, MSG03, MSG10 …). */
export class ProfileApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly code: string,
    message: string,
    public readonly field: string | null = null,
  ) {
    super(message);
    this.name = "ProfileApiError";
  }
}

const MSG15 = t("Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.");
const OFFLINE = t("Không kết nối được máy chủ SmartLiving. Vui lòng kiểm tra mạng và thử lại.");

async function send(authFetch: AuthFetch, path: string, init?: RequestInit): Promise<Response> {
  let response: Response;
  try {
    response = await authFetch(`${GATEWAY_API_URL}/${path}`, { ...init, headers: { Accept: "application/json", ...init?.headers } });
  } catch {
    throw new ProfileApiError(0, "NETWORK", OFFLINE);
  }
  if (!response.ok) {
    const payload = (await response.json().catch(() => null)) as ErrorPayload | null;
    if (response.status === 403) throw new ProfileApiError(403, payload?.code ?? "MSG10", t("Bạn không có quyền thực hiện thao tác này."));
    if (response.status === 413) throw new ProfileApiError(413, "PAYLOAD_TOO_LARGE", t("Tệp quá lớn."), "file");
    const invalid = fromModelState(payload);
    if (invalid) throw new ProfileApiError(response.status, "MSG03", invalid.message, invalid.field);
    throw new ProfileApiError(response.status, payload?.code ?? `HTTP_${response.status}`, payload?.message ?? MSG15, payload?.field ?? null);
  }
  return response;
}

type ErrorPayload = { code?: string; message?: string; field?: string | null; errors?: Record<string, string[]> };

/** ASP.NET rejects malformed JSON (e.g. a bad date) before the API code runs and answers with ProblemDetails. */
function fromModelState(payload: ErrorPayload | null): { message: string; field: string | null } | null {
  const key = payload?.errors ? Object.keys(payload.errors)[0] : undefined;
  if (key === undefined) return null;
  const field = key.replace(/^\$\.?/, "").split(".")[0] || null;
  return { message: t("Dữ liệu không hợp lệ. Vui lòng kiểm tra lại."), field: field ? field[0].toLowerCase() + field.slice(1) : null };
}

async function json<T>(authFetch: AuthFetch, path: string, init?: RequestInit): Promise<{ data: T; message: string | null }> {
  const payload = (await (await send(authFetch, path, init)).json()) as { data: T; message: string | null };
  return { data: payload.data, message: payload.message };
}

function upload(file: File, extra?: Record<string, string>): FormData {
  const form = new FormData();
  form.append("file", file);
  Object.entries(extra ?? {}).forEach(([key, value]) => form.append(key, value));
  return form;
}

export const profileApi = {
  /** UC-07 */
  get: (authFetch: AuthFetch) => json<UserProfile>(authFetch, "profile"),

  /** UC-08 */
  update: (authFetch: AuthFetch, input: UpdateProfileInput) =>
    json<UserProfile>(authFetch, "profile", {
      method: "PUT",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        displayName: collapseSpaces(input.displayName),
        phone: normalizePhone(input.phone) || null,
        dateOfBirth: input.dateOfBirth || null,
        gender: input.gender || null,
        address: collapseSpaces(input.address) || null,
        specialty: collapseSpaces(input.specialty) || null,
      }),
    }),

  /** UC-09 */
  updateAvatar: (authFetch: AuthFetch, file: File) =>
    json<UserProfile>(authFetch, "profile/avatar", { method: "PUT", body: upload(file) }),

  /** Object URL of a stored avatar (the caller revokes it); absolute URLs are returned unchanged. */
  async avatarObjectUrl(authFetch: AuthFetch, avatarUrl: string): Promise<string> {
    if (/^https?:\/\//i.test(avatarUrl)) return avatarUrl;
    return URL.createObjectURL(await (await send(authFetch, avatarUrl)).blob());
  },

  /** UC-10 (residents only) */
  listIdentityDocuments: (authFetch: AuthFetch) => json<IdentityDocument[]>(authFetch, "profile/identity-documents"),

  uploadIdentityDocument: (authFetch: AuthFetch, docType: IdentityDocType, file: File) =>
    json<IdentityDocument>(authFetch, "profile/identity-documents", { method: "POST", body: upload(file, { docType }) }),

  /** Owner: residents' replacement ID cards, pending ones first. */
  listIdentityReviews: (authFetch: AuthFetch) => json<IdentityReview[]>(authFetch, "identity-reviews"),

  verifyIdentityDocument: (authFetch: AuthFetch, id: string) =>
    json<IdentityDocument>(authFetch, `identity-reviews/${id}/verify`, { method: "POST" }),

  rejectIdentityDocument: (authFetch: AuthFetch, id: string, reason: string) =>
    json<IdentityDocument>(authFetch, `identity-reviews/${id}/reject`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ reason: reason.trim() }),
    }),

  /** Owner: opens one of a managed resident's identity files in a new tab. */
  async openReviewDocument(authFetch: AuthFetch, id: string): Promise<void> {
    const tab = window.open("", "_blank");
    try {
      const blob = await (await send(authFetch, `identity-reviews/documents/${id}/file`)).blob();
      const url = URL.createObjectURL(blob);
      if (tab) tab.location.href = url;
      else window.location.assign(url);
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (e) {
      tab?.close();
      throw e;
    }
  },

  /** Opens a private identity document in a new tab. */
  async openIdentityDocument(authFetch: AuthFetch, id: string): Promise<void> {
    const blob = await (await send(authFetch, `profile/identity-documents/${id}/file`)).blob();
    const url = URL.createObjectURL(blob);
    window.open(url, "_blank", "noopener");
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
  },
};
