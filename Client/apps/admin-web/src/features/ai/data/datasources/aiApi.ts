import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { Diagnosis, DiagnoseInput, EscalateInput } from "../../domain/entities/ai";
import { categoryOf } from "../../domain/entities/ai";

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
const MSG15 ="Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.";
const OFFLINE = "Không kết nối được máy chủ SmartLiving. Vui lòng kiểm tra mạng và thử lại.";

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
    if (payload?.errors) throw new AiApiError(response.status, "MSG03", "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.");
    const message = response.status === 403 && !payload?.message ? "Bạn không có quyền thực hiện thao tác này." : payload?.message ?? MSG15;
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

  escalate: async (authFetch: AuthFetch, d: Diagnosis, input: EscalateInput) => {
    const form = new FormData();
    form.append("roomId", d.roomId);
    form.append("category", categoryOf(d.equipmentType));
    form.append("title", input.title.trim());
    form.append("description", input.description.trim());
    form.append("priority", d.needsTechnician ? "High" : "Medium");
    form.append("aiDiagnosisId", d.id);
    return (await call<{ id: string; requestNo: string }>(authFetch, "maintenance/requests", { method: "POST", body: form })).data;
  },

  openRequests: async (authFetch: AuthFetch, d: Diagnosis) => {
    const category = categoryOf(d.equipmentType);
    const list = (await call<{ id: string; requestNo: string; roomId: string; category: string; title: string; status: string }[]>(
      authFetch, "maintenance/requests")).data;
    return list.filter((r) => r.roomId === d.roomId && r.category === category && OPEN.includes(r.status));
  },

  roomCodes: async (authFetch: AuthFetch) => {
    const rooms = (await call<{ id: string; roomCode: string }[]>(authFetch, "rooms")).data;
    return Object.fromEntries(rooms.map((r) => [r.id, r.roomCode])) as Record<string, string>;
  },
};
