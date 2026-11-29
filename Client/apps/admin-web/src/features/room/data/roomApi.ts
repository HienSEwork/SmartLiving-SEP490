import { GATEWAY_API_URL } from "../../../shared/api/gateway";
import { RoomApiError, type Room, type RoomHouse, type RoomInput, type RoomStatus } from "../domain/room";
import { t } from "../../../shared/i18n/language";

type AuthFetch = (input: string, init?: RequestInit) => Promise<Response>;

export function createRoomApi(authFetch: AuthFetch) {
  async function request<T>(path: string, method = "GET", body?: unknown, signal?: AbortSignal): Promise<T> {
    const response = await authFetch(`${GATEWAY_API_URL}/rooms${path}`, {
      method, signal,
      headers: body === undefined ? undefined : { "Content-Type": "application/json" },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
    if (response.status === 204) return undefined as T;
    const payload = await response.json().catch(() => null);
    if (!response.ok) {
      const validationField = payload?.errors ? Object.keys(payload.errors)[0] : undefined;
      const field = payload?.field ?? (validationField ? validationField.charAt(0).toLowerCase() + validationField.slice(1) : undefined);
      const validationMessage = validationField ? payload.errors[validationField]?.[0] : undefined;
      throw new RoomApiError(payload?.message ?? validationMessage ?? (response.status === 403
        ? t("Bạn không có quyền quản lý phòng này.") : response.status === 401
          ? t("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.") : t("Không thể tải hoặc lưu dữ liệu phòng. Vui lòng thử lại.")), field);
    }
    if (!payload?.success) throw new RoomApiError(t("Phản hồi dữ liệu phòng không hợp lệ."));
    return payload.data as T;
  }
  return {
    houses: (signal?: AbortSignal) => request<RoomHouse[]>("/houses", "GET", undefined, signal),
    list: (houseId?: string, signal?: AbortSignal) =>
      request<Room[]>(houseId ? `?miniHouseId=${encodeURIComponent(houseId)}` : "", "GET", undefined, signal),
    detail: (id: string) => request<Room>(`/${encodeURIComponent(id)}`),
    create: (miniHouseId: string, input: RoomInput) => request<Room>("", "POST", { ...input, miniHouseId }),
    update: (id: string, input: RoomInput, status: RoomStatus) => request<Room>(`/${encodeURIComponent(id)}`, "PUT", { ...input, status }),
    remove: (id: string) => request<void>(`/${encodeURIComponent(id)}`, "DELETE"),
  };
}
