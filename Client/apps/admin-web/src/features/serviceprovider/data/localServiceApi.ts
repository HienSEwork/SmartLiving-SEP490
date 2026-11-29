import { GATEWAY_API_URL } from "../../../shared/api/gateway";
import { LocalServiceError, type LocalService, type LocalServiceInput, type ServiceCategory, type CategoryInput, type ServiceNotice, type SponsoredLocalService } from "../domain/localService";
import { t } from "../../../shared/i18n/language";

export function createLocalServiceApi(authFetch: (input: string, init?: RequestInit) => Promise<Response>) {
  async function request<T>(path: string, method = "GET", body?: unknown, signal?: AbortSignal, resource = "local-services"): Promise<T> {
    const response = await authFetch(`${GATEWAY_API_URL}/${resource}${path}`, {
      method, signal, headers: body === undefined ? undefined : { "Content-Type": "application/json" },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
    const payload = await response.json().catch(() => null);
    if (!response.ok || !payload?.success) {
      const field = payload?.field ?? (payload?.errors ? Object.keys(payload.errors)[0] : undefined);
      throw new LocalServiceError(payload?.message ?? payload?.errors?.[field]?.[0] ?? t("Không thể xử lý dịch vụ. Vui lòng thử lại."), field);
    }
    return payload.data as T;
  }
  return {
    listings: (admin: boolean, signal?: AbortSignal) => request<LocalService[]>(admin ? "/management" : "/me", "GET", undefined, signal),
    categories: (signal?: AbortSignal) => request<ServiceCategory[]>("/categories", "GET", undefined, signal),
    create: (input: LocalServiceInput) => request<LocalService>("", "POST", input),
    update: (id: string, input: LocalServiceInput) => request<LocalService>(`/${id}`, "PUT", input),
    submit: (id: string) => request<LocalService>(`/${id}/submit`, "POST"),
    publish: (id: string, published: boolean) => request<LocalService>(`/${id}/publish`, "POST", { published }),
    review: (id: string, approved: boolean, reason: string | null) => request<LocalService>(`/${id}/review`, "POST", { approved, reason }),
    sponsored: (signal?: AbortSignal) => request<SponsoredLocalService[]>("/sponsored", "GET", undefined, signal),
    sponsorReview: (id: string, approved: boolean, reason: string | null) => request<LocalService>(`/${id}/sponsor-review`, "POST", { approved, reason }),
    saveCategory: (id: string | null, input: CategoryInput) => request<ServiceCategory>(id ? `/categories/${id}` : "/categories", id ? "PUT" : "POST", input),
    deleteCategory: (id: string) => request<{id: string}>(`/categories/${id}`, "DELETE"),
    profile: (signal?: AbortSignal) => request<{ status: string; latitude: number | null; longitude: number | null } | null>("/me", "GET", undefined, signal, "providers"),
    notices: async (signal?: AbortSignal) => (await request<ServiceNotice[]>("", "GET", undefined, signal, "notifications")).filter(n => n.referenceType === "LocalService"),
  };
}
