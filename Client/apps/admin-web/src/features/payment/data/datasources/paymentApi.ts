// FE-23 Monthly Payment Management — HTTP data source for /api/v1/dues and /api/v1/payments (through the API Gateway only).

import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import {
  MSG15,
  parseAmount,
  paymentErrorText,
  toAccountHolder,
  type Due,
  type DueDetail,
  type DuePreview,
  type DueFilter,
  type GenerateDuesResult,
  type PaymentAccount,
  type PaymentAccountInput,
  type PaymentFilter,
  type RemindResult,
  type ReportPaymentInput,
  type PaymentRecord,
  type RecordPaymentInput,
} from "../../domain/entities/payment";
import { t } from "../../../../shared/i18n/language";

/** `useAuth().authFetch`: adds the bearer token and refreshes it once on 401. */
export type AuthFetch = (input: string, init?: RequestInit) => Promise<Response>;

/** Error returned by the Core API (`code` follows the Report 3 message list: MSG02, MSG03, MSG10 …). */
export class PaymentApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly code: string,
    message: string,
    public readonly field: string | null = null,
  ) {
    super(message);
    this.name = "PaymentApiError";
  }
}

const OFFLINE = t("Không kết nối được máy chủ SmartLiving. Vui lòng kiểm tra mạng và thử lại.");

type Payload<T> = { data: T; message: string | null; code?: string; field?: string | null; errors?: Record<string, string[]> };

async function send(authFetch: AuthFetch, path: string, method: string, body?: unknown): Promise<Response> {
  const headers: Record<string, string> = { Accept: "application/json" };
  // FormData sets its own multipart boundary; JSON bodies need the header.
  if (body !== undefined && !(body instanceof FormData)) headers["Content-Type"] = "application/json";
  const content = body === undefined ? undefined : body instanceof FormData ? body : JSON.stringify(body);
  try {
    return await authFetch(`${GATEWAY_API_URL}/${path}`, { method, headers, body: content });
  } catch {
    throw new PaymentApiError(0, "NETWORK", OFFLINE);
  }
}

async function failure(response: Response): Promise<PaymentApiError> {
  const payload = (await response.json().catch(() => null)) as Payload<unknown> | null;
  if (response.status === 403) return new PaymentApiError(403, "MSG10", t("Bạn không có quyền thực hiện thao tác này."));
  if (response.status === 413) return new PaymentApiError(413, "MSG03", t("Biên lai quá lớn (tối đa 5 MB)."), "evidence");
  // ASP.NET rejects malformed input before the API code runs and answers with ProblemDetails ({ errors }).
  if (payload?.errors) return new PaymentApiError(response.status, "MSG03", t("Dữ liệu không hợp lệ. Vui lòng kiểm tra lại."));
  if (response.status >= 500 || !payload?.code) return new PaymentApiError(response.status, "MSG15", MSG15);
  const field = payload.field ?? null;
  return new PaymentApiError(response.status, payload.code, paymentErrorText(payload.code, field, payload.message ?? MSG15), field);
}

async function call<T>(authFetch: AuthFetch, path: string, method = "GET", body?: unknown): Promise<{ data: T; message: string | null }> {
  const response = await send(authFetch, path, method, body);
  if (!response.ok) throw await failure(response);
  const payload = (await response.json().catch(() => null)) as Payload<T> | null;
  return { data: payload?.data as T, message: payload?.message ?? null };
}

function query(params: Record<string, string>): string {
  const search = new URLSearchParams(Object.entries(params).filter(([, v]) => v));
  const text = search.toString();
  return text ? `?${text}` : "";
}

