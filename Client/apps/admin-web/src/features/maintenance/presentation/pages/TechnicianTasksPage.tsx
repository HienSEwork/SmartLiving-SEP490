import { useCallback, useEffect, useMemo, useState } from "react";
import { useSearchParams } from "react-router-dom";
import {
  AVAILABILITY_LABEL,
  MSG01,
  PRIORITY_LABEL,
  categoryLabel,
  describeError,
  type Availability,
  type HistoryItem,
  type Priority,
  type TaskDetail,
  type TaskProgress,
  type TaskSummary,
  type TechnicianOption,
} from "../../domain/entities/maintenance";
import { CompleteModal, ProgressModal, QuoteModal } from "../components/modals";
import { QuoteCard, RequestDetailDrawer } from "../components/RequestDetailDrawer";
import {
  AiDiagnosisCard,
  AttachmentList,
  Button,
  Card,
  Drawer,
  EmptyState,
  ErrorBanner,
  ICONS,
  Icon,
  InfoGrid,
  KpiCard,
  Loading,
  PageBanner,
  PriorityBadge,
  ProgressBadge,
  SectionTitle,
  StatusBadge,
  Tabs,
  Timeline,
  Toast,
  formatDateTime,
  formatMoney,
  inputClass,
  useMaintenanceApi,
  ExpandableText,
} from "../components/ui";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { codeLabel } from "../../../../shared/lib/format";

type Tab = "waiting" | "working" | "quotes" | "history";
const OPEN: TaskProgress[] = ["Assigned", "Accepted", "InProgress"];

const EMPTY_TAB: Record<Exclude<Tab, "history">, { title: string; hint: string }> = {
  waiting: { title: "Không có việc nào chờ nhận", hint: "Việc mới sẽ xuất hiện khi chủ nhà phân công cho bạn." },
  working: { title: "Không có việc nào đang làm", hint: "Việc bạn đã nhận sẽ xuất hiện ở đây." },
  quotes: { title: "Không có báo giá nào chờ duyệt", hint: "Báo giá bạn gửi sẽ ở đây đến khi chủ nhà duyệt hoặc từ chối." },
};

const CLOSED_TASK_NOTE: Record<string, string> = {
  Completed: "Công việc đã hoàn thành, không còn thao tác nào.",
  Reassigned: "Công việc đã được chuyển cho kỹ thuật viên khác.",
  Cancelled: "Chủ nhà đã huỷ phân công công việc này.",
};

