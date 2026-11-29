import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import { loadSession } from "../../../auth/data/sessionStore";
import type {
  AssignOccupancyPayload,
  CheckInPayload,
  CheckOutPayload,
  OccupancyRecord,
  OccupancyStatus,
  TransferPayload,
} from "../../domain/entities/occupancy";

function getAuthHeaders(): HeadersInit {
  const session = loadSession();
  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    Accept: "application/json",
  };
  if (session?.accessToken) {
    headers["Authorization"] = `Bearer ${session.accessToken}`;
  }
  return headers;
}

function mapStatus(raw: string): OccupancyStatus {
  const upper = raw?.toUpperCase() || "ACTIVE";
  if (upper === "ASSIGNED") return "ASSIGNED";
  if (upper === "ACTIVE") return "ACTIVE";
  if (upper === "CHECKEDOUT" || upper === "COMPLETED") return "COMPLETED";
  if (upper === "TRANSFERRED") return "TRANSFERRED";
  return "ACTIVE";
}

type OccupancyFilters = {
  miniHouseId?: string;
  roomId?: string;
  residentId?: string;
  status?: string;
  search?: string;
};

type AuthFetch = (url: string, init?: RequestInit) => Promise<Response>;

type OccupancyListRow = Pick<OccupancyRecord, "id" | "roomId" | "miniHouseId" | "residentId" | "checkInDate" | "isRepresentative"> & {
  roomCode: string | null;
  miniHouseName: string | null;
  residentName: string | null;
  residentPhone: string | null;
  residentIdentityNo: string | null;
  checkOutDate: string | null;
  tempResidenceNote: string | null;
  status: string;
};

/** Authenticated list used by the owner overview, where a failed request is distinct from an empty list. */
export async function listOccupancies(authFetch: AuthFetch, filters?: OccupancyFilters): Promise<OccupancyRecord[]> {
  const params = new URLSearchParams();
  for (const [name, value] of Object.entries(filters ?? {})) {
    if (value) params.set(name, value);
  }
  const query = params.toString();
  const response = await authFetch(`${GATEWAY_API_URL}/occupancies${query ? `?${query}` : ""}`, {
    headers: { Accept: "application/json" },
  });
  if (!response.ok) throw new Error(`Máy chủ trả về lỗi HTTP ${response.status}`);
  const envelope = await response.json();
  if (envelope?.success === false || !Array.isArray(envelope?.data)) {
    throw new Error(envelope?.message || "Không thể tải danh sách lưu trú.");
  }
  return envelope.data.map((row: OccupancyListRow) => ({
    ...row,
    roomCode: row.roomCode ?? "",
    miniHouseName: row.miniHouseName ?? "",
    residentName: row.residentName ?? "",
    residentPhone: row.residentPhone ?? "",
    residentIdentityNo: row.residentIdentityNo ?? undefined,
    checkOutDate: row.checkOutDate ?? undefined,
    tempResidenceNote: row.tempResidenceNote ?? undefined,
    isRepresentative: !!row.isRepresentative,
    status: mapStatus(row.status),
  }));
}

export async function fetchOccupancies(filters?: OccupancyFilters): Promise<OccupancyRecord[]> {
  try {
    const rows = await listOccupancies((url) => fetch(url, { headers: getAuthHeaders(), credentials: "omit" }), filters);
    // Preserve the fallback labels used by the existing occupancy-management page.
    return rows.map((row) => ({
      ...row,
      roomCode: row.roomCode || (row.roomId ? `Phòng ${row.roomId.slice(-3)}` : "P.101"),
      miniHouseName: row.miniHouseName || "Nhà trọ Ninh Kiều",
      residentName: row.residentName || "Cư dân SmartLiving",
      residentPhone: row.residentPhone || "0900000000",
    }));
  } catch (err) {
    console.warn("fetchOccupancies fallback due to:", err);
    return [];
  }
}

export async function assignOccupancy(payload: AssignOccupancyPayload): Promise<OccupancyRecord> {
  const res = await fetch(`${GATEWAY_API_URL}/occupancies/assign`, {
    method: "POST",
    headers: getAuthHeaders(),
    body: JSON.stringify(payload),
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope?.message || "Không thể phân phòng lưu trú.");
  }
  const o = envelope.data;
  return {
    id: o.id,
    roomId: o.roomId,
    roomCode: o.roomCode,
    miniHouseId: o.miniHouseId,
    miniHouseName: o.miniHouseName,
    residentId: o.residentId,
    residentName: o.residentName,
    residentPhone: o.residentPhone,
    residentIdentityNo: o.residentIdentityNo,
    checkInDate: o.checkInDate,
    checkOutDate: o.checkOutDate,
    isRepresentative: !!o.isRepresentative,
    tempResidenceNote: o.tempResidenceNote,
    status: mapStatus(o.status),
  };
}

