import { GATEWAY_API_URL } from "../../../shared/api/gateway";
import type {
  AuditLogFilters,
  AuditLogPage,
  PendingReview,
  ReviewDocument,
  ReviewKind,
  UserAdminItem,
  UserFilters,
  UserRole,
} from "../domain/user-admin";

// FE-20 calls through the API Gateway. Errors carry the Core API message so the page can show it as is.

const OFFLINE = "Không thể kết nối máy chủ SmartLiving. Vui lòng thử lại sau."; // MSG15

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

const query = (params: Record<string, string | number | undefined>) => {
  const qs = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== "") qs.set(key, String(value));
  });
  const text = qs.toString();
  return text ? `?${text}` : "";
};

interface MiniHouseDto {
  id: string;
  name: string;
  address: string;
  district: string | null;
  city: string | null;
  verificationStatus: string;
  updatedAt: string;
}

interface ProviderDto {
  id: string;
  businessName: string;
  address: string;
  status: string;
  updatedAt: string;
}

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

  /** UC-95 queue: Mini-Houses submitted for verification and providers waiting for approval, oldest first. */
  async listPendingReviews(token: string): Promise<PendingReview[]> {
    const [houses, providers] = await Promise.all([
      request<MiniHouseDto[]>("/minihouses?status=Pending", token),
      request<ProviderDto[]>("/providers/management", token),
    ]);
    return [
      ...houses
        .filter((h) => h.verificationStatus === "Pending")
        .map((h): PendingReview => ({
          kind: "minihouse",
          id: h.id,
          name: h.name,
          address: [h.address, h.district, h.city].filter(Boolean).join(", "),
          submittedAt: h.updatedAt,
        })),
      ...providers
        .filter((p) => p.status === "Pending")
        .map((p): PendingReview => ({ kind: "provider", id: p.id, name: p.businessName, address: p.address, submittedAt: p.updatedAt })),
    ].sort((a, b) => a.submittedAt.localeCompare(b.submittedAt));
  },

  listMiniHouseDocuments: (token: string, id: string) => request<ReviewDocument[]>(`/minihouses/${id}/documents`, token),

  review: (token: string, kind: ReviewKind, id: string, approved: boolean, reason?: string) =>
    request<unknown>(`/${kind === "minihouse" ? "minihouses" : "providers"}/${id}/review`, token, {
      method: "POST",
      body: JSON.stringify({ approved, reason: reason?.trim() || null }),
    }),
};
