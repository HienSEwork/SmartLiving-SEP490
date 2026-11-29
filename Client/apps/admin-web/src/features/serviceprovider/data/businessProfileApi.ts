import { GATEWAY_API_URL } from "../../../shared/api/gateway";
import { BusinessProfileError, type BusinessProfile, type BusinessProfileInput, type ProviderInvitation, type ProviderNotice } from "../domain/businessProfile";
import type { ProviderAddressChoice } from "../domain/providerLocation";
import { t } from "../../../shared/i18n/language";

export function createBusinessProfileApi(authFetch: (input: string, init?: RequestInit) => Promise<Response>) {
  async function request<T>(path: string, method = "GET", body?: unknown, signal?: AbortSignal, resource = "providers"): Promise<T> {
    const response = await authFetch(`${GATEWAY_API_URL}/${resource}${path}`, {
      method, signal, headers: body === undefined ? undefined : { "Content-Type": "application/json" },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
    const payload = await response.json().catch(() => null);
    if (!response.ok) {
      const validationField = payload?.errors ? Object.keys(payload.errors)[0] : undefined;
      throw new BusinessProfileError(payload?.message ?? (validationField ? payload.errors[validationField]?.[0] : null)
        ?? t("Không thể xử lý hồ sơ. Vui lòng kiểm tra phiên đăng nhập và thử lại."), payload?.field ?? validationField);
    }
    if (!payload?.success) throw new BusinessProfileError(t("Phản hồi hồ sơ không hợp lệ."));
    return payload.data as T;
  }
  return {
    addresses: (query: string, signal?: AbortSignal) => request<ProviderAddressChoice[]>(`/addresses?query=${encodeURIComponent(query)}`, "GET", undefined, signal),
    mine: (signal?: AbortSignal) => request<BusinessProfile | null>("/me", "GET", undefined, signal),
    create: (input: BusinessProfileInput, invitationCode: string) => request<BusinessProfile>("/me", "POST", { ...input, invitationCode }),
    invitations: (signal?: AbortSignal) => request<ProviderInvitation[]>("/invitations", "GET", undefined, signal),
    createInvitation: (note: string | null) => request<ProviderInvitation>("/invitations", "POST", { note }),
    update: (input: BusinessProfileInput) => request<BusinessProfile>("/me", "PUT", input),
    submit: () => request<BusinessProfile>("/me/submit", "POST"),
    deactivate: () => request<BusinessProfile>("/me/deactivate", "POST"),
    resume: () => request<BusinessProfile>("/me/resume", "POST"),
    management: (signal?: AbortSignal) => request<BusinessProfile[]>("/management", "GET", undefined, signal),
    suspend: (id: string, reason: string) => request<BusinessProfile>(`/${encodeURIComponent(id)}/deactivate`, "POST", { reason }),
    reinstate: (id: string) => request<BusinessProfile>(`/${encodeURIComponent(id)}/reinstate`, "POST"),
    review: (id: string, approved: boolean, reason: string | null) => request<BusinessProfile>(`/${encodeURIComponent(id)}/review`, "POST", { approved, reason }),
    notices: async (signal?: AbortSignal) => (await request<ProviderNotice[]>("", "GET", undefined, signal, "notifications"))
      .filter(notice => notice.referenceType === "ServiceProvider"),
  };
}
