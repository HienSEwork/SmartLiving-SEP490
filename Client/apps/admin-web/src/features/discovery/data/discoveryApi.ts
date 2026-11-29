import { GATEWAY_API_URL } from "../../../shared/api/gateway";
import { DiscoveryError, type DiscoveryService, type NearbySearchParams, type DiscoveryCategory, type DiscoveryAddress } from "../domain/discovery";
import { t } from "../../../shared/i18n/language";

export function discoveryApi(authFetch: (input: string, init?: RequestInit) => Promise<Response>) {
  async function request<T>(path: string, signal?: AbortSignal): Promise<T> {
    const response = await authFetch(`${GATEWAY_API_URL}/${path}`, { signal });
    const payload = await response.json().catch(() => null);
    if (!response.ok || !payload?.success) {
      const field = payload?.field ?? (payload?.errors ? Object.keys(payload.errors)[0] : undefined);
      throw new DiscoveryError(payload?.message ?? payload?.errors?.[field]?.[0] ?? t("Không thể tải dịch vụ. Vui lòng thử lại."), response.status, field);
    }
    return payload.data as T;
  }
  return {
    addresses: (query: string, signal?: AbortSignal) => request<DiscoveryAddress[]>(`discovery/addresses?${new URLSearchParams({ query })}`, signal),
    search: (params: NearbySearchParams, signal?: AbortSignal) => {
      const query = new URLSearchParams({ latitude: String(params.latitude), longitude: String(params.longitude), radiusMeters: String(params.radiusMeters) });
      if (params.keyword.trim()) query.set("keyword", params.keyword.trim());
      if (params.categoryId) query.set("categoryId", params.categoryId);
      return request<DiscoveryService[]>(`discovery/nearby?${query}`, signal);
    },
    detail: (id: string, signal?: AbortSignal) => request<DiscoveryService>(`discovery/services/${encodeURIComponent(id)}`, signal),
    categories: async (signal?: AbortSignal) => (await request<DiscoveryCategory[]>("local-services/categories", signal)).filter(c => c.isActive),
  };
}
