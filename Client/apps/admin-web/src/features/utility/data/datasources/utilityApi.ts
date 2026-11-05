import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { ElectricityInput, MeterReadingItem, ReadingHouse, ReadingRoom, TransferInput, TransferStay } from "../../domain/entities/utility";
type AuthFetch = (input: string, init?: RequestInit) => Promise<Response>;
export function createUtilityApi(authFetch: AuthFetch) {
  async function call<T>(path: string, method = "GET", body?: unknown): Promise<T> {
    const response = await authFetch(`${GATEWAY_API_URL}/${path}`, { method,
      headers: { Accept: "application/json", ...(body === undefined ? {} : { "Content-Type": "application/json" }) },
      body: body === undefined ? undefined : JSON.stringify(body) });
    const payload = await response.json().catch(() => null);
    if (!response.ok) throw new Error(payload?.message ?? `Không thể xử lý yêu cầu (HTTP ${response.status}).`);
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
