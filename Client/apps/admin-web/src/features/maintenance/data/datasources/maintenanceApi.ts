// FE-10 … FE-13 Maintenance — HTTP data source. Every call goes through the API Gateway with the bearer token
// supplied by `authFetch` (useAuth), which also refreshes an expired token.

import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import {
  MaintenanceApiError,
  type AssessmentForm,
  type Availability,
  type CompleteForm,
  type CostShareForm,
  type HistoryFilter,
  type HistoryItem,
  type JoinedTeam,
  type MyTechnicianInvitation,
  type MyTechnicianProfile,
  type Priority,
  type QuoteForm,
  type ReportableRoom,
  type RequestDetail,
  type RequestForm,
  type RequestStatus,
  type RequestSummary,
  type TaskDetail,
  type TaskProgress,
  type TaskSummary,
  type MyBusyTime,
  type TechnicianBusySlot,
  type TechnicianOption,
} from "../../domain/entities/maintenance";
import { t } from "../../../../shared/i18n/language";

export type AuthFetch = (input: string, init?: RequestInit) => Promise<Response>;

/** Body of UC-52/53: quote requirement and cost limit are settings of the assignment. */
export interface AssignBody {
  technicianId: string;
  scheduledAt?: string;
  note?: string;
  quoteRequired?: boolean;
  costLimit?: number | null;
}

type Query = Record<string, string | undefined | null>;

function withQuery(path: string, query?: Query): string {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query ?? {})) {
    if (value !== undefined && value !== null && value !== "") params.set(key, value);
  }
  const text = params.toString();
  return `${GATEWAY_API_URL}${path}${text ? `?${text}` : ""}`;
}

async function send<T>(authFetch: AuthFetch, url: string, init: RequestInit = {}): Promise<T> {
  let response: Response;
  try {
    response = await authFetch(url, init);
  } catch {
    throw new MaintenanceApiError(0, "NETWORK", t("Không kết nối được máy chủ SmartLiving."));
  }
  const payload = (await response.json().catch(() => null)) as
    | { data?: T; code?: string; message?: string; field?: string | null; errors?: Record<string, string[]> }
    | null;
  if (!response.ok) {
    // ASP.NET model-binding errors come back as ProblemDetails ({ errors: { Field: [...] } }).
    const bindingField = payload?.errors ? Object.keys(payload.errors)[0] : undefined;
    throw new MaintenanceApiError(
      response.status,
      payload?.code ?? (bindingField ? "MSG03" : `HTTP_${response.status}`),
      payload?.message ?? (bindingField ? payload!.errors![bindingField][0] : `HTTP ${response.status}`),
      payload?.field ?? (bindingField ? bindingField.charAt(0).toLowerCase() + bindingField.slice(1) : null),
    );
  }
  return payload?.data as T;
}

function json(method: string, body: unknown): RequestInit {
  return { method, headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) };
}

type FormFields = Record<string, string | number | string[] | undefined | null>;

/** Multipart body; array values become repeated fields (e.g. `removeAttachmentIds`). */
function form(fields: FormFields, images: File[], method = "POST"): RequestInit {
  const data = new FormData();
  for (const [key, value] of Object.entries(fields)) {
    for (const item of Array.isArray(value) ? value : [value]) {
      if (item !== undefined && item !== null && item !== "") data.append(key, String(item));
    }
  }
  for (const image of images) data.append("images", image, image.name);
  return { method, body: data };
}

/** Private image of a request as a Blob (the bearer token cannot be sent by a plain `<img src>`). */
async function sendForBlob(authFetch: AuthFetch, url: string): Promise<Blob> {
  let response: Response;
  try {
    response = await authFetch(url);
  } catch {
    throw new MaintenanceApiError(0, "NETWORK", "Cannot reach the SmartLiving server.");
  }
  if (!response.ok) {
    const payload = (await response.json().catch(() => null)) as { code?: string; message?: string } | null;
    throw new MaintenanceApiError(response.status, payload?.code ?? `HTTP_${response.status}`, payload?.message ?? `HTTP ${response.status}`);
  }
  return response.blob();
}

