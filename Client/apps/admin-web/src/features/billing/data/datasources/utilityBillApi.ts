// FE-09 Utility Billing — HTTP data source for /api/v1/invoices and /api/v1/tariffs (through the API Gateway only).

import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import {
  MSG15,
  type GenerateBillsResult,
  type RoomCharge,
  type UtilityBill,
  type UtilityRate,
  type UtilityType,
} from "../../domain/entities/utilityBill";
import { t } from "../../../../shared/i18n/language";

/** `useAuth().authFetch`: adds the bearer token and refreshes it once on 401. */
export type AuthFetch = (input: string, init?: RequestInit) => Promise<Response>;

/** Error returned by the Core API; its message is already in Vietnamese. */
export class BillingApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly code: string,
    message: string,
    public readonly field: string | null = null,
  ) {
    super(message);
    this.name = "BillingApiError";
  }
}

const OFFLINE = t("Không kết nối được máy chủ SmartLiving. Vui lòng kiểm tra mạng và thử lại.");

type Payload<T> = { data: T; message: string | null; code?: string; field?: string | null; errors?: Record<string, string[]> };

async function call<T>(authFetch: AuthFetch, path: string, method = "GET", body?: unknown): Promise<T> {
  let response: Response;
  try {
    response = await authFetch(`${GATEWAY_API_URL}/${path}`, {
      method,
      headers: body === undefined ? { Accept: "application/json" } : { Accept: "application/json", "Content-Type": "application/json" },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new BillingApiError(0, "NETWORK", OFFLINE);
  }
  const payload = (await response.json().catch(() => null)) as Payload<T> | null;
  if (!response.ok) {
    if (response.status === 403) throw new BillingApiError(403, "MSG10", t("Bạn không có quyền thực hiện thao tác này."));
    if (payload?.errors) throw new BillingApiError(response.status, "MSG03", t("Dữ liệu không hợp lệ. Vui lòng kiểm tra lại."));
    if (response.status >= 500 || !payload?.code) throw new BillingApiError(response.status, "MSG15", MSG15);
    throw new BillingApiError(response.status, payload.code, payload.message ?? MSG15, payload.field ?? null);
  }
  return (payload as Payload<T>).data;
}

function query(params: Record<string, string | undefined>): string {
  const search = new URLSearchParams(Object.entries(params).filter((e): e is [string, string] => !!e[1]));
  const text = search.toString();
  return text ? `?${text}` : "";
}

export const utilityBillApi = {
  /** UC-41 / UC-42: charges of every room for a period (nothing is saved). */
  charges: (authFetch: AuthFetch, periodMonth: string, miniHouseId?: string) =>
    call<RoomCharge[]>(authFetch, `invoices/charges${query({ periodMonth, miniHouseId })}`),

  /** UC-43: the bill of one room. */
  generate: (authFetch: AuthFetch, roomId: string, periodMonth: string) =>
    call<UtilityBill>(authFetch, "invoices", "POST", { roomId, periodMonth }),

  /** UC-43 for every ready room of the period. */
  generateAll: (authFetch: AuthFetch, periodMonth: string, miniHouseId?: string) =>
    call<GenerateBillsResult>(authFetch, "invoices/batch", "POST", { periodMonth, miniHouseId: miniHouseId || null }),

  /** UC-44: bills in the caller's scope. */
  list: (authFetch: AuthFetch, filter: { periodMonth?: string; miniHouseId?: string; status?: string }) =>
    call<UtilityBill[]>(authFetch, `invoices${query({ periodMonth: filter.periodMonth, miniHouseId: filter.miniHouseId, status: filter.status })}`),

  get: (authFetch: AuthFetch, id: string) => call<UtilityBill>(authFetch, `invoices/${id}`),

  /** Cancels a wrong bill no monthly due charges yet; its readings are unlocked so the room can be billed again. */
  voidBill: (authFetch: AuthFetch, id: string, reason: string) =>
    call<UtilityBill>(authFetch, `invoices/${id}/void`, "POST", { reason: reason.trim() }),

  /** UC-39 / UC-40. */
  rates: (authFetch: AuthFetch) => call<UtilityRate[]>(authFetch, "tariffs"),

  setRate: (authFetch: AuthFetch, input: { miniHouseId: string; utilityType: UtilityType; unitPrice: number; effectiveFrom: string }) =>
    call<UtilityRate[]>(authFetch, "tariffs", "PUT", input),
};
