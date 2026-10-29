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

export async function fetchOccupancies(filters?: {
  miniHouseId?: string;
  roomId?: string;
  residentId?: string;
  status?: string;
  search?: string;
}): Promise<OccupancyRecord[]> {
  try {
    const params = new URLSearchParams();
    if (filters?.miniHouseId) params.append("miniHouseId", filters.miniHouseId);
    if (filters?.roomId) params.append("roomId", filters.roomId);
    if (filters?.residentId) params.append("residentId", filters.residentId);
    if (filters?.status) params.append("status", filters.status);
    if (filters?.search) params.append("search", filters.search);

    const qs = params.toString();
    const url = `${GATEWAY_API_URL}/occupancies${qs ? `?${qs}` : ""}`;

    const res = await fetch(url, {
      method: "GET",
      headers: getAuthHeaders(),
      credentials: "omit",
    });

    if (!res.ok) throw new Error(`Máy chủ trả về lỗi HTTP ${res.status}`);
    const data = await res.json();

    if (Array.isArray(data?.data)) {
      return data.data.map((o: any) => ({
        id: o.id,
        roomId: o.roomId,
        roomCode: o.roomCode || (o.roomId ? `Phòng ${o.roomId.slice(-3)}` : "P.101"),
        miniHouseId: o.miniHouseId,
        miniHouseName: o.miniHouseName || "Nhà trọ Hải Châu Đà Nẵng",
        residentId: o.residentId,
        residentName: o.residentName || "Cư dân SmartLiving",
        residentPhone: o.residentPhone || "0900000000",
        residentIdentityNo: o.residentIdentityNo,
        checkInDate: o.checkInDate,
        checkOutDate: o.checkOutDate,
        isRepresentative: !!o.isRepresentative,
        tempResidenceNote: o.tempResidenceNote,
        status: mapStatus(o.status),
      }));
    }
  } catch (err) {
    console.warn("fetchOccupancies fallback due to:", err);
  }
  return [];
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
