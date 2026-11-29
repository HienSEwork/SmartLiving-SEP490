import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { AnomalyAlert, AnomalyFilter, Diagnosis, DiagnoseInput, EscalateInput } from "../../domain/entities/ai";
import { categoryOf } from "../../domain/entities/ai";
import { t } from "../../../../shared/i18n/language";

export type AuthFetch = (input: string, init?: RequestInit) => Promise<Response>;

export class AiApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly code: string,
    message: string,
    public readonly field: string | null = null,
  ) {
    super(message);
    this.name = "AiApiError";
  }
}

const OPEN = ["Pending", "Assigned", "Accepted", "InProgress"];
const MSG15 =t("Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.");
const OFFLINE = t("Không kết nối được máy chủ SmartLiving. Vui lòng kiểm tra mạng và thử lại.");

async function call<T>(authFetch: AuthFetch, path: string, init?: RequestInit): Promise<{ data: T; message: string | null }> {
  let response: Response;
  try {
    response = await authFetch(`${GATEWAY_API_URL}/${path}`, { ...init, headers: { Accept: "application/json", ...init?.headers } });
  } catch {
    throw new AiApiError(0, "NETWORK", OFFLINE);
  }
  const payload = (await response.json().catch(() => null)) as
    | { data: T; message: string | null; code?: string; field?: string | null; errors?: unknown }
    | null;
  if (!response.ok) {
    if (payload?.errors) throw new AiApiError(response.status, "MSG03", t("Dữ liệu không hợp lệ. Vui lòng kiểm tra lại."));
    const message = response.status === 403 && !payload?.message ? t("Bạn không có quyền thực hiện thao tác này.") : payload?.message ?? MSG15;
    throw new AiApiError(response.status, payload?.code ?? `HTTP_${response.status}`, message, payload?.field ?? null);
  }
  return { data: payload?.data as T, message: payload?.message ?? null };
}

export const aiApi = {
  list: async (authFetch: AuthFetch) => (await call<Diagnosis[]>(authFetch, "ai/diagnoses")).data,

  get: async (authFetch: AuthFetch, id: string) => (await call<Diagnosis>(authFetch, `ai/diagnoses/${id}`)).data,

  diagnose: (authFetch: AuthFetch, input: DiagnoseInput) => {
    const form = new FormData();
    if (input.image) form.append("image", input.image);
    if (input.equipment) form.append("equipmentType", input.equipment);
    if (input.description.trim()) form.append("description", input.description.trim());
    return call<Diagnosis>(authFetch, "ai/diagnoses", { method: "POST", body: form });
  },

  escalate: async (authFetch: AuthFetch, d: Diagnosis, input: EscalateInput, image: File | null) => {
    const form = new FormData();
    form.append("roomId", d.roomId);
    form.append("category", categoryOf(d.equipmentType));
    form.append("title", input.title.trim());
    form.append("description", input.description.trim());
    form.append("priority", d.needsTechnician ? "High" : "Medium");
    form.append("aiDiagnosisId", d.id);
    if (image) form.append("images", image);
    return (await call<{ id: string; requestNo: string }>(authFetch, "maintenance/requests", { method: "POST", body: form })).data;
  },

  openRequests: async (authFetch: AuthFetch, d: Diagnosis) => {
    const category = categoryOf(d.equipmentType);
    const list = (await call<{ id: string; requestNo: string; roomId: string; category: string; title: string; status: string }[]>(
      authFetch, "maintenance/requests")).data;
    return list.filter((r) => r.roomId === d.roomId && r.category === category && OPEN.includes(r.status));
  },

  image: async (authFetch: AuthFetch, id: string): Promise<File | null> => {
    try {
      const response = await authFetch(`${GATEWAY_API_URL}/ai/diagnoses/${id}/image`);
      if (!response.ok) return null;
      const blob = await response.blob();
      const ext = blob.type === "image/png" ? "png" : blob.type === "image/webp" ? "webp" : "jpg";
      return new File([blob], `chan-doan-ai.${ext}`, { type: blob.type || "image/jpeg" });
    } catch {
      return null;
    }
  },

  remove: (authFetch: AuthFetch, id: string) => call<null>(authFetch, `ai/diagnoses/${id}`, { method: "DELETE" }),

  cleanUp: async (authFetch: AuthFetch, olderThanDays: number) =>
    (await call<{ deletedCount: number }>(authFetch, `ai/diagnoses?olderThanDays=${olderThanDays}`, { method: "DELETE" })).data,

  dismiss: (authFetch: AuthFetch, id: string) => call<null>(authFetch, `ai/anomalies/${id}`, { method: "DELETE" }),

  anomalies: async (authFetch: AuthFetch, filter: AnomalyFilter) => {
    const query = new URLSearchParams();
    if (filter.utilityType) query.set("utilityType", filter.utilityType);
    if (filter.severity) query.set("severity", filter.severity);
    if (filter.status) query.set("status", filter.status);
    const suffix = query.toString() ? `?${query}` : "";
    return (await call<AnomalyAlert[]>(authFetch, `ai/anomalies${suffix}`)).data;
  },

  roomCodes: async (authFetch: AuthFetch) => {
    const rooms = (await call<{ id: string; roomCode: string }[]>(authFetch, "rooms")).data;
    return Object.fromEntries(rooms.map((r) => [r.id, r.roomCode])) as Record<string, string>;
  },
};