/** Typed client of the maintenance endpoints (API-053 … API-072) plus the technician calls the screens need. */
export function createMaintenanceApi(authFetch: AuthFetch) {
  const get = <T,>(path: string, query?: Query) => send<T>(authFetch, withQuery(path, query));
  const post = <T,>(path: string, body: unknown = {}) => send<T>(authFetch, withQuery(path), json("POST", body));
  const put = <T,>(path: string, body: unknown) => send<T>(authFetch, withQuery(path), json("PUT", body));
  const postForm = <T,>(path: string, fields: FormFields, images: File[]) =>
    send<T>(authFetch, withQuery(path), form(fields, images));

  return {
    // FE-10 requests
    reportableRooms: () => get<ReportableRoom[]>("/maintenance/requests/rooms"),
    listRequests: (query: { status?: RequestStatus | ""; priority?: Priority | "" } = {}) =>
      get<RequestSummary[]>("/maintenance/requests", query),
    getRequest: (id: string) => get<RequestDetail>(`/maintenance/requests/${id}`),
    attachmentBlob: (requestId: string, attachmentId: string) =>
      sendForBlob(authFetch, withQuery(`/maintenance/requests/${requestId}/attachments/${attachmentId}`)),
    createRequest: (input: RequestForm, images: File[]) =>
      postForm<RequestDetail>("/maintenance/requests", {
        roomId: input.roomId,
        category: input.category,
        title: input.title,
        description: input.description,
        priority: input.priority,
        preferredTime: input.preferredTime,
      }, images),
    updateRequest: (id: string, input: RequestForm, images: File[]) =>
      send<RequestDetail>(authFetch, withQuery(`/maintenance/requests/${id}`), form({
        category: input.category,
        title: input.title,
        description: input.description,
        priority: input.priority,
        preferredTime: input.preferredTime,
        removeAttachmentIds: input.removeAttachmentIds,
      }, images, "PUT")),
    /** FE-11 the owner turns a pending request down (a reason is required, the resident sees it). */
    rejectRequest: (id: string, reason: string) => post<RequestDetail>(`/maintenance/requests/${id}/reject`, { reason }),
    /** FE-11 the owner corrects the priority while the request is open; lowering it needs a reason. */
    changePriority: (id: string, priority: Priority, reason?: string) =>
      post<RequestDetail>(`/maintenance/requests/${id}/priority`, { priority, reason: reason || null }),
    cancelRequest: (id: string, reason?: string) =>
      post<RequestDetail>(`/maintenance/requests/${id}/cancel`, { reason: reason || null }),

    // FE-11 assignment
    availableTechnicians: (specialty?: string) => get<TechnicianOption[]>("/technicians/available", { specialty }),
    technicianBusySlots: (technicianId: string, from: Date, to: Date) =>
      get<TechnicianBusySlot[]>(`/maintenance/technicians/${technicianId}/busy-slots`, { from: from.toISOString(), to: to.toISOString() }),
    assign: (requestId: string, body: AssignBody) =>
      post<RequestDetail>(`/maintenance/requests/${requestId}/assign`, {
        technicianId: body.technicianId,
        scheduledAt: body.scheduledAt || null,
        note: body.note || null,
        quoteRequired: !!body.quoteRequired,
        costLimit: body.costLimit ?? null,
      }),
    reassign: (assignmentId: string, body: AssignBody & { reason?: string }) =>
      post<RequestDetail>(`/maintenance/assignments/${assignmentId}/reassign`, {
        technicianId: body.technicianId,
        scheduledAt: body.scheduledAt || null,
        note: body.note || null,
        reason: body.reason || null,
        quoteRequired: !!body.quoteRequired,
        costLimit: body.costLimit ?? null,
      }),
    /** UC-52/53 extension: the owner approves or rejects the technician's quote (a reason is required to reject). */
    decideQuote: (quoteId: string, decision: "Approve" | "Reject", note?: string, share?: CostShareForm) =>
      post<RequestDetail>(`/maintenance/quotes/${quoteId}/decision`, {
        decision,
        note: note || null,
        costParty: share?.costParty ?? null,
        residentShare: share?.residentShare ?? null,
        proceedNow: !!share?.proceedNow,
      }),
    /** BR-38 the resident agrees or disagrees to pay their part of an approved quote (the amount they saw is checked). */
    answerQuoteShare: (quoteId: string, agree: boolean, residentShare: number | null, note?: string) =>
      post<RequestDetail>(`/maintenance/quotes/${quoteId}/resident-response`, {
        decision: agree ? "Agree" : "Disagree",
        note: note || null,
        residentShare,
      }),
    /** BR-38 the owner revises the split once after a refusal, or lets the repair go ahead. */
    resolveQuoteShare: (quoteId: string, action: "Revise" | "Proceed", share?: CostShareForm, note?: string) =>
      post<RequestDetail>(`/maintenance/quotes/${quoteId}/cost-share`, {
        action,
        costParty: share?.costParty ?? null,
        residentShare: share?.residentShare ?? null,
        note: note || null,
      }),
    rescheduleAssignment: (assignmentId: string, scheduledAt: string) =>
      post<RequestDetail>(`/maintenance/assignments/${assignmentId}/reschedule`, { scheduledAt }),
    cancelAssignment: (assignmentId: string, reason?: string) =>
      post<RequestDetail>(`/maintenance/assignments/${assignmentId}/cancel`, { reason: reason || null }),

    // FE-12 technician tasks
    myTasks: (query: { status?: TaskProgress | ""; priority?: Priority | "" } = {}) =>
      get<TaskSummary[]>("/maintenance/tasks/mine", query),
    getTask: (id: string) => get<TaskDetail>(`/maintenance/tasks/${id}`),
    submitQuote: (id: string, input: QuoteForm) =>
      post<TaskDetail>(`/maintenance/tasks/${id}/quote`, {
        materialCost: input.materialCost ?? null,
        laborCost: input.laborCost ?? null,
        note: input.note,
      }),
    acceptTask: (id: string, durationMinutes: number) => post<TaskDetail>(`/maintenance/tasks/${id}/accept`, { durationMinutes }),
    recordProgress: (id: string, note: string, images: File[]) =>
      postForm<TaskDetail>(`/maintenance/tasks/${id}/progress`, { note }, images),
    completeTask: (id: string, input: CompleteForm, images: File[]) =>
      postForm<TaskDetail>(`/maintenance/tasks/${id}/complete`, { ...input }, images),
    myBusyTimes: () => get<MyBusyTime[]>("/maintenance/technicians/me/busy-times"),
    addBusyTime: (start: Date, end: Date, note: string) =>
      post<MyBusyTime>("/maintenance/technicians/me/busy-times", { start: start.toISOString(), end: end.toISOString(), note: note || null }),
    removeBusyTime: (id: string) =>
      send<null>(authFetch, withQuery(`/maintenance/technicians/me/busy-times/${id}`), { method: "DELETE" }),
    myProfile: () => get<MyTechnicianProfile>("/technicians/me"),
    setMyAvailability: (availability: Availability) =>
      put<MyTechnicianProfile>("/technicians/me/availability", { availability }),
    myInvitations: () => get<MyTechnicianInvitation[]>("/technician-invitations/mine"),
    /** `details` is needed only while the account has no phone or specialty yet. */
    acceptMyInvitation: (id: string, details?: { phone: string; specialty: string }) =>
      post<JoinedTeam>(`/technician-invitations/${id}/accept`, details ? { ...details } : undefined),
    declineMyInvitation: (id: string) => post<null>(`/technician-invitations/${id}/decline`),

    // FE-13 history
    history: (filter: HistoryFilter = {}) => get<HistoryItem[]>("/maintenance/history", { ...filter }),
    historyRecord: (id: string) => get<RequestDetail>(`/maintenance/history/${id}`),
    roomHistory: (roomId: string, category?: string) =>
      get<HistoryItem[]>(`/rooms/${roomId}/maintenance-history`, { category }),
    myHistory: () => get<HistoryItem[]>("/maintenance/history/mine"),
    settleShare: (id: string, outcome: "Collected" | "Waived", note?: string) =>
      post<RequestDetail>(`/maintenance/history/${id}/resident-share`, { outcome, note: note || null }),
    assess: (id: string, input: AssessmentForm) =>
      post<RequestDetail>(`/maintenance/history/${id}/assessment`, {
        costParty: input.costParty,
        materialCost: input.materialCost ?? null,
        laborCost: input.laborCost ?? null,
        residentShare: input.residentShare ?? null,
        note: input.note || null,
      }),
    /** BR-38 the resident confirms or disputes a cost assessed above what they agreed. */
    answerAssessment: (id: string, agree: boolean, residentShare: number, note?: string) =>
      post<RequestDetail>(`/maintenance/history/${id}/assessment/resident-response`, {
        decision: agree ? "Agree" : "Disagree",
        note: note || null,
        residentShare,
      }),
    /** BR-38 the owner closes without the resident's agreement (after a dispute or 1 day); nothing is billed automatically. */
    closeUnagreed: (id: string, note?: string) =>
      post<RequestDetail>(`/maintenance/history/${id}/assessment/close`, { note: note || null }),
    technicians: () => get<TechnicianOption[]>("/technicians"),
  };
}

export type MaintenanceApi = ReturnType<typeof createMaintenanceApi>;
