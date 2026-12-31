import { MaintenanceBoard } from "../components/MaintenanceBoard";
import { useCallback, useEffect, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useAuth } from "../../../auth";
import {
  MSG01,
  PRIORITIES,
  PRIORITY_LABEL,
  priorityLevel,
  STATUS_LABEL,
  categoryLabel,
  describeError,
  type Priority,
  type Quote,
  type RequestDetail,
  type RequestStatus,
  type RequestSummary,
} from "../../domain/entities/maintenance";
import { AssignModal, AssessmentModal, CostShareModal, PriorityModal, ReasonModal, RescheduleModal } from "../components/modals";
import { RequestDetailDrawer, StatusNotice } from "../components/RequestDetailDrawer";
import { OwnerCostControls } from "../components/OwnerCostControls";
import {
  Button,
  Card,
  EmptyState,
  ErrorBanner,
  ICONS,
  Icon,
  Loading,
  PageBanner,
  PriorityBadge,
  StatusBadge,
  Tabs,
  Toast,
  formatDateTime,
  formatMoney,
  inputClass,
  useMaintenanceApi,
} from "../components/ui";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { t } from "../../../../shared/i18n/language";

type Tab = "progress" | "todo" | "charges" | "all";

type Todo = { label: string; tone: string; /** False while someone else has to act: listed last and not counted. */ mine: boolean };
/** What an open request waits for, most pressing first. */
const TODO = {
  disagreed: { label: t("Cư dân không đồng ý chi phí"), tone: "text-rose-600", mine: true },
  conflict: { label: t("Trùng lịch: đổi giờ hoặc giao lại"), tone: "text-rose-600", mine: true },
  quote: { label: t("Duyệt báo giá"), tone: "text-rose-600", mine: true },
  repairDate: { label: t("Cần hẹn ngày sửa"), tone: "text-rose-600", mine: true },
  assign: { label: t("Phân công kỹ thuật viên"), tone: "text-brand-700", mine: true },
  assess: { label: t("Đánh giá chi phí"), tone: "text-purple-700", mine: true },
  resident: { label: t("Chờ cư dân trả lời chi phí"), tone: "text-slate-500", mine: false },
} satisfies Record<string, Todo>;
const TODO_ORDER: Todo[] = Object.values(TODO);

function todoOf(r: RequestSummary): Todo | null {
  if (r.costConsent === "ResidentDisagreed") return TODO.disagreed;
  if (r.scheduleConflict) return TODO.conflict;
  if (r.hasPendingQuote) return TODO.quote;
  if (r.needsRepairDate) return TODO.repairDate;
  if (r.status === "Pending") return TODO.assign;
  if (r.costConsent === "WaitingResident") return TODO.resident;
  // Completed work waits for the cost assessment that closes the record (BR-37).
  return r.status === "Completed" && !r.costConsent ? TODO.assess : null;
}

