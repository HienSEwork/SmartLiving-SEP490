// FE-14 Technician Management — HTTP data source (API-073 … API-077) through the API Gateway.

import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import {
  TechnicianApiError,
  type InvitationPreview,
  type InviteResult,
  type OwnerInvitation,
  type Technician,
  type TechnicianDetail,
  type TechnicianInput,
  type TechnicianQuery,
  type TechnicianStatus,
} from "../../domain/entities/technician";
import { t } from "../../../../shared/i18n/language";

export type AuthFetch = (input: string, init?: RequestInit) => Promise<Response>;

async function send<T>(authFetch: AuthFetch, path: string, init: RequestInit = {}): Promise<T> {
  let response: Response;
  try {
    response = await authFetch(`${GATEWAY_API_URL}${path}`, init);
  } catch {
    throw new TechnicianApiError(0, "NETWORK", t("Không kết nối được máy chủ SmartLiving."));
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
    /** UC-65: invite by email only; the technician enters their own profile. Sending again replaces the earlier link. */
    add: (email: string) => send<InviteResult>(authFetch, "/technicians", json("POST", { email })),
    /** Invitations to new technicians that are not answered yet (expired ones included). */
    invitations: () => send<OwnerInvitation[]>(authFetch, "/technicians/invitations"),
    cancelInvitation: (invitationId: string) =>
      send<null>(authFetch, `/technicians/invitations/${invitationId}`, { method: "DELETE" }),
    changeStatus: (id: string, status: TechnicianStatus) =>
      send<TechnicianDetail>(authFetch, `/technicians/${id}/status`, json("POST", { status })),
    /** Invite the technician of an old entry that has no login yet; sending again replaces the earlier link. */
    invite: (id: string, email: string) => send<InviteResult>(authFetch, `/technicians/${id}/invitation`, json("POST", { email })),
    revokeInvitation: (id: string) => send<TechnicianDetail>(authFetch, `/technicians/${id}/invitation`, { method: "DELETE" }),
  };
}

/** Public calls of the invitation page (no session). The token travels in the body, never in the API URL. */
export function createInvitationApi() {
  const anonymous: AuthFetch = (input, init) => fetch(input, init);
  return {
    preview: (token: string) => send<InvitationPreview>(anonymous, "/technician-invitations/preview", json("POST", { token })),
    accept: (token: string, profile: TechnicianInput, password: string, confirmPassword: string) =>
      send<{ email: string }>(anonymous, "/technician-invitations/accept",
        json("POST", { token, ...profile, password, confirmPassword })),
  };
}

export type TechnicianApi = ReturnType<typeof createTechnicianApi>;