export async function checkInOccupancy(id: string, payload?: CheckInPayload): Promise<OccupancyRecord> {
  const res = await fetch(`${GATEWAY_API_URL}/occupancies/${id}/check-in`, {
    method: "POST",
    headers: getAuthHeaders(),
    body: JSON.stringify(payload || {}),
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope?.message || "Không thể thực hiện thủ tục nhận phòng.");
  }
  const o = envelope.data;
  return {
    id: o.id,
    roomId: o.roomId,
    roomCode: o.roomCode,
    miniHouseId: o.miniHouseId,
    miniHouseName: o.miniHouseName,
    residentId: o.residentId,
    residentName: o.residentName,
    residentPhone: o.residentPhone,
    residentIdentityNo: o.residentIdentityNo,
    checkInDate: o.checkInDate,
    checkOutDate: o.checkOutDate,
    isRepresentative: !!o.isRepresentative,
    tempResidenceNote: o.tempResidenceNote,
    status: mapStatus(o.status),
  };
}

export async function checkOutOccupancy(id: string, payload?: CheckOutPayload): Promise<OccupancyRecord> {
  const res = await fetch(`${GATEWAY_API_URL}/occupancies/${id}/check-out`, {
    method: "POST",
    headers: getAuthHeaders(),
    body: JSON.stringify(payload || {}),
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope?.message || "Không thể thực hiện thủ tục trả phòng.");
  }
  const o = envelope.data;
  return {
    id: o.id,
    roomId: o.roomId,
    roomCode: o.roomCode,
    miniHouseId: o.miniHouseId,
    miniHouseName: o.miniHouseName,
    residentId: o.residentId,
    residentName: o.residentName,
    residentPhone: o.residentPhone,
    residentIdentityNo: o.residentIdentityNo,
    checkInDate: o.checkInDate,
    checkOutDate: o.checkOutDate,
    isRepresentative: !!o.isRepresentative,
    tempResidenceNote: o.tempResidenceNote,
    status: mapStatus(o.status),
  };
}

export async function transferOccupancy(id: string, payload: TransferPayload): Promise<OccupancyRecord> {
  const res = await fetch(`${GATEWAY_API_URL}/occupancies/${id}/transfer`, {
    method: "POST",
    headers: getAuthHeaders(),
    body: JSON.stringify(payload),
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope?.message || "Không thể thực hiện thủ tục chuyển phòng.");
  }
  const o = envelope.data;
  return {
    id: o.id,
    roomId: o.roomId,
    roomCode: o.roomCode,
    miniHouseId: o.miniHouseId,
    miniHouseName: o.miniHouseName,
    residentId: o.residentId,
    residentName: o.residentName,
    residentPhone: o.residentPhone,
    residentIdentityNo: o.residentIdentityNo,
    checkInDate: o.checkInDate,
    checkOutDate: o.checkOutDate,
    isRepresentative: !!o.isRepresentative,
    tempResidenceNote: o.tempResidenceNote,
    status: mapStatus(o.status),
  };
}

export async function setRepresentative(id: string, isRepresentative: boolean): Promise<OccupancyRecord> {
  const res = await fetch(`${GATEWAY_API_URL}/occupancies/${id}/representative`, {
    method: "POST",
    headers: getAuthHeaders(),
    body: JSON.stringify({ isRepresentative }),
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope?.message || "Không thể thay đổi người đại diện phòng.");
  }
  const o = envelope.data;
  return {
    id: o.id,
    roomId: o.roomId,
    roomCode: o.roomCode,
    miniHouseId: o.miniHouseId,
    miniHouseName: o.miniHouseName,
    residentId: o.residentId,
    residentName: o.residentName,
    residentPhone: o.residentPhone,
    residentIdentityNo: o.residentIdentityNo,
    checkInDate: o.checkInDate,
    checkOutDate: o.checkOutDate,
    isRepresentative: !!o.isRepresentative,
    tempResidenceNote: o.tempResidenceNote,
    status: mapStatus(o.status),
  };
}

export async function cancelOccupancy(id: string): Promise<void> {
  const res = await fetch(`${GATEWAY_API_URL}/occupancies/${id}`, {
    method: "DELETE",
    headers: getAuthHeaders(),
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope?.message || "Không thể hủy phân phòng lưu trú.");
  }
}
