// FE-10 … FE-13 Maintenance — HTTP data source. Every call goes through the API Gateway with the bearer token
// supplied by `authFetch` (useAuth), which also refreshes an expired token.

import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import {
  MaintenanceApiError,
  type AssessmentForm,
  type Availability,
  type CompleteForm,
  type HistoryFilter,
  type HistoryItem,
  type Priority,
  type RequestDetail,
  type RequestForm,
  type RequestStatus,
  type RequestSummary,
  type TaskDetail,
  type TaskProgress,
  type TaskSummary,
  type TechnicianOption,
} from "../../domain/entities/maintenance";

export type AuthFetch = (input: string, init?: RequestInit) => Promise<Response>;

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
    throw new MaintenanceApiError(0, "NETWORK", "Không kết nối được máy chủ SmartLiving.");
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

function form(fields: Record<string, string | number | undefined | null>, images: File[]): RequestInit {
  const data = new FormData();
  for (const [key, value] of Object.entries(fields)) {
    if (value !== undefined && value !== null && value !== "") data.append(key, String(value));
  }
  for (const image of images) data.append("images", image, image.name);
  return { method: "POST", body: data };
}

/** Typed client of the maintenance endpoints (API-053 … API-072) plus the technician calls the screens need. */
export function createMaintenanceApi(authFetch: AuthFetch) {
  const get = <T,>(path: string, query?: Query) => send<T>(authFetch, withQuery(path, query));
  const post = <T,>(path: string, body: unknown = {}) => send<T>(authFetch, withQuery(path), json("POST", body));
  const put = <T,>(path: string, body: unknown) => send<T>(authFetch, withQuery(path), json("PUT", body));
  const postForm = <T,>(path: string, fields: Record<string, string | number | undefined | null>, images: File[]) =>
    send<T>(authFetch, withQuery(path), form(fields, images));

  return {
    // FE-10 requests
    listRequests: (query: { status?: RequestStatus | ""; priority?: Priority | "" } = {}) =>
      get<RequestSummary[]>("/maintenance/requests", query),
    getRequest: (id: string) => get<RequestDetail>(`/maintenance/requests/${id}`),
    createRequest: (input: RequestForm, images: File[]) =>
      postForm<RequestDetail>("/maintenance/requests", { ...input }, images),
    updateRequest: (id: string, input: RequestForm) =>
      put<RequestDetail>(`/maintenance/requests/${id}`, {
        category: input.category,
        title: input.title,
        description: input.description,
        priority: input.priority,
        preferredTime: input.preferredTime || null,
      }),
    cancelRequest: (id: string, reason?: string) =>
      post<RequestDetail>(`/maintenance/requests/${id}/cancel`, { reason: reason || null }),

    // FE-11 assignment
    board: (query: { miniHouseId?: string; priority?: Priority | ""; sortBy?: string; sortDirection?: string } = {}) =>
      get<RequestSummary[]>("/maintenance/board", query),
    availableTechnicians: (specialty?: string) => get<TechnicianOption[]>("/technicians/available", { specialty }),
    assign: (requestId: string, body: { technicianId: string; scheduledAt?: string; note?: string }) =>
      post<RequestDetail>(`/maintenance/requests/${requestId}/assign`, {
        technicianId: body.technicianId,
        scheduledAt: body.scheduledAt || null,
        note: body.note || null,
      }),
    reassign: (assignmentId: string, body: { technicianId: string; scheduledAt?: string; note?: string; reason?: string }) =>
      post<RequestDetail>(`/maintenance/assignments/${assignmentId}/reassign`, {
        technicianId: body.technicianId,
        scheduledAt: body.scheduledAt || null,
        note: body.note || null,
        reason: body.reason || null,
      }),
    cancelAssignment: (assignmentId: string, reason?: string) =>
      post<RequestDetail>(`/maintenance/assignments/${assignmentId}/cancel`, { reason: reason || null }),

    // FE-12 technician tasks
    myTasks: (query: { status?: TaskProgress | ""; priority?: Priority | "" } = {}) =>
      get<TaskSummary[]>("/maintenance/tasks/mine", query),
    getTask: (id: string) => get<TaskDetail>(`/maintenance/tasks/${id}`),
    acceptTask: (id: string) => post<TaskDetail>(`/maintenance/tasks/${id}/accept`),
    recordProgress: (id: string, note: string, images: File[]) =>
      postForm<TaskDetail>(`/maintenance/tasks/${id}/progress`, { note }, images),
    completeTask: (id: string, input: CompleteForm, images: File[]) =>
      postForm<TaskDetail>(`/maintenance/tasks/${id}/complete`, { ...input }, images),
    myProfile: () => get<TechnicianOption>("/technicians/me"),
    setMyAvailability: (availability: Availability) =>
      put<TechnicianOption>("/technicians/me/availability", { availability }),

    // FE-13 history
    history: (filter: HistoryFilter = {}) => get<HistoryItem[]>("/maintenance/history", { ...filter }),
    historyRecord: (id: string) => get<RequestDetail>(`/maintenance/history/${id}`),
    roomHistory: (roomId: string, category?: string) =>
      get<HistoryItem[]>(`/rooms/${roomId}/maintenance-history`, { category }),
    myHistory: () => get<HistoryItem[]>("/maintenance/history/mine"),
    assess: (id: string, input: AssessmentForm) =>
      post<RequestDetail>(`/maintenance/history/${id}/assessment`, {
        costParty: input.costParty,
        amount: input.amount ?? null,
        residentShare: input.residentShare ?? null,
        note: input.note || null,
      }),
    technicians: () => get<TechnicianOption[]>("/technicians"),
  };
}

export type MaintenanceApi = ReturnType<typeof createMaintenanceApi>;
