import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { CreateResidentPayload, ResidentDetail, ResidentItem, ResidentRoomOption, SaveResidentPayload } from "../../domain/entities/resident";
import { t } from "../../../../shared/i18n/language";

// FE-05 calls through the API Gateway with the owner's token. Errors carry the Core API message and field.

const OFFLINE = t("Không thể kết nối máy chủ SmartLiving. Vui lòng thử lại sau."); // MSG15

/** Error of the Core API; `field` names the invalid input when there is one. */
export class ResidentApiError extends Error {
  constructor(message: string, public readonly field: string | null = null) {
    super(message);
  }
}

async function request<T>(path: string, token: string, init?: RequestInit): Promise<T> {
  let res: Response;
  try {
    res = await fetch(`${GATEWAY_API_URL}${path}`, {
      ...init,
      headers: { Accept: "application/json", Authorization: `Bearer ${token}`, ...(init?.body ? { "Content-Type": "application/json" } : {}) },
    });
  } catch {
    throw new ResidentApiError(OFFLINE);
  }
  const envelope = await res.json().catch(() => null);
  if (!res.ok || !envelope?.success) {
    throw new ResidentApiError(envelope?.message ?? OFFLINE, envelope?.field ?? null);
  }
  return envelope.data as T;
}

/** Empty strings become absent so the API treats optional fields as not given. */
const clean = (payload: SaveResidentPayload | CreateResidentPayload) =>
  Object.fromEntries(Object.entries(payload).map(([k, v]) => [k, typeof v === "string" && !v.trim() ? undefined : v]));

export interface ResidentFilters {
  search?: string;
  status?: string;
}

export async function fetchResidents(token: string, filters: ResidentFilters = {}): Promise<ResidentItem[]> {
  const qs = new URLSearchParams();
  if (filters.search?.trim()) qs.set("search", filters.search.trim());
  if (filters.status) qs.set("status", filters.status);
  const query = qs.toString();
  return request<ResidentItem[]>(`/residents${query ? `?${query}` : ""}`, token);
}

export const residentApi = {
  get: (token: string, id: string) => request<ResidentDetail>(`/residents/${id}`, token),
  rooms: (token: string) => request<ResidentRoomOption[]>("/residents/rooms", token),
  create: (token: string, payload: CreateResidentPayload) =>
    request<ResidentItem>("/residents", token, { method: "POST", body: JSON.stringify(clean(payload)) }),
  update: (token: string, id: string, payload: SaveResidentPayload) =>
    request<ResidentItem>(`/residents/${id}`, token, { method: "PUT", body: JSON.stringify(clean(payload)) }),
  reissueAccount: (token: string, id: string, email: string) =>
    request<ResidentItem>(`/residents/${id}/account/temporary-password`, token, { method: "POST", body: JSON.stringify({ email: email.trim() || undefined }) }),
  deactivate: (token: string, id: string) => request<ResidentItem>(`/residents/${id}`, token, { method: "DELETE" }),
};