/** FE-10 (owner view of requests) and FE-11 Maintenance Assignment Management (UC-50, UC-52 … UC-54). */
export function MaintenanceManagementPage() {
  const api = useMaintenanceApi();
  const { user } = useAuth();
  const isOwner = user?.role === "OWNER";

  const [tab, setTab] = useState<Tab>("progress");
  const [requests, setRequests] = useState<RequestSummary[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [toast, setToast] = useState<string | null>(null);

  // filters of the progress and to-do tabs
  const [miniHouseId, setMiniHouseId] = useState("");
  const [boardPriority, setBoardPriority] = useState<Priority | "">("");
  // list filters (API-054)
  const [status, setStatus] = useState<RequestStatus | "ALL">("ALL");
  const [search, setSearch] = useState("");

  const [detailId, setDetailId] = useState<string | null>(null);
  // `?request=<id>` (e.g. from a notification link) opens that request's detail directly.
  const [searchParams, setSearchParams] = useSearchParams();
  const linkedRequest = searchParams.get("request");
  useEffect(() => {
    if (linkedRequest) setDetailId(linkedRequest);
  }, [linkedRequest]);
  const closeDetail = () => {
    setDetailId(null);
    if (linkedRequest) setSearchParams({}, { replace: true });
  };
  const [reloadKey, setReloadKey] = useState(0);
  const [assignTarget, setAssignTarget] = useState<RequestSummary | null>(null);
  const [reassignTarget, setReassignTarget] = useState<RequestDetail | null>(null);
  const [rescheduleTarget, setRescheduleTarget] = useState<RequestDetail | null>(null);
  const [cancelTarget, setCancelTarget] = useState<RequestDetail | null>(null);
  const [assessTarget, setAssessTarget] = useState<RequestDetail | null>(null);
  const [rejectQuote, setRejectQuote] = useState<{ quote: Quote; detail: RequestDetail } | null>(null);
  const [decidingQuote, setDecidingQuote] = useState<string | null>(null);
  const [settleTarget, setSettleTarget] = useState<{ detail: RequestDetail; outcome: "Collected" | "Waived" } | null>(null);
  const [rejectTarget, setRejectTarget] = useState<RequestDetail | null>(null);
  const [priorityTarget, setPriorityTarget] = useState<RequestDetail | null>(null);
  // BR-38: who pays an approved quote, the owner's answer to a resident's refusal, closing without agreement.
  const [shareTarget, setShareTarget] = useState<{ quote: Quote; detail: RequestDetail; mode: "approve" } | null>(null);

  const loadAll = useCallback(() => {
    api.listRequests().then(setRequests).catch((e) => setError(describeError(e)));
  }, [api]);

  useEffect(loadAll, [loadAll]);

  /** After any change: refresh the list and the open detail panel. */
  const done = (message: string) => {
    setToast(message);
    loadAll();
    setReloadKey((k) => k + 1);
  };

  const miniHouses = useMemo(() => {
    const map = new Map<string, string>();
    requests?.forEach((r) => map.set(r.miniHouseId, r.miniHouseName));
    return [...map.entries()];
  }, [requests]);

  const inScope = useMemo(
    () => requests && requests.filter((r) => (!miniHouseId || r.miniHouseId === miniHouseId) && (!boardPriority || priorityLevel(r.priority) === boardPriority)),
    [requests, miniHouseId, boardPriority],
  );
  // Same kind of work together, then by priority, then the one that has waited longest.
  const todoQueue = useMemo(
    () => inScope && inScope.flatMap((r) => { const todo = todoOf(r); return todo ? [{ r, rank: TODO_ORDER.indexOf(todo) }] : []; })
      .sort((a, b) => a.rank - b.rank || PRIORITIES.indexOf(priorityLevel(a.r.priority)) - PRIORITIES.indexOf(priorityLevel(b.r.priority)) || a.r.updatedAt.localeCompare(b.r.updatedAt))
      .map((x) => x.r),
    [inScope],
  );
  const todoCount = useMemo(() => requests?.filter((r) => todoOf(r)?.mine).length, [requests]);
  // Resident shares the owner still has to collect (or waive), oldest first.
  const chargeQueue = useMemo(
    () => requests && requests.filter((r) => r.residentShareDue != null).sort((a, b) => a.updatedAt.localeCompare(b.updatedAt)),
    [requests],
  );

  const filtered = useMemo(() => {
    const term = search.trim().toLowerCase();
    return (requests ?? []).filter(
      (r) =>
        (status === "ALL" || r.status === status) &&
        (!term || [r.requestNo, r.roomCode, r.title, r.residentName, r.technicianName ?? ""].some((v) => v.toLowerCase().includes(term))),
    );
  }, [requests, status, search]);

  const rows = tab === "todo" ? todoQueue : tab === "charges" ? chargeQueue : requests && filtered;
  const rowPage = usePagination(rows ?? [], 15);

  return (
    <div className="space-y-6">
      <PageBanner
        eyebrow={t("Vận hành & kỹ thuật")}
        title={t("Yêu cầu bảo trì")}
        description={t("Theo dõi tiến độ sửa chữa và phân công kỹ thuật viên theo nhà trọ.")}
        actions={
          <>
            <Link to="/maintenance/history" className="inline-flex items-center gap-2 rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-xs font-bold text-slate-900 hover:bg-slate-50">
              <Icon path={ICONS.history} className="h-4 w-4 text-brand-700" /> {t("Lịch sử bảo trì")}
            </Link>
            <Link to="/technicians" className="inline-flex items-center gap-2 rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-xs font-bold text-slate-900 hover:bg-slate-50">
              <Icon path={ICONS.users} className="h-4 w-4 text-brand-700" /> {t("Kỹ thuật viên")}
            </Link>
          </>
        }
      />

      <ErrorBanner message={error} onClose={() => setError(null)} />

      <Card className="flex flex-col gap-3 p-4">
        <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
          <Tabs<Tab>
            value={tab}
            onChange={setTab}
            items={[
              { value: "progress", label: t("Tiến độ") },
              { value: "todo", label: t("Cần xử lý"), count: todoCount },
              { value: "charges", label: t("Phí chờ thu"), count: chargeQueue?.length },
              { value: "all", label: t("Tất cả"), count: requests?.length },
            ]}
          />
          <Button variant="secondary" size="sm" onClick={loadAll}>
            <Icon path={ICONS.refresh} className="h-3.5 w-3.5" /> {t("Tải lại")}
          </Button>
        </div>

        {tab === "todo" || tab === "progress" ? (
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
            <label className="text-[11px] font-bold text-slate-500">{t("Nhà trọ")}
              <select className={inputClass} value={miniHouseId} onChange={(e) => setMiniHouseId(e.target.value)}>
                <option value="">{t("Tất cả nhà trọ")}</option>
                {miniHouses.map(([id, name]) => <option key={id} value={id}>{name}</option>)}
              </select>
            </label>
            <label className="text-[11px] font-bold text-slate-500">{t("Mức ưu tiên")}
              <select className={inputClass} value={boardPriority} onChange={(e) => setBoardPriority(e.target.value as Priority | "")}>
                <option value="">{t("Tất cả")}</option>
                {PRIORITIES.map((p) => <option key={p} value={p}>{PRIORITY_LABEL[p]}</option>)}
              </select>
            </label>
          </div>
        ) : tab === "all" && (
          // One status dropdown instead of eight pills, which wrapped onto three lines.
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-[16rem_minmax(0,1fr)]">
            <label className="text-[11px] font-bold text-slate-500">{t("Trạng thái")}
              <select className={inputClass} value={status} onChange={(e) => setStatus(e.target.value as RequestStatus | "ALL")}>
                <option value="ALL">{t("Tất cả")} ({requests?.length ?? 0})</option>
                {(["Pending", "Assigned", "Accepted", "InProgress", "Completed", "Closed", "Rejected", "Cancelled"] as RequestStatus[]).map((s) => (
                  <option key={s} value={s}>{STATUS_LABEL[s]} ({requests?.filter((r) => r.status === s).length ?? 0})</option>
                ))}
              </select>
            </label>
            <label className="text-[11px] font-bold text-slate-500">{t("Tìm kiếm")}
              <input className={inputClass} value={search} onChange={(e) => setSearch(e.target.value)} placeholder={t("Tìm theo mã, phòng, tiêu đề, cư dân, kỹ thuật viên")} />
            </label>
          </div>
        )}
      </Card>

      {tab === "progress" ? (
        requests === null ? (error ? null : <Loading />) : <MaintenanceBoard
          requests={inScope ?? []}
          onOpen={setDetailId} />
      ) : <Card className="overflow-hidden">
        {rows === null ? (
          <Loading />
        ) : rows.length === 0 ? (
          <EmptyState
            title={tab === "todo" && !miniHouseId && !boardPriority ? t("Không có việc nào cần xử lý") : tab === "charges" ? t("Không có khoản phí nào chờ thu") : MSG01}
            hint={tab === "charges" || (tab === "todo" && !miniHouseId && !boardPriority) ? undefined : t("Thử đổi bộ lọc hoặc từ khoá tìm kiếm.")}
          />
        ) : (
          <>
          <div className="overflow-x-auto">
            <table className="w-full border-collapse text-left text-xs">
              <thead>
                <tr className="border-b border-slate-200 bg-slate-50 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                  <th className="whitespace-nowrap px-4 py-3.5">{t("Mã & vị trí")}</th>
                  <th className="whitespace-nowrap px-4 py-3.5">{t("Nội dung sự cố")}</th>
                  <th className="whitespace-nowrap px-4 py-3.5">{t("Ưu tiên")}</th>
                  <th className="whitespace-nowrap px-4 py-3.5">{t("Kỹ thuật viên")}</th>
                  <th className="whitespace-nowrap px-4 py-3.5">{tab === "todo" ? t("Việc cần làm") : t("Trạng thái")}</th>
                  <th className="whitespace-nowrap px-4 py-3.5">{t("Ngày tạo / cập nhật")}</th>
                  <th className="px-4 py-3.5"><span className="sr-only">{t("Thao tác")}</span></th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200">
                {rowPage.items.map((r) => (
                  <tr key={r.id} className="cursor-pointer transition-colors hover:bg-slate-50/60" onClick={() => setDetailId(r.id)}>
                    <td className="px-4 py-3">
                      <div className="whitespace-nowrap font-mono font-bold text-slate-900">{r.requestNo}</div>
                      <div className="font-semibold text-brand-700">{t("Phòng")} {r.roomCode}</div>
                      <div className="text-[10px] text-slate-500">{r.miniHouseName}</div>
                    </td>
                    <td className="max-w-xs px-4 py-3">
                      <div className="line-clamp-2 font-bold text-slate-900" title={r.title}>{r.title}</div>
                      <div className="text-[11px] text-slate-500">{categoryLabel(r.category)} • {r.residentName}</div>
                    </td>
                    <td className="px-4 py-3"><PriorityBadge priority={r.priority} /></td>
                    <td className="px-4 py-3">
                      {r.technicianName ? <span className="font-semibold text-slate-900">{r.technicianName}</span> : <span className="italic text-slate-500">{t("Chưa phân công")}</span>}
                    </td>
                    <td className="px-4 py-3">
                      {tab === "todo" ? <span className={`text-xs font-bold ${todoOf(r)?.tone ?? ""}`}>{todoOf(r)?.label}</span> : <>
                      <StatusBadge status={r.status} />
                      {r.scheduleConflict && <div className="mt-1 text-[10px] font-bold text-rose-600">{t("Trùng lịch")}</div>}
                      {r.hasPendingQuote && <div className="mt-1 text-[10px] font-bold text-rose-600">{t("Báo giá chờ duyệt")}</div>}
                      {r.needsRepairDate && <div className="mt-1 text-[10px] font-bold text-rose-600">{t("Cần hẹn ngày sửa")}</div>}
                      {r.residentShareDue != null && (
                        <div className={`mt-1 text-[10px] font-bold ${r.costConsent === "Unagreed" ? "text-slate-500" : "text-amber-700"}`}>
                          {r.costConsent === "Unagreed" ? t("Chưa thống nhất") : t("Chờ thu")} {formatMoney(r.residentShareDue)}
                          {r.shareDebtorName && <div className="font-semibold text-slate-600">{t("Người trả: {0}", r.shareDebtorName)}</div>}
                        </div>
                      )}
                      {r.costConsent === "WaitingResident" && <div className="mt-1 text-[10px] font-bold text-amber-700">{t("Chờ cư dân đồng ý chi phí")}</div>}
                      {r.costConsent === "ResidentDisagreed" && <div className="mt-1 text-[10px] font-bold text-rose-600">{t("Cư dân không đồng ý chi phí")}</div>}
                      </>}
                    </td>
                    <td className="px-4 py-3 text-[11px] text-slate-500">
                      <div>{formatDateTime(r.createdAt)}</div>
                      <div>{formatDateTime(r.updatedAt)}</div>
                    </td>
                    <td className="px-4 py-3 text-right" onClick={(e) => e.stopPropagation()}>
                      <Button size="sm" variant="secondary" onClick={() => setDetailId(r.id)}>{t("Chi tiết")}</Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination state={rowPage} unit={t("yêu cầu")} />
          </>
        )}
      </Card>}

      {detailId && (
        <RequestDetailDrawer
          load={() => api.getRequest(detailId)}
          reloadKey={reloadKey}
          onClose={closeDetail}
          viewer={isOwner ? "Owner" : undefined}
          onReschedule={isOwner ? setRescheduleTarget : undefined}
          quoteActions={isOwner ? (quote, detail) => quote.status === "Pending" && (
            <>
              <Button size="sm" busy={decidingQuote === quote.id} onClick={() => setShareTarget({ quote, detail, mode: "approve" })}>
                {t("Duyệt báo giá")}
              </Button>
              <Button size="sm" variant="danger" onClick={() => setRejectQuote({ quote, detail })}>{t("Từ chối")}</Button>
            </>
          ) : undefined}
          costActions={isOwner ? (cost, detail) => <OwnerCostControls cost={cost} detail={detail} onDone={done} /> : undefined}
          actions={(d) => isOwner && <OwnerActions detail={d} onAssign={() => setAssignTarget(toSummary(d))} onReassign={() => setReassignTarget(d)} onCancel={() => setCancelTarget(d)} onAssess={() => setAssessTarget(d)} onSettle={(outcome) => setSettleTarget({ detail: d, outcome })} onReject={() => setRejectTarget(d)} onPriority={() => setPriorityTarget(d)} onRepairDate={() => setRescheduleTarget(d)} />}
        />
      )}

      {assignTarget && (
        <AssignModal
          mode="assign"
          requestId={assignTarget.id}
          request={assignTarget}
          onClose={() => setAssignTarget(null)}
          onSubmit={async (body) => {
            await api.assign(assignTarget.id, body);
            setAssignTarget(null);
            done(t("Đã phân công {0}.", assignTarget.requestNo));
          }}
        />
      )}
      {reassignTarget?.currentAssignment && (
        <AssignModal
          mode="reassign"
          requestId={reassignTarget.id}
          request={{ ...reassignTarget, roomCode: reassignTarget.location.roomCode }}
          currentTechnicianId={reassignTarget.currentAssignment.technicianId}
          initialQuoteRequired={reassignTarget.currentAssignment.quoteRequired}
          onClose={() => setReassignTarget(null)}
          onSubmit={async (body) => {
            await api.reassign(reassignTarget.currentAssignment!.id, body);
            setReassignTarget(null);
            done(t("Đã giao lại {0}.", reassignTarget.requestNo));
          }}
        />
      )}
      {rescheduleTarget?.currentAssignment && (
        <RescheduleModal
          detail={rescheduleTarget}
          onClose={() => setRescheduleTarget(null)}
          onSubmit={async (scheduledAt) => {
            await api.rescheduleAssignment(rescheduleTarget.currentAssignment!.id, scheduledAt);
            setRescheduleTarget(null);
            done(rescheduleTarget.currentAssignment!.needsRepairDate
              ? t("Đã hẹn ngày sửa {0}. Kỹ thuật viên và cư dân được thông báo.", rescheduleTarget.requestNo)
              : rescheduleTarget.currentAssignment!.scheduledAt
              ? t("Đã đổi giờ hẹn {0}.", rescheduleTarget.requestNo)
              : t("Đã đặt giờ hẹn {0}.", rescheduleTarget.requestNo));
          }}
        />
      )}
      {cancelTarget?.currentAssignment && (
        <ReasonModal
          danger
          title={t("Huỷ phân công")}
          subtitle={cancelTarget.requestNo}
          label={t("Lý do huỷ phân công")}
          confirmText={t("Huỷ phân công")}
          onClose={() => setCancelTarget(null)}
          onSubmit={async (reason) => {
            await api.cancelAssignment(cancelTarget.currentAssignment!.id, reason);
            setCancelTarget(null);
            done(t("Đã huỷ phân công {0}.", cancelTarget.requestNo));
          }}
        />
      )}
      {rejectQuote && (
        <ReasonModal
          danger
          required
          title={t("Từ chối báo giá")}
          subtitle={`${rejectQuote.detail.requestNo} • ${formatMoney(rejectQuote.quote.totalCost)}`}
          label={t("Lý do từ chối (kỹ thuật viên sẽ thấy)")}
          confirmText={t("Từ chối báo giá")}
          onClose={() => setRejectQuote(null)}
          onSubmit={async (reason) => {
            await api.decideQuote(rejectQuote.quote.id, "Reject", reason);
            setRejectQuote(null);
            done(t("Đã từ chối báo giá {0}.", rejectQuote.detail.requestNo));
          }}
        />
      )}
      {settleTarget?.detail.assessment && (
        <ReasonModal
          danger={settleTarget.outcome === "Waived"}
          required={settleTarget.outcome === "Waived"}
          title={settleTarget.outcome === "Collected" ? t("Xác nhận đã thu tiền cư dân") : t("Miễn phần cư dân chịu")}
          subtitle={settleTarget.detail.requestNo}
          amount={{ label: settleTarget.detail.resident.fullName, value: settleTarget.detail.assessment.residentShare }}
          label={settleTarget.outcome === "Collected" ? t("Ghi chú") : t("Lý do miễn")}
          placeholder={settleTarget.outcome === "Collected" ? t("VD: Tiền mặt, chuyển khoản") : undefined}
          confirmText={settleTarget.outcome === "Collected" ? t("Xác nhận đã thu") : t("Miễn phí")}
          onClose={() => setSettleTarget(null)}
          onSubmit={async (note) => {
            await api.settleShare(settleTarget.detail.id, settleTarget.outcome, note);
            setSettleTarget(null);
            done(settleTarget.outcome === "Collected" ? t("Đã ghi nhận thu tiền {0}. Cư dân được thông báo.", settleTarget.detail.requestNo) : t("Đã miễn phần cư dân chịu {0}.", settleTarget.detail.requestNo));
          }}
        />
      )}
      {assessTarget && (
        <AssessmentModal
          detail={assessTarget}
          onClose={() => setAssessTarget(null)}
          onSubmit={async (input) => {
            const result = await api.assess(assessTarget.id, input);
            setAssessTarget(null);
            done(result.status === "Closed"
              ? t("Đã đánh giá chi phí và đóng hồ sơ {0}.", assessTarget.requestNo)
              : t("Đã gửi chi phí {0} cho cư dân xác nhận.", assessTarget.requestNo));
          }}
        />
      )}
      {shareTarget && (
        <CostShareModal
          quote={shareTarget.quote}
          requestNo={shareTarget.detail.requestNo}
          mode={shareTarget.mode}
          onClose={() => setShareTarget(null)}
          onSubmit={async (share) => {
            setDecidingQuote(shareTarget.quote.id);
            try {
              await api.decideQuote(shareTarget.quote.id, "Approve", undefined, share);
            } finally {
              setDecidingQuote(null);
            }
            setShareTarget(null);
            done((share.costParty === "Owner" || share.proceedNow)
              ? t("Đã duyệt báo giá {0}. Kỹ thuật viên được thông báo.", shareTarget.detail.requestNo)
              : t("Đã gửi cư dân đồng ý phần chi phí của {0}. Kỹ thuật viên chờ đến khi cư dân đồng ý.", shareTarget.detail.requestNo));
          }}
        />
      )}

      {rejectTarget && (
        <ReasonModal
          danger
          required
          title={t("Từ chối yêu cầu")}
          subtitle={`${rejectTarget.requestNo} • ${rejectTarget.title}`}
          label={t("Lý do từ chối (cư dân sẽ thấy)")}
          confirmText={t("Từ chối yêu cầu")}
          onClose={() => setRejectTarget(null)}
          onSubmit={async (reason) => {
            await api.rejectRequest(rejectTarget.id, reason);
            setRejectTarget(null);
            done(t("Đã từ chối {0}. Cư dân được thông báo.", rejectTarget.requestNo));
          }}
        />
      )}
      {priorityTarget && (
        <PriorityModal
          requestNo={priorityTarget.requestNo}
          current={priorityTarget.priority}
          onClose={() => setPriorityTarget(null)}
          onSubmit={async (priority, reason) => {
            await api.changePriority(priorityTarget.id, priority, reason);
            setPriorityTarget(null);
            done(t("Đã đổi mức ưu tiên {0}.", priorityTarget.requestNo));
          }}
        />
      )}

      <Toast message={toast} onDone={() => setToast(null)} />
    </div>
  );
}

function toSummary(d: RequestDetail): RequestSummary {
  return {
    id: d.id, requestNo: d.requestNo, roomId: d.location.roomId, roomCode: d.location.roomCode,
    miniHouseId: d.location.miniHouseId, miniHouseName: d.location.miniHouseName, residentName: d.resident.fullName,
    category: d.category, title: d.title, priority: d.priority, status: d.status, technicianId: null,
    technicianName: null, createdAt: d.createdAt, updatedAt: d.updatedAt, completedAt: d.completedAt,
    reportImageCount: d.attachments.filter((a) => a.stage === "Report").length,
    hasPendingQuote: d.quotes.some((q) => q.status === "Pending"),
    residentShareDue: d.assessment?.shareStatus === "Pending" || d.assessment?.shareStatus === "Unagreed" ? d.assessment.residentShare : null,
    costConsent: null,
  };
}

/** Owner actions allowed by the request state (completed work cannot be reassigned or cancelled). */
export function OwnerActions({ detail, onAssign, onReassign, onCancel, onAssess, onSettle, onReject, onPriority, onRepairDate }: {
  detail: RequestDetail; onAssign: () => void; onReassign: () => void; onCancel: () => void; onAssess: () => void;
  onSettle?: (outcome: "Collected" | "Waived") => void;
  onReject?: () => void;
  onPriority?: () => void;
  onRepairDate?: () => void;
}) {
  // A share closed without the resident's agreement (BR-38) is not billed; the owner records it collected or waives it.
  const shareDue = detail.assessment?.shareStatus === "Pending" || detail.assessment?.shareStatus === "Unagreed";
  const open = detail.currentAssignment?.status === "Active";
  return (
    <>
      {onRepairDate && open && detail.currentAssignment?.needsRepairDate && <Button size="sm" onClick={onRepairDate}>{t("Hẹn ngày sửa")}</Button>}
      {detail.status === "Pending" && <Button size="sm" onClick={onAssign}>{t("Phân công kỹ thuật viên")}</Button>}
      {onPriority && ["Pending", "Assigned", "Accepted", "InProgress"].includes(detail.status) && (
        <Button size="sm" variant="secondary" onClick={onPriority}>{t("Đổi mức ưu tiên")}</Button>
      )}
      {onReject && detail.status === "Pending" && <Button size="sm" variant="danger" onClick={onReject}>{t("Từ chối yêu cầu")}</Button>}
      {open && <Button size="sm" variant="secondary" onClick={onReassign}>{t("Giao lại")}</Button>}
      {open && <Button size="sm" variant="danger" onClick={onCancel}>{t("Huỷ phân công")}</Button>}
      {detail.status === "Completed" && !detail.assessment && <Button size="sm" onClick={onAssess}>{t("Đánh giá chi phí")}</Button>}
      {shareDue && onSettle && <Button size="sm" variant={detail.assessment?.shareStatus === "Unagreed" ? "primary" : "secondary"} onClick={() => onSettle("Collected")}>{t("Đã thu tiền cư dân")}</Button>}
      {shareDue && onSettle && <Button size="sm" variant="secondary" onClick={() => onSettle("Waived")}>{t("Miễn cho cư dân")}</Button>}
      {!shareDue && !open && detail.status !== "Pending" && !(detail.status === "Completed" && !detail.assessment) && (
        <StatusNotice detail={detail} viewer="Owner" />
      )}
    </>
  );
}
