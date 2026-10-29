// FE-14 Technician Management — HTTP data source (API-073 … API-077) through the API Gateway.

import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import {
  TechnicianApiError,
  type Technician,
  type TechnicianDetail,
  type TechnicianInput,
  type TechnicianQuery,
  type TechnicianStatus,
} from "../../domain/entities/technician";

export type AuthFetch = (input: string, init?: RequestInit) => Promise<Response>;

async function send<T>(authFetch: AuthFetch, path: string, init: RequestInit = {}): Promise<T> {
  let response: Response;
  try {
    response = await authFetch(`${GATEWAY_API_URL}${path}`, init);
  } catch {
    throw new TechnicianApiError(0, "NETWORK", "Không kết nối được máy chủ SmartLiving.");
  }
  const payload = (await response.json().catch(() => null)) as
    | { data?: T; code?: string; message?: string; field?: string | null }
    | null;
  if (!response.ok) {
    throw new TechnicianApiError(response.status, payload?.code ?? `HTTP_${response.status}`,
      payload?.message ?? `HTTP ${response.status}`, payload?.field ?? null);
  }
  return payload?.data as T;
}

const json = (method: string, body: unknown): RequestInit => ({
  method,
  headers: { "Content-Type": "application/json" },
  body: JSON.stringify(body),
});

export function createTechnicianApi(authFetch: AuthFetch) {
  return {
    list(query: TechnicianQuery = {}) {
      const params = new URLSearchParams();
      for (const [key, value] of Object.entries(query)) if (value) params.set(key, value);
      const text = params.toString();
      return send<Technician[]>(authFetch, `/technicians${text ? `?${text}` : ""}`);
    },
    get: (id: string) => send<TechnicianDetail>(authFetch, `/technicians/${id}`),
    create: (input: TechnicianInput) =>
      send<TechnicianDetail>(authFetch, "/technicians", json("POST", { ...input, userEmail: input.userEmail || null })),
    update: (id: string, input: TechnicianInput) =>
      send<TechnicianDetail>(authFetch, `/technicians/${id}`, json("PUT", {
        fullName: input.fullName, phone: input.phone, specialty: input.specialty,
      })),
    changeStatus: (id: string, status: TechnicianStatus, review?: { phone: string; specialty: string }) =>
      send<TechnicianDetail>(authFetch, `/technicians/${id}/status`, json("POST", { status, ...review })),
  };
}

export type TechnicianApi = ReturnType<typeof createTechnicianApi>;