/** FE-12 Maintenance Task Management (UC-55 … UC-59) plus the technician's availability (UC-68) and history (UC-63). */
export function TechnicianTasksPage() {
  const api = useMaintenanceApi();
  const [tab, setTab] = useState<Tab>("waiting");
  const [priority, setPriority] = useState<Priority | "">("");
  const [tasks, setTasks] = useState<TaskSummary[] | null>(null);
  // Each tab is one step of the technician's work: accept, repair, wait for the owner's price decision.
  const queues = useMemo(() => {
    const list = tasks ?? [];
    const open = list.filter((t) => t.assignmentStatus === "Active");
    return {
      waiting: open.filter((t) => t.progress === "Assigned"),
      working: open.filter((t) => t.progress === "Accepted" || t.progress === "InProgress"),
      quotes: open.filter((t) => t.hasPendingQuote),
    };
  }, [tasks]);
  const shown = tab === "history" ? [] : queues[tab];
  const taskPage = usePagination(shown, 10);
  const [historyRequestId, setHistoryRequestId] = useState<string | null>(null);
  const [history, setHistory] = useState<HistoryItem[] | null>(null);
  const historyPage = usePagination(history ?? [], 15);
  const [profile, setProfile] = useState<TechnicianOption | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [toast, setToast] = useState<string | null>(null);
  const [taskId, setTaskId] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  const loadTasks = useCallback(() => {
    setTasks(null);
    api.myTasks({ status: "", priority }).then(setTasks).catch((e) => {
      setTasks([]);
      setError(describeError(e));
    });
  }, [api, priority]);
  useEffect(loadTasks, [loadTasks]);

  // `?request=<id>` (e.g. from a notification link) opens the task of that maintenance request once tasks are loaded.
  const [searchParams, setSearchParams] = useSearchParams();
  const linkedRequest = searchParams.get("request");
  useEffect(() => {
    const task = linkedRequest ? tasks?.find((t) => t.requestId === linkedRequest) : undefined;
    if (task) setTaskId(task.id);
  }, [linkedRequest, tasks]);
  const closeTask = () => {
    setTaskId(null);
    if (linkedRequest) setSearchParams({}, { replace: true });
  };

  const loadSide = useCallback(() => {
    api.myHistory().then(setHistory).catch(() => setHistory([]));
    api.myProfile().then(setProfile).catch((e) => setError(describeError(e)));
  }, [api]);
  useEffect(loadSide, [loadSide]);

  const done = (message: string) => {
    setToast(message);
    loadTasks();
    loadSide();
    setReloadKey((k) => k + 1);
  };

  const changeAvailability = async (availability: Availability) => {
    try {
      setProfile(await api.setMyAvailability(availability));
      setToast(`Đã chuyển sang “${AVAILABILITY_LABEL[availability]}”. Việc đang có không bị ảnh hưởng.`);
    } catch (e) {
      setError(describeError(e));
    }
  };

  const counts = useMemo(() => {
    const list = tasks ?? [];
    return {
      waiting: list.filter((t) => t.progress === "Assigned").length,
      working: list.filter((t) => t.progress === "Accepted" || t.progress === "InProgress").length,
      finished: list.filter((t) => !OPEN.includes(t.progress)).length,
    };
  }, [tasks]);

  return (
    <div className="space-y-6">
      <PageBanner
        eyebrow="Kỹ thuật viên"
        title="Công việc của tôi"
        description="Nhận việc được giao, cập nhật tiến độ kèm hình ảnh, báo cáo kết quả và tiền vật tư đã ứng khi hoàn thành."
      />

      <Card className="flex flex-col gap-3 p-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="text-xs font-bold uppercase tracking-wider text-slate-500">Trạng thái nhận việc</div>
          <div className="mt-0.5 text-sm text-slate-900">
            {profile ? <><b>{profile.fullName}</b> • {codeLabel(profile.specialty)} • {profile.openTaskCount} việc đang mở</> : "Đang tải hồ sơ kỹ thuật viên..."}
          </div>
          <div className="text-[11px] text-slate-400">Chủ nhà chỉ giao được việc mới khi bạn ở trạng thái “Sẵn sàng”.</div>
        </div>
        <div className="flex gap-2">
          {(["Available", "Busy", "Off"] as Availability[]).map((a) => (
            <button
              key={a}
              type="button"
              disabled={!profile}
              onClick={() => void changeAvailability(a)}
              className={`rounded-xl px-4 py-2 text-xs font-bold transition-all disabled:opacity-50 ${
                profile?.availability === a
                  ? a === "Available" ? "bg-emerald-600 text-white" : a === "Busy" ? "bg-amber-500 text-white" : "bg-slate-600 text-white"
                  : "border border-slate-300 bg-white text-slate-500 hover:bg-slate-50"
              }`}
            >
              {AVAILABILITY_LABEL[a]}
            </button>
          ))}
        </div>
      </Card>

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
        <KpiCard label="Chờ nhận việc" value={counts.waiting} hint="Hãy nhận việc để bắt đầu" tone="amber" icon={ICONS.inbox} />
        <KpiCard label="Đang thực hiện" value={counts.working} hint="Đã nhận hoặc đang sửa" tone="purple" icon={ICONS.wrench} />
        <KpiCard label="Đã xong trong 30 ngày" value={counts.finished} hint="Hoàn thành hoặc không thành công" tone="emerald" icon={ICONS.check} />
      </div>

      <ErrorBanner message={error} onClose={() => setError(null)} />

      <Card className="flex flex-col gap-3 p-4 lg:flex-row lg:items-center lg:justify-between">
        <Tabs<Tab>
          value={tab}
          onChange={setTab}
          items={[
            { value: "waiting", label: "Chờ nhận việc", count: tasks ? queues.waiting.length : undefined },
            { value: "working", label: "Đang làm", count: tasks ? queues.working.length : undefined },
            { value: "quotes", label: "Chờ duyệt báo giá", count: tasks ? queues.quotes.length : undefined },
            { value: "history", label: "Lịch sử đã làm", count: history?.length },
          ]}
        />
        {tab !== "history" && (
          <div className="flex gap-2">
            <select className={`${inputClass} mt-0`} value={priority} onChange={(e) => setPriority(e.target.value as Priority | "")}>
              <option value="">Mọi mức ưu tiên</option>
              {(["Urgent", "High", "Medium", "Low"] as Priority[]).map((p) => <option key={p} value={p}>{PRIORITY_LABEL[p]}</option>)}
            </select>
          </div>
        )}
      </Card>

      {tab !== "history" ? (
        tasks === null ? (
          <Card><Loading /></Card>
        ) : shown.length === 0 ? (
          <Card>
            {priority
              ? <EmptyState title={MSG01} hint="Không có công việc nào khớp bộ lọc. Hãy chọn “Mọi mức ưu tiên”." />
              : <EmptyState title={EMPTY_TAB[tab].title} hint={EMPTY_TAB[tab].hint} />}
          </Card>
        ) : (
          <>
          <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
            {taskPage.items.map((t) => (
              <button key={t.id} type="button" onClick={() => setTaskId(t.id)} className="rounded-3xl border border-slate-200 bg-white p-5 text-left shadow-sm transition-all hover:shadow-card-hover">
                <div className="flex items-start justify-between gap-3">
                  <div>
                    <div className="font-mono text-[11px] font-bold text-slate-500">{t.requestNo}</div>
                    <div className="mt-1 line-clamp-2 text-sm font-bold text-slate-900" title={t.title}>{t.title}</div>
                    <div className="mt-0.5 text-[11px] text-slate-500">{categoryLabel(t.category)}</div>
                  </div>
                  <div className="flex flex-col items-end gap-1">
                    <ProgressBadge progress={t.progress} />
                    {t.hasPendingQuote && <span className="text-[10px] font-bold text-rose-600">Báo giá chờ duyệt</span>}
                  </div>
                </div>
                <div className="mt-3 rounded-2xl bg-slate-50 p-3 text-[11px] text-slate-500">
                  <div className="font-semibold text-slate-900">Phòng {t.roomCode} • {t.miniHouseName}</div>
                  <div>{t.address}</div>
                </div>
                <div className="mt-3 flex flex-wrap items-center justify-between gap-2 text-[11px] text-slate-500">
                  <PriorityBadge priority={t.priority} />
                  <span>Lịch hẹn: <b className="text-slate-900">{formatDateTime(t.scheduledAt)}</b></span>
                </div>
              </button>
            ))}
          </div>
          <Pagination state={taskPage} unit="công việc" />
          </>
        )
      ) : (
        <Card className="overflow-hidden">
          {history === null ? (
            <Loading />
          ) : history.length === 0 ? (
            <EmptyState title="Chưa có lịch sử công việc" />
          ) : (
            <>
            <table className="w-full text-left text-xs">
              <thead className="border-b border-slate-200 bg-slate-50 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                <tr>
                  <th className="px-4 py-3">Mã</th>
                  <th className="px-4 py-3">Sự cố</th>
                  <th className="px-4 py-3">Kết quả của bạn</th>
                  <th className="px-4 py-3">Trạng thái yêu cầu</th>
                  <th className="px-4 py-3">Hoàn thành</th>
                  <th className="px-4 py-3 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200">
                {historyPage.items.map((h) => (
                  <tr key={h.id} className="cursor-pointer transition-colors hover:bg-slate-50/60" onClick={() => setHistoryRequestId(h.id)}>
                    <td className="whitespace-nowrap px-4 py-3 font-mono font-bold">{h.requestNo}</td>
                    <td className="px-4 py-3"><b className="line-clamp-2" title={h.title}>{h.title}</b><div className="text-[11px] text-slate-500">Phòng {h.roomCode} • {h.miniHouseName}</div></td>
                    <td className="px-4 py-3">{h.taskProgress ? <ProgressBadge progress={h.taskProgress} /> : "—"}{h.result && <div className="mt-1 text-[11px] text-slate-500">{h.result}</div>}</td>
                    <td className="px-4 py-3"><StatusBadge status={h.status} /></td>
                    <td className="px-4 py-3 text-[11px] text-slate-500">{formatDateTime(h.completedAt)}</td>
                    <td className="px-4 py-3 text-right"><Button size="sm" variant="secondary" onClick={() => setHistoryRequestId(h.id)}>Chi tiết</Button></td>
                  </tr>
                ))}
              </tbody>
            </table>
            <Pagination state={historyPage} unit="hồ sơ bảo trì" />
            </>
          )}
        </Card>
      )}

      {taskId && <TaskDrawer taskId={taskId} reloadKey={reloadKey} onClose={closeTask} onChanged={done} />}
      {historyRequestId && (
        <RequestDetailDrawer load={() => api.getRequest(historyRequestId)} reloadKey={reloadKey} onClose={() => setHistoryRequestId(null)} />
      )}
      <Toast message={toast} onDone={() => setToast(null)} />
    </div>
  );
}

