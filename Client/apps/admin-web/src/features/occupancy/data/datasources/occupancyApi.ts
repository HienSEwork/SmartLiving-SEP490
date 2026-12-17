import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type {
  AssignOccupancyPayload,
  CheckInPayload,
  CheckOutPayload,
  Departure,
  OccupancyRecord,
  OccupancyStatus,
  RoomOption,
  TransferPayload,
} from "../../domain/entities/occupancy";
import { t } from "../../../../shared/i18n/language";

/** MSG15: shown when the Core API cannot be reached or answers without a message. */
export const OCCUPANCY_UNAVAILABLE = t("Không thể kết nối máy chủ SmartLiving. Vui lòng thử lại sau.");


function mapStatus(raw: string): OccupancyStatus {
  const upper = raw?.toUpperCase() || "ACTIVE";
  if (upper === "ASSIGNED") return "ASSIGNED";
  if (upper === "ACTIVE") return "ACTIVE";
  if (upper === "CHECKEDOUT" || upper === "COMPLETED") return "COMPLETED";
  if (upper === "TRANSFERRED") return "TRANSFERRED";
  return "ACTIVE";
}

// eslint-disable-next-line @typescript-eslint/no-explicit-any
function toRecord(o: any): OccupancyRecord {
  return {
    id: o.id,
    roomId: o.roomId,
    roomCode: o.roomCode ?? "",
    miniHouseId: o.miniHouseId,
    miniHouseName: o.miniHouseName ?? "",
    residentId: o.residentId,
    residentName: o.residentName ?? "",
    residentPhone: o.residentPhone ?? "",
    residentIdentityNo: o.residentIdentityNo,
    checkInDate: o.checkInDate,
    checkOutDate: o.checkOutDate ?? undefined,
    isRepresentative: !!o.isRepresentative,
    tempResidenceNote: o.tempResidenceNote ?? undefined,
    status: mapStatus(o.status),
  };
}

/**
 * Calls the gateway with the owner's access token (from useAuth().getAccessToken, refreshed when needed) and unwraps
 * the {success, data | message} envelope; throws the server's message on failure.
 */
async function send<T>(token: string, path: string, method: string, body?: unknown): Promise<T> {
  let res: Response;
  try {
    res = await fetch(`${GATEWAY_API_URL}${path}`, {
      method,
      headers: {
        Accept: "application/json",
        Authorization: `Bearer ${token}`,
        ...(body === undefined ? {} : { "Content-Type": "application/json" }),
      },
      credentials: "omit",
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new Error(OCCUPANCY_UNAVAILABLE);
  }
  const envelope = await res.json().catch(() => null);
  if (!res.ok || !envelope?.success) {
    throw new Error(envelope?.message || OCCUPANCY_UNAVAILABLE);
  }
  return envelope.data as T;
}

export async function fetchOccupancies(token: string, filters?: {
  miniHouseId?: string;
  roomId?: string;
  residentId?: string;
  status?: string;
  search?: string;
}): Promise<OccupancyRecord[]> {
  const params = new URLSearchParams();
  if (filters?.miniHouseId) params.append("miniHouseId", filters.miniHouseId);
  if (filters?.roomId) params.append("roomId", filters.roomId);
  if (filters?.residentId) params.append("residentId", filters.residentId);
  if (filters?.status) params.append("status", filters.status);
  if (filters?.search) params.append("search", filters.search);
  const qs = params.toString();
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  const rows = await send<any[]>(token, `/occupancies${qs ? `?${qs}` : ""}`, "GET");
  return (rows ?? []).map(toRecord);
}

/**
 * Read-only stay list for screens that already hold useAuth().authFetch (owner dashboard, resident directory).
 * Same endpoint and mapping as fetchOccupancies.
 */
export async function listOccupancies(
  authFetch: (url: string, init?: RequestInit) => Promise<Response>,
): Promise<OccupancyRecord[]> {
  let res: Response;
  try {
    res = await authFetch(`${GATEWAY_API_URL}/occupancies`, { headers: { Accept: "application/json" } });
  } catch {
    throw new Error(OCCUPANCY_UNAVAILABLE);
  }
  const envelope = await res.json().catch(() => null);
  if (!res.ok || !envelope?.success || !Array.isArray(envelope.data)) {
    throw new Error(envelope?.message || OCCUPANCY_UNAVAILABLE);
  }
  return envelope.data.map(toRecord);
}

/** Rooms of the owner's Mini-Houses, with the house name, for the transfer form. */
export async function fetchRoomOptions(token: string): Promise<RoomOption[]> {
  const [rooms, houses] = await Promise.all([
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    send<any[]>(token, "/rooms", "GET"),
    send<{ id: string; name: string }[]>(token, "/rooms/houses", "GET"),
  ]);
  const houseName = new Map((houses ?? []).map((h) => [h.id, h.name]));
  return (rooms ?? []).map((r) => ({
    id: r.id,
    roomCode: r.roomCode,
    miniHouseId: r.miniHouseId,
    miniHouseName: houseName.get(r.miniHouseId) ?? "",
    status: r.status,
    capacity: r.capacity,
  }));
}

export async function assignOccupancy(token: string, payload: AssignOccupancyPayload): Promise<OccupancyRecord> {
  return toRecord(await send(token, "/occupancies/assign", "POST", payload));
}

export async function checkInOccupancy(token: string, id: string, payload?: CheckInPayload): Promise<OccupancyRecord> {
  return toRecord(await send(token, `/occupancies/${id}/check-in`, "POST", payload ?? {}));
}

export async function checkOutOccupancy(token: string, id: string, payload?: CheckOutPayload): Promise<OccupancyRecord> {
  return toRecord(await send(token, `/occupancies/${id}/check-out`, "POST", payload ?? {}));
}

export async function transferOccupancy(token: string, id: string, payload: TransferPayload): Promise<OccupancyRecord> {
  return toRecord(await send(token, `/occupancies/${id}/transfer`, "POST", payload));
}

export async function setRepresentative(token: string, id: string, isRepresentative: boolean): Promise<OccupancyRecord> {
  return toRecord(await send(token, `/occupancies/${id}/representative`, "POST", { isRepresentative }));
}

export function fetchDeparture(token: string, id: string): Promise<Departure> {
  return send<Departure>(token, `/occupancies/${id}/departure`, "GET");
}

export async function updateTemporaryResidence(token: string, id: string, note: string): Promise<OccupancyRecord> {
  return toRecord(await send(token, `/occupancies/${id}/temporary-residence`, "PUT", { note: note.trim() || null }));
}

export async function cancelOccupancy(token: string, id: string): Promise<void> {
  await send(token, `/occupancies/${id}`, "DELETE");
}
