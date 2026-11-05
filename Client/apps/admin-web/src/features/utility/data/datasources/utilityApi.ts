import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { ElectricityInput, MeterReadingItem, ReadingHouse, ReadingRoom, TransferInput, TransferStay } from "../../domain/entities/utility";
type AuthFetch = (input: string, init?: RequestInit) => Promise<Response>;
export function createUtilityApi(authFetch: AuthFetch) {
  async function call<T>(path: string, method = "GET", body?: unknown): Promise<T> {
    let response: Response;
    try {
      response = await authFetch(`${GATEWAY_API_URL}/${path}`, {
        method,
        headers: { Accept: "application/json", ...(body === undefined ? {} : { "Content-Type": "application/json" }) },
        body: body === undefined ? undefined : JSON.stringify(body),
      });
    } catch {
      throw new Error("Không kết nối được. Vui lòng kiểm tra mạng và thử lại.");
    }
    const payload = await response.json().catch(() => null);
    if (!response.ok) throw new Error(payload?.message ?? "Chưa thể xử lý yêu cầu. Vui lòng thử lại sau.");
    if (!payload || !("data" in payload)) throw new Error("Không tải được dữ liệu. Vui lòng thử lại.");
    return payload.data;
  }
  return {
    readings: (roomId?: string, periodMonth?: string) => {
      const query = new URLSearchParams();
      if (roomId) query.set("roomId", roomId);
      if (periodMonth) query.set("periodMonth", periodMonth);
      return call<MeterReadingItem[]>(`utility/readings?${query}`);
    },
    houses: () => call<ReadingHouse[]>("rooms/houses"),
    rooms: () => call<ReadingRoom[]>("rooms"),
    transfers: () => call<TransferStay[]>("occupancies"),
    record: (body: ElectricityInput) => call<MeterReadingItem>("utility/readings/electricity", "POST", body),
    update: (id: string, body: ElectricityInput) => call<MeterReadingItem>(`utility/readings/electricity/${encodeURIComponent(id)}`, "PUT", body),
    transfer: (body: TransferInput) => call<MeterReadingItem[]>("utility/readings/electricity/transfers", "POST", body),
  };
}