/** UC-56 task details with the actions allowed by its progress (UC-57 … UC-59). */
function TaskDrawer({ taskId, reloadKey, onClose, onChanged }: {
  taskId: string; reloadKey: number; onClose: () => void; onChanged: (message: string) => void;
}) {
  const api = useMaintenanceApi();
  const [task, setTask] = useState<TaskDetail | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [modal, setModal] = useState<"progress" | "complete" | "quote" | null>(null);

  useEffect(() => {
    let cancelled = false;
    api.getTask(taskId).then((t) => !cancelled && setTask(t)).catch((e) => !cancelled && setError(describeError(e)));
    return () => {
      cancelled = true;
    };
  }, [api, taskId, reloadKey]);

  const accept = async () => {
    setBusy(true);
    setError(null);
    try {
      setTask(await api.acceptTask(taskId));
      onChanged("Đã nhận việc. Chủ nhà và cư dân đã được thông báo.");
    } catch (e) {
      setError(describeError(e));
    } finally {
      setBusy(false);
    }
  };

  const open = task?.assignmentStatus === "Active";
  // The owner may require an approved quote before the repair; waiting for the decision locks progress and completion.
  const approvedQuote = task?.quotes.some((q) => q.status === "Approved") ?? false;
  const pendingQuote = task?.quotes.some((q) => q.status === "Pending") ?? false;
  const lastRejected = [...(task?.quotes ?? [])].reverse().find((q) => q.status === "Rejected");
  const locked = !!task?.quoteRequired && !approvedQuote;
  return (
    <Drawer
      onClose={onClose}
      title={task ? <span className="flex flex-wrap items-center gap-2"><span className="font-mono">{task.requestNo}</span><ProgressBadge progress={task.progress} /></span> : "Chi tiết công việc"}
      subtitle={task && `${task.location.miniHouseName} • Phòng ${task.location.roomCode} • giao lúc ${formatDateTime(task.assignedAt)}`}
      actions={
        task && (
          open ? (
            <>
              {task.progress === "Assigned" && <Button size="sm" busy={busy} onClick={() => void accept()}>Nhận việc</Button>}
              {(task.progress === "Accepted" || task.progress === "InProgress") && (
                <>
                  {!pendingQuote && <Button size="sm" variant="secondary" onClick={() => setModal("quote")}>Gửi báo giá</Button>}
                  <Button size="sm" variant="secondary" disabled={locked} onClick={() => setModal("progress")}>Cập nhật tiến độ</Button>
                  <Button size="sm" disabled={locked} onClick={() => setModal("complete")}>Hoàn thành</Button>
                  {locked && (
                    <span className="basis-full text-[11px] font-semibold text-amber-700">
                      {pendingQuote ? "Báo giá đang chờ chủ nhà duyệt — bạn chỉ sửa được sau khi báo giá được duyệt." : "Chủ nhà yêu cầu báo giá được duyệt trước khi sửa. Hãy gửi báo giá."}
                    </span>
                  )}
                </>
              )}
            </>
          ) : (
            <span className="text-[11px] italic text-slate-400">{CLOSED_TASK_NOTE[task.assignmentStatus] ?? "Công việc đã kết thúc."}</span>
          )
        )
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      {!task && !error && <Loading />}
      {task && (
        <>
          <section>
            <h3 className="text-base font-bold text-slate-900">{task.title}</h3>
            <ExpandableText text={task.description} />
          </section>
          <InfoGrid
            items={[
              { label: "Hạng mục", value: categoryLabel(task.category) },
              { label: "Mức ưu tiên", value: <PriorityBadge priority={task.priority} /> },
              { label: "Trạng thái yêu cầu", value: <StatusBadge status={task.requestStatus} /> },
              { label: "Lịch hẹn", value: formatDateTime(task.scheduledAt) },
              { label: "Cư dân", value: task.residentName },
              { label: "Điện thoại cư dân", value: task.residentPhone ? <a className="text-brand-700 underline" href={`tel:${task.residentPhone}`}>{task.residentPhone}</a> : "—" },
              { label: "Thời gian cư dân mong muốn", value: formatDateTime(task.preferredTime) },
              { label: "Ghi chú của chủ nhà", value: task.assignmentNote ?? "—" },
            ]}
          />
          <section>
            <SectionTitle>Vị trí</SectionTitle>
            <div className="rounded-2xl border border-slate-200 bg-white p-4 text-xs">
              <div className="font-bold text-slate-900">{task.location.miniHouseName} • Phòng {task.location.roomCode}{task.location.floor !== null && `, tầng ${task.location.floor}`}</div>
              <div className="text-slate-500">{task.location.address}</div>
              {task.location.latitude !== null && task.location.longitude !== null && (
                <a
                  className="mt-2 inline-flex items-center gap-1 font-bold text-brand-700 hover:underline"
                  href={`https://www.google.com/maps?q=${task.location.latitude},${task.location.longitude}`}
                  target="_blank"
                  rel="noreferrer"
                >
                  <Icon path="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" className="h-3.5 w-3.5" /> Mở bản đồ
                </a>
              )}
            </div>
          </section>
          <section>
            <SectionTitle>Ảnh báo hỏng</SectionTitle>
            <AttachmentList attachments={task.attachments} requestId={task.requestId} />
          </section>
          {(task.quoteRequired || task.costLimit !== null || task.quotes.length > 0) && (
            <section>
              <SectionTitle>Báo giá</SectionTitle>
              {(task.quoteRequired || task.costLimit !== null) && (
                <p className="mb-2 rounded-xl bg-amber-50 px-3 py-2 text-[11px] text-amber-800">
                  {task.quoteRequired ? "Chủ nhà yêu cầu báo giá được duyệt trước khi sửa" : "Chủ nhà không bắt buộc báo giá"}
                  {task.costLimit !== null && <> • Hạn mức mong muốn <b>{formatMoney(task.costLimit)}</b></>}.
                </p>
              )}
              <div className="space-y-2">
                {task.quotes.map((q) => <QuoteCard key={q.id} quote={q} costLimit={task.costLimit} />)}
              </div>
            </section>
          )}
          <section>
            <SectionTitle>Chẩn đoán AI (tham khảo)</SectionTitle>
            <AiDiagnosisCard diagnosis={task.aiDiagnosis} />
          </section>
          {(task.progress === "Completed" || task.progress === "Failed") && (
            <section>
              <SectionTitle>Kết quả đã báo cáo</SectionTitle>
              <InfoGrid
                items={[
                  { label: "Kết quả", value: task.result ?? "—" },
                  { label: "Lý do thất bại", value: task.failureReason ?? "—" },
                  ...(task.materialCost != null ? [{ label: "Vật tư thợ ghi nhận khi hoàn thành", value: formatMoney(task.materialCost) }] : []),
                  ...(task.laborCost != null ? [{ label: "Nhân công thợ ghi nhận khi hoàn thành", value: formatMoney(task.laborCost) }] : []),
                ]}
              />
            </section>
          )}
          <section>
            <SectionTitle>Nhật ký công việc</SectionTitle>
            <Timeline events={task.progressNotes} requestId={task.requestId} quotes={task.quotes} />
          </section>
        </>
      )}

      {task && modal === "quote" && (
        <QuoteModal
          requestNo={task.requestNo}
          costLimit={task.costLimit}
          previous={lastRejected}
          onClose={() => setModal(null)}
          onSubmit={async (input) => {
            setTask(await api.submitQuote(task.id, input));
            setModal(null);
            onChanged("Đã gửi báo giá. Chủ nhà sẽ được thông báo để duyệt.");
          }}
        />
      )}
      {task && modal === "progress" && (
        <ProgressModal
          requestNo={task.requestNo}
          onClose={() => setModal(null)}
          onSubmit={async (note, images) => {
            setTask(await api.recordProgress(task.id, note, images));
            setModal(null);
            onChanged("Đã ghi nhận tiến độ.");
          }}
        />
      )}
      {task && modal === "complete" && (
        <CompleteModal
          requestNo={task.requestNo}
          onClose={() => setModal(null)}
          onSubmit={async (input, images) => {
            setTask(await api.completeTask(task.id, input, images));
            setModal(null);
            onChanged(input.outcome === "Success" ? "Đã hoàn thành công việc." : "Đã báo cáo sửa chữa không thành công.");
          }}
        />
      )}
    </Drawer>
  );
}
