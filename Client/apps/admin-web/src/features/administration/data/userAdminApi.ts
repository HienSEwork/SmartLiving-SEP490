import { GATEWAY_API_URL } from "../../../shared/api/gateway";
import type {
  AuditActionOption,
  AuditLogDetail,
  AuditLogFilters,
  AuditLogItem,
  AuditLogPage,
  PendingReview,
  ReviewDocument,
  ReviewKind,
  ProviderReviewDetail,
  UserAdminItem,
  UserFilters,
  UserRole,
} from "../domain/user-admin";
import { REVIEW_ENTITY } from "../domain/user-admin";
import { profileWarnings, type BusinessProfile } from "../../serviceprovider";
import { t } from "../../../shared/i18n/language";

// FE-20 calls through the API Gateway. Errors carry the Core API message so the page can show it as is.

const OFFLINE = t("Không thể kết nối máy chủ SmartLiving. Vui lòng thử lại sau."); // MSG15

async function request<T>(path: string, token: string, init?: RequestInit): Promise<T> {
  let res: Response;
  try {
    res = await fetch(`${GATEWAY_API_URL}${path}`, {
      ...init,
      headers: { Accept: "application/json", Authorization: `Bearer ${token}`, ...(init?.body ? { "Content-Type": "application/json" } : {}) },
    });
  } catch {
    throw new Error(OFFLINE);
  }
  const envelope = await res.json().catch(() => null);
  if (!res.ok || !envelope?.success) {
    throw new Error(envelope?.message ?? OFFLINE);
  }
  return envelope.data as T;
}

const query = (params: Record<string, string | number | boolean | undefined>) => {
  const qs = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== "") qs.set(key, String(value));
  });
  const text = qs.toString();
  return text ? `?${text}` : "";
};

interface PendingVerificationDto {
  type: "MiniHouse" | "ServiceProvider";
  id: string;
  name: string;
  address: string;
  ownerName: string | null;
  ownerEmail: string | null;
  submittedAt: string;
  waitingDays: number;
  documentCount: number;
}

/** A document given as a link is opened as is; an uploaded one is a private file read with the access token. */
export const isExternalLink = (fileUrl: string) => /^https?:\/\//i.test(fileUrl);

export const userAdminApi = {
  listUsers: (token: string, filters: UserFilters) =>
    request<UserAdminItem[]>(`/admin/users${query({ search: filters.search?.trim(), role: filters.role, status: filters.status })}`, token),

  lockUser: (token: string, id: string, reason: string) =>
    request<UserAdminItem>(`/admin/users/${id}/lock`, token, { method: "POST", body: JSON.stringify({ reason }) }),

  unlockUser: (token: string, id: string) => request<UserAdminItem>(`/admin/users/${id}/unlock`, token, { method: "POST" }),

  changeRole: (token: string, id: string, role: UserRole) =>
    request<UserAdminItem>(`/admin/users/${id}/role`, token, { method: "PUT", body: JSON.stringify({ role }) }),

  listAuditLogs: (token: string, filters: AuditLogFilters) =>
    request<AuditLogPage>(`/admin/audit-logs${query({ ...filters, search: filters.search?.trim() })}`, token),

  /** UC-96 one entry with the actor's role and the correlation id. */
  getAuditLog: (token: string, id: string) => request<AuditLogDetail>(`/admin/audit-logs/${id}`, token),

  /** UC-96 action codes present in the log (codes of every feature, whatever their spelling). */
  listAuditActions: (token: string) => request<AuditActionOption[]>("/admin/audit-logs/actions", token),

  /** UC-95 review history of one file: the decisions recorded in the audit log, newest first. */
  async listReviewHistory(token: string, kind: ReviewKind, id: string): Promise<AuditLogItem[]> {
    const page = await request<AuditLogPage>(`/admin/audit-logs${query({ entityName: REVIEW_ENTITY[kind], search: id, pageSize: 20 })}`, token);
    return page.items;
  },

  /** UC-95 queue: Mini-Houses submitted for verification and providers waiting for approval, oldest first. */
  async listPendingReviews(token: string): Promise<PendingReview[]> {
    const page = await request<{ items: PendingVerificationDto[] }>("/admin/verifications?pageSize=100", token);
    return page.items.map((v) => ({
      kind: v.type === "MiniHouse" ? "minihouse" : "provider",
      id: v.id,
      name: v.name,
      address: v.address,
      ownerName: v.ownerName,
      ownerEmail: v.ownerEmail,
      submittedAt: v.submittedAt,
      waitingDays: v.waitingDays,
      documentCount: v.documentCount,
    }));
  },

  /** UC-95 number of files waiting for a decision, for the tab badge (reads only the total, not the items). */
  async countPendingReviews(token: string): Promise<number> {
    const page = await request<{ total: number }>("/admin/verifications?pageSize=1", token);
    return page.total;
  },

  /** UC-95 the full profile of a provider waiting for review, with the signs of a copied registration. */
  async getProviderReview(token: string, id: string): Promise<ProviderReviewDetail> {
    const all = await request<BusinessProfile[]>("/providers/management", token);
    const profile = all.find((p) => p.id === id);
    if (!profile) throw new Error(t("Không tìm thấy hồ sơ nhà cung cấp. Vui lòng tải lại trang."));
    return { profile, warnings: profileWarnings(profile, all) };
  },

  listMiniHouseDocuments: (token: string, id: string) => request<ReviewDocument[]>(`/minihouses/${id}/documents`, token),

  /** Downloads an uploaded verification file with the access token and returns a temporary object URL to open it. */
  async openMiniHouseDocument(token: string, houseId: string, documentId: string): Promise<string> {
    let res: Response;
    try {
      res = await fetch(`${GATEWAY_API_URL}/minihouses/${houseId}/documents/${documentId}/file`, {
        headers: { Authorization: `Bearer ${token}` },
      });
    } catch {
      throw new Error(OFFLINE);
    }
    if (!res.ok) {
      const envelope = await res.json().catch(() => null);
      throw new Error(envelope?.message ?? t("Không mở được tài liệu."));
    }
    return URL.createObjectURL(await res.blob());
  },

  review: (token: string, kind: ReviewKind, id: string, approved: boolean, reason?: string) =>
    request<unknown>(`/${kind === "minihouse" ? "minihouses" : "providers"}/${id}/review`, token, {
      method: "POST",
      body: JSON.stringify({ approved, reason: reason?.trim() || null }),
    }),
};
