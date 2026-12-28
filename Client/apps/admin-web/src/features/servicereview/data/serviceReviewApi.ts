import { GATEWAY_API_URL } from "../../../shared/api/gateway";
import { t } from "../../../shared/i18n/language";
import { ServiceReviewError, type AdminReview, type ContactChannel, type HiddenReview, type ReviewStatus, type OwnService, type ReportStatus, type ReviewReport, type ServiceReview, type ServiceReviewList } from "../domain/serviceReview";

export function serviceReviewApi(authFetch: (input: string, init?: RequestInit) => Promise<Response>) {
  async function request<T>(path: string, method = "GET", body?: unknown, signal?: AbortSignal): Promise<T> {
    const response = await authFetch(`${GATEWAY_API_URL}/${path}`, {
      method, signal, headers: body === undefined ? undefined : { "Content-Type": "application/json" },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
    const payload = await response.json().catch(() => null);
    if (!response.ok || !payload?.success) {
      const field = payload?.field ?? (payload?.errors ? Object.keys(payload.errors)[0] : undefined);
      throw new ServiceReviewError(payload?.message ?? payload?.errors?.[field]?.[0] ?? t("Không thể xử lý đánh giá. Vui lòng thử lại."), response.status, field);
    }
    return payload.data as T;
  }
  return {
    list: (serviceId: string, signal?: AbortSignal) => request<ServiceReviewList>(`local-services/${serviceId}/reviews`, "GET", undefined, signal),
    /** The caller's own review, or null when there is none. */
    mine: (serviceId: string, signal?: AbortSignal) => request<ServiceReview | null>(`local-services/${serviceId}/reviews/mine`, "GET", undefined, signal),
    withdraw: (serviceId: string) => request<{ withdrawn: boolean }>(`local-services/${serviceId}/reviews/mine`, "DELETE"),
    hidden: (serviceId: string, signal?: AbortSignal) => request<HiddenReview[]>(`local-services/${serviceId}/reviews/hidden`, "GET", undefined, signal),
    all: (status: ReviewStatus | "", signal?: AbortSignal) => request<AdminReview[]>(`service-reviews${status ? `?status=${status}` : ""}`, "GET", undefined, signal),
    contact: (serviceId: string, channel: ContactChannel) => request<{ id: string }>(`local-services/${serviceId}/contacts`, "POST", { channel }),
    submit: (serviceId: string, rating: number, comment: string) => request<ServiceReview>(`local-services/${serviceId}/reviews`, "POST", { rating, comment: comment.trim() || null }),
    /** Photos replace the earlier ones; no files removes them. At most 3 JPEG, PNG or WebP of 5 MB. */
    uploadImages: async (serviceId: string, files: File[]) => {
      const data = new FormData();
      for (const file of files) data.append("images", file, file.name);
      if (files.length === 0) data.append("clear", "true");
      const response = await authFetch(`${GATEWAY_API_URL}/local-services/${serviceId}/reviews/images`, { method: "POST", body: data });
      const payload = await response.json().catch(() => null);
      if (!response.ok || !payload?.success) throw new ServiceReviewError(payload?.message ?? t("Không tải được ảnh. Vui lòng thử lại."), response.status, payload?.field);
      return payload.data as ServiceReview;
    },
    /** A photo needs the sign-in header, so it is fetched and shown through an object URL. */
    imageUrl: async (imageId: string, signal?: AbortSignal) => {
      const response = await authFetch(`${GATEWAY_API_URL}/service-reviews/images/${imageId}`, { signal });
      if (!response.ok) throw new ServiceReviewError(t("Không mở được ảnh."), response.status);
      return URL.createObjectURL(await response.blob());
    },
    reply: (reviewId: string, text: string) => request<ServiceReview>(`service-reviews/${reviewId}/reply`, "POST", { text }),
    report: (reviewId: string, reason: string) => request<ReviewReport>(`service-reviews/${reviewId}/report`, "POST", { reason }),
    reports: (status: ReportStatus, signal?: AbortSignal) => request<ReviewReport[]>(`service-reviews/reports?status=${status}`, "GET", undefined, signal),
    resolve: (reportId: string, hideReview: boolean, note: string) => request<ReviewReport>(`service-reviews/reports/${reportId}/resolve`, "POST", { hideReview, note }),
    ownServices: (signal?: AbortSignal) => request<OwnService[]>("local-services/me", "GET", undefined, signal),
  };
}
