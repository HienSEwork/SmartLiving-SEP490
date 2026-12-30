import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type {
  ActivateContractPayload,
  ContractHistoryItem,
  ContractResidentOption,
  ContractRoomOption,
  ContractStatus,
  CreateContractPayload,
  HolderChange,
  RenewContractPayload,
  RentalContractItem,
} from "../../domain/entities/contract";
import { t } from "../../../../shared/i18n/language";

// FE-22 calls through the API Gateway with the owner's token. Errors carry the Core API message.

const OFFLINE = t("Không thể kết nối máy chủ SmartLiving. Vui lòng thử lại sau."); // MSG15

async function request<T>(path: string, token: string, init?: RequestInit): Promise<T> {
  let res: Response;
  try {
    res = await fetch(`${GATEWAY_API_URL}${path}`, {
      ...init,
      headers: { Accept: "application/json", Authorization: `Bearer ${token}`, ...(init?.body ? { "Content-Type": "application/json" } : {}) },
    });
  } catch {
    throw new Error(OFFLINE);
  }
  const envelope = await res.json().catch(() => null);
  if (!res.ok || !envelope?.success) {
    throw new Error(envelope?.message ?? OFFLINE);
  }
  return envelope.data as T;
}

type ContractDto = Omit<RentalContractItem, "status" | "miniHouseName" | "roomCode" | "residentName"> & {
  status: string;
  miniHouseName: string | null;
  roomCode: string | null;
  residentName: string | null;
};

const toItem = (c: ContractDto): RentalContractItem => ({
  ...c,
  miniHouseName: c.miniHouseName ?? "",
  roomCode: c.roomCode ?? "",
  residentName: c.residentName ?? "",
  monthlyRent: Number(c.monthlyRent),
  depositAmount: Number(c.depositAmount),
  status: c.status.toUpperCase() as ContractStatus,
});

const post = (body: unknown): RequestInit => ({ method: "POST", body: JSON.stringify(body) });

export interface ContractFilters {
  status?: string;
  search?: string;
}

/** Contracts of the signed-in owner's Mini-Houses. */
export async function fetchContracts(token: string, filters: ContractFilters = {}): Promise<RentalContractItem[]> {
  const qs = new URLSearchParams();
  if (filters.status) qs.set("status", filters.status);
  if (filters.search?.trim()) qs.set("search", filters.search.trim());
  const query = qs.toString();
  return (await request<ContractDto[]>(`/contracts${query ? `?${query}` : ""}`, token)).map(toItem);
}

export const contractApi = {
  get: async (token: string, id: string) => toItem(await request<ContractDto>(`/contracts/${id}`, token)),
  history: (token: string, id: string) => request<ContractHistoryItem[]>(`/contracts/${id}/history`, token),
  create: async (token: string, payload: CreateContractPayload) => toItem(await request<ContractDto>("/contracts", token, post(payload))),
  activate: async (token: string, id: string, payload: ActivateContractPayload) =>
    toItem(await request<ContractDto>(`/contracts/${id}/activate`, token, post(payload))),
  renew: async (token: string, id: string, payload: RenewContractPayload) =>
    toItem(await request<ContractDto>(`/contracts/${id}/renew`, token, post(payload))),
  terminate: async (token: string, id: string, reason: string,
    settlement?: { depositRefunded: number; depositDeducted: number; settlementNote?: string }) =>
    toItem(await request<ContractDto>(`/contracts/${id}/terminate`, token, post({ reason, ...settlement }))),
  previewHolderChange: (token: string, id: string) => request<HolderChange>(`/contracts/${id}/holder-change`, token),
  changeHolder: async (token: string, id: string, residentId: string, reason: string) =>
    toItem(await request<ContractDto>(`/contracts/${id}/holder-change`, token, post({ residentId, reason }))),

  /** Rooms of the owner that can take a tenancy (in use, not under repair), labelled with their Mini-House. */
  async roomOptions(token: string): Promise<ContractRoomOption[]> {
    const [houses, rooms] = await Promise.all([
      request<{ id: string; name: string }[]>("/rooms/houses", token),
      request<{ id: string; miniHouseId: string; roomCode: string; monthlyPrice: number; status: string }[]>("/rooms", token),
    ]);
    const names = new Map(houses.map((h) => [h.id, h.name]));
    return rooms
      .filter((r) => r.status !== "Inactive" && r.status !== "Maintenance")
      .map((r) => ({ ...r, monthlyPrice: Number(r.monthlyPrice), miniHouseName: names.get(r.miniHouseId) ?? "" }))
      .sort((a, b) => a.miniHouseName.localeCompare(b.miniHouseName, "vi") || a.roomCode.localeCompare(b.roomCode, "vi"));
  },

  async residentOptions(token: string): Promise<ContractResidentOption[]> {
    const residents = await request<(ContractResidentOption & { status: string })[]>("/residents?status=Active", token);
    return residents
      .filter((r) => r.status === "Active")
      .map(({ id, fullName, phone, currentRoomId, currentRoomCode }) => ({ id, fullName, phone, currentRoomId, currentRoomCode }))
      .sort((a, b) => a.fullName.localeCompare(b.fullName, "vi"));
  },
};
