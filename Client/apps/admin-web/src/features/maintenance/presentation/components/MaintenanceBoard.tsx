import type { RequestStatus, RequestSummary } from "../../domain/entities/maintenance";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { PriorityBadge } from "./ui";
import { t } from "../../../../shared/i18n/language";

const lanes: { title: string; statuses: RequestStatus[]; color: string; dot: string }[] = [
  { title: t("Mới tiếp nhận"), statuses: ["Pending"], color: "border-sky-200 bg-sky-50", dot: "bg-sky-500" },
  { title: t("Đang xử lý"), statuses: ["Assigned", "Accepted", "InProgress"], color: "border-amber-200 bg-amber-50", dot: "bg-amber-500" },
  { title: t("Đã hoàn thành"), statuses: ["Completed", "Closed"], color: "border-emerald-200 bg-emerald-50", dot: "bg-emerald-500" },
];

function Lane({ lane, requests, onOpen }: { lane: typeof lanes[number]; requests: RequestSummary[]; onOpen: (id: string) => void }) {
  const page = usePagination(requests, 10);
  return <section className={`min-w-0 rounded-2xl border p-3 ${lane.color}`}>
    <h2 className="mb-3 flex items-center gap-2 p-1 text-sm font-bold">
      <span aria-hidden="true" className={`h-2 w-2 rounded-full ${lane.dot}`} />
      {lane.title}<span className="ml-auto text-slate-600">{requests.length}</span>
    </h2>
    {requests.length === 0 && <p className="rounded-xl border border-dashed border-slate-300 p-4 text-sm text-slate-600">{t("Chưa có yêu cầu.")}</p>}
    <ul className="space-y-2">{page.items.map(request => <li key={request.id}>
      <button type="button" onClick={() => onOpen(request.id)} className="w-full space-y-2 rounded-xl border border-slate-200 bg-white p-4 text-left hover:border-brand-400 focus-visible:outline-brand-600">
        <span className="block text-xs text-slate-500">{request.requestNo} {t("· Phòng")} {request.roomCode}</span>
        <strong className="block break-words text-sm">{request.title}</strong>
        <span className="flex flex-wrap items-center justify-between gap-2 text-xs text-slate-600"><span>{request.technicianName || request.miniHouseName}</span><PriorityBadge priority={request.priority} /></span>
      </button>
    </li>)}</ul>
    <Pagination state={page} unit={t("yêu cầu")} />
  </section>;
}

export function MaintenanceBoard({ requests, onOpen }: { requests: RequestSummary[]; onOpen: (id: string) => void }) {
  return <div className="grid items-start gap-4 lg:grid-cols-3">
    {lanes.map(lane => <Lane key={lane.title} lane={lane} requests={requests.filter(request => lane.statuses.includes(request.status))} onOpen={onOpen} />)}
  </div>;
}