export const paymentApi = {
  /** UC-107 */
  listDues: (authFetch: AuthFetch, filter: DueFilter) =>
    call<Due[]>(authFetch, `dues${query({ period: filter.period, status: filter.status === "open" ? "" : filter.status, miniHouseId: filter.miniHouseId })}`),

  getDue: (authFetch: AuthFetch, id: string) => call<DueDetail>(authFetch, `dues/${id}`),

  /** UC-108 (owner) */
  recordPayment: (authFetch: AuthFetch, dueId: string, input: RecordPaymentInput) =>
    call<DueDetail>(authFetch, `dues/${dueId}/payments`, "POST", {
      amount: parseAmount(input.amount),
      method: input.method,
      referenceCode: input.method === "BankTransfer" ? input.referenceCode.trim() || null : null,
      paidAt: input.paidAt ? new Date(input.paidAt).toISOString() : null,
    }),

  /** UC-109 (owner) */
  confirmPayment: (authFetch: AuthFetch, paymentId: string) => call<DueDetail>(authFetch, `payments/${paymentId}/confirm`, "POST", {}),
  rejectPayment: (authFetch: AuthFetch, paymentId: string, reason: string) =>
    call<DueDetail>(authFetch, `payments/${paymentId}/reject`, "POST", { reason: reason.trim() }),

  /** UC-110 */
  listPayments: (authFetch: AuthFetch, filter: PaymentFilter) =>
    call<PaymentRecord[]>(authFetch, `payments${query({ period: filter.period, status: filter.status, miniHouseId: filter.miniHouseId })}`),

  /** Owner: dues of a period for every active contract (contracts that already have one are skipped). */
  generateDues: (authFetch: AuthFetch, period: string) => call<GenerateDuesResult>(authFetch, "dues/generate", "POST", { period }),

  /** Resident: reports a payment (full or partial, transfer or cash, optional receipt); pending until the owner confirms. */
  reportPayment: (authFetch: AuthFetch, due: Due, input: ReportPaymentInput) => {
    const form = new FormData();
    form.append("amount", String(input.option === "full" ? due.payableAmount : parseAmount(input.amount)));
    form.append("method", input.method);
    if (input.method === "BankTransfer" && input.referenceCode.trim()) form.append("referenceCode", input.referenceCode.trim());
    if (input.paidAt) form.append("paidAt", new Date(input.paidAt).toISOString());
    if (input.evidence) form.append("evidence", input.evidence, input.evidence.name);
    return call<DueDetail>(authFetch, `dues/${due.id}/payment-reports`, "POST", form);
  },

  /** Resident: withdraws a report the owner has not handled yet. */
  cancelReport: (authFetch: AuthFetch, paymentId: string) => call<DueDetail>(authFetch, `payments/${paymentId}`, "DELETE"),

  /** Owner: the receiving bank account of each Mini-House. */
  listAccounts: (authFetch: AuthFetch) => call<PaymentAccount[]>(authFetch, "payments/accounts"),

  updateAccount: (authFetch: AuthFetch, miniHouseId: string, input: PaymentAccountInput) =>
    call<PaymentAccount>(authFetch, `payments/accounts/${miniHouseId}`, "PUT", {
      bankName: input.bankName.trim(),
      accountNumber: input.accountNumber.replace(/[\s.-]/g, ""),
      accountHolder: toAccountHolder(input.accountHolder),
      note: input.note.trim() || null,
    }),

  /** Owner: what generating the dues of a period would do for each contract (nothing is saved). */
  previewDues: (authFetch: AuthFetch, period: string) => call<DuePreview[]>(authFetch, `dues/preview${query({ period })}`),

  /** Owner: removes a wrong due nobody has paid or reported yet. */
  deleteDue: (authFetch: AuthFetch, dueId: string, reason: string) =>
    call<null>(authFetch, `dues/${dueId}`, "DELETE", { reason: reason.trim() }),

  /** Owner: reminds the resident of one due (once per 24 hours) or every overdue resident at once. */
  remindDue: (authFetch: AuthFetch, dueId: string) => call<DueDetail>(authFetch, `dues/${dueId}/remind`, "POST", {}),
  remindOverdue: (authFetch: AuthFetch) => call<RemindResult>(authFetch, "dues/remind-overdue", "POST", {}),

  /** The receipt attached to a payment (owner of the house or the resident). */
  evidence: async (authFetch: AuthFetch, paymentId: string): Promise<Blob> => {
    const response = await send(authFetch, `payments/${paymentId}/evidence`, "GET");
    if (!response.ok) throw await failure(response);
    return response.blob();
  },
};
