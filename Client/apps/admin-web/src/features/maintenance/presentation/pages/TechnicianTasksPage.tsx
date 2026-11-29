import { useEffect, useMemo, useRef, useState } from "react";
import { useSearchParams } from "react-router-dom";
import {
  AVAILABILITY_LABEL,
  EVENT_LABEL,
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
  Icon,
  InfoGrid,
  Loading,
  PriorityBadge,
  ProgressBadge,
  SectionTitle,
  StatusBadge,
  Timeline,
  Toast,
  formatDateTime,
  formatMoney,
  useMaintenanceApi,
} from "../components/ui";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";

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
  const [chosenTab, setTab] = useState<Tab | null>(null);
  const [selectedId, setSelectedId] = useState("");
  const preview = useRef<HTMLElement>(null);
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
  const tab = chosenTab ?? (queues.waiting.length && !queues.working.length ? "waiting" : "working");
  const shown = tab === "history" ? [] : queues[tab];
  const taskPage = usePagination(shown, 10);
  const selected = taskPage.items.find(task => task.id === selectedId) ?? taskPage.items[0];
  const [historyRequestId, setHistoryRequestId] = useState<string | null>(null);
  const [history, setHistory] = useState<HistoryItem[] | null>(null);
  const historyPage = usePagination(history ?? [], 15);
  const [profile, setProfile] = useState<TechnicianOption | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [toast, setToast] = useState<string | null>(null);
  const [listError, setListError] = useState("");
  const [historyError, setHistoryError] = useState("");
  const [taskId, setTaskId] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let current = true;
    setTasks(null);
    setListError("");
    api.myTasks({ status:"", priority }).then(rows => { if (current) setTasks(rows); }).catch(e => {
      if (current) { setTasks([]); setListError(describeError(e)); }
    });
    return () => { current = false; };
  }, [api, priority, reloadKey]);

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

  useEffect(() => {
    let current = true;
    setHistoryError("");
    api.myHistory().then(rows => { if (current) setHistory(rows); }).catch(e => {
      if (current) setHistoryError(describeError(e));
    });
    api.myProfile().then(row => { if (current) setProfile(row); }).catch(e => {
      if (current) setError(describeError(e));
    });
    return () => { current = false; };
  }, [api, reloadKey]);

  const done = (message: string) => {
    setToast(message);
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

  function selectTask(id: string) {
    setSelectedId(id);
    if (window.matchMedia("(max-width:850px)").matches) {
      requestAnimationFrame(() => preview.current?.focus());
    }
  }
  return (
    <div className="record-desk">
      <header className="record-title"><div><h1>Công việc của tôi</h1><p>Nhận việc, theo dõi lịch hẹn và cập nhật tiến độ sửa chữa.</p></div></header>
      <ErrorBanner message={error} onClose={() => setError(null)} />
      <div className="record-filter"><nav aria-label="Trạng thái công việc">
        {([["waiting","Chờ nhận",queues.waiting.length],["working","Đang thực hiện",queues.working.length],["quotes","Báo giá",queues.quotes.length],["history","Lịch sử",history?.length]] as const).map(([key,label,count]) =>
          <button key={key} type="button" className="record-tab" aria-pressed={tab === key} onClick={() => {setTab(key);taskPage.setPage(1);}}>
            {label}{count != null && count > 0 && <span> · {count}</span>}
          </button>)}
      </nav>{tab !== "history" && <select aria-label="Lọc mức ưu tiên" value={priority} onChange={e => {setPriority(e.target.value as Priority | "");taskPage.setPage(1);}}>
        <option value="">Mọi mức ưu tiên</option>{(["Urgent","High","Medium","Low"] as Priority[]).map(p => <option key={p} value={p}>{PRIORITY_LABEL[p]}</option>)}
      </select>}</div>

      {tab !== "history" ? (
        <div className="record-split">
          <section className="record-card" aria-busy={tasks === null}><div className="record-card-heading">
            <h2>{tab === "working" ? "Công việc đang thực hiện" : tab === "waiting" ? "Công việc chờ nhận" : "Báo giá chờ duyệt"}</h2><span>{shown.length} mục</span></div>
            {listError ? <p role="alert" className="record-empty">{listError} <button type="button" className="underline" onClick={() => setReloadKey(k => k + 1)}>Thử lại</button></p> : tasks === null ? <Loading/> : !shown.length ? <EmptyState title={EMPTY_TAB[tab].title} hint={EMPTY_TAB[tab].hint}/> :
              <table className="record-table"><thead><tr><th>Hạng mục / phòng</th><th className="record-desktop">Dự kiến</th><th>Tình trạng</th></tr></thead>
                <tbody>{taskPage.items.map(task => <tr key={task.id} data-selected={task.id === selected?.id} onClick={() => selectTask(task.id)}>
                  <td><button type="button" aria-pressed={task.id === selected?.id} onClick={e => {e.stopPropagation();selectTask(task.id);}}>{task.title}</button>
                    <small>{task.roomCode} · {task.miniHouseName}</small></td><td className="record-desktop">{formatDateTime(task.scheduledAt)}</td>
                  <td><ProgressBadge progress={task.progress}/>{task.hasPendingQuote && <small>Báo giá chờ duyệt</small>}</td>
                </tr>)}</tbody></table>}
            <div className="record-pages"><Pagination state={taskPage} unit="công việc"/></div>
          </section>
          <aside ref={preview} tabIndex={-1} className="record-card record-panel" aria-label="Tiến trình công việc">
            <h2>{selected ? "Tiến trình · " + selected.roomCode : "Tiến trình"}</h2>
            {selected ? <SelectedTask key={selected.id + "-" + reloadKey} task={selected} onOpen={() => setTaskId(selected.id)}/> :
              <p className="record-muted">Chọn một công việc để xem tiến trình.</p>}
          </aside>
        </div>
      ) : (
        <Card className="overflow-hidden">
          {historyError ? <p role="alert" className="record-empty">{historyError} <button type="button" className="underline" onClick={() => setReloadKey(k => k + 1)}>Thử lại</button></p> : history === null ? (
            <Loading />
          ) : history.length === 0 ? (
            <EmptyState title="Chưa có lịch sử công việc" />
          ) : (
            <>
            <div className="overflow-x-auto" role="region" aria-label="Lịch sử công việc" tabIndex={0}><table className="w-full text-left text-xs">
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
                    <td className="px-4 py-3 font-mono font-bold">{h.requestNo}</td>
                    <td className="px-4 py-3"><b>{h.title}</b><div className="text-[11px] text-slate-500">Phòng {h.roomCode} • {h.miniHouseName}</div></td>
                    <td className="px-4 py-3">{h.taskProgress ? <ProgressBadge progress={h.taskProgress} /> : "—"}{h.result && <div className="mt-1 text-[11px] text-slate-500">{h.result}</div>}</td>
                    <td className="px-4 py-3"><StatusBadge status={h.status} /></td>
                    <td className="px-4 py-3 text-[11px] text-slate-500">{formatDateTime(h.completedAt)}</td>
                    <td className="px-4 py-3 text-right"><Button size="sm" variant="secondary" onClick={() => setHistoryRequestId(h.id)}>Chi tiết</Button></td>
                  </tr>
                ))}
              </tbody>
            </table></div>
            <Pagination state={historyPage} unit="hồ sơ bảo trì" />
            </>
          )}
        </Card>
      )}

      <section className="record-card record-availability"><div><strong>Trạng thái nhận việc</strong>
        <p>{profile ? profile.fullName + " · " + profile.specialty + " · " + profile.openTaskCount + " việc đang mở" : "Đang tải hồ sơ kỹ thuật viên…"}</p></div>
        <label className="record-filter"><span className="sr-only">Trạng thái nhận việc</span><select value={profile?.availability ?? ""} disabled={!profile} onChange={e => void changeAvailability(e.target.value as Availability)}>
          {!profile && <option value="">Đang tải…</option>}{(["Available","Busy","Off"] as Availability[]).map(a => <option key={a} value={a}>{AVAILABILITY_LABEL[a]}</option>)}
        </select></label>
      </section>
      {tasks && <div className="record-summary"><span>Chờ nhận <b>{counts.waiting}</b></span><span>Đang làm <b>{counts.working}</b></span><span>Đã kết thúc <b>{counts.finished}</b></span></div>}

      {taskId && <TaskDrawer taskId={taskId} reloadKey={reloadKey} onClose={closeTask} onChanged={done} />}
      {historyRequestId && (
        <RequestDetailDrawer load={() => api.getRequest(historyRequestId)} reloadKey={reloadKey} onClose={() => setHistoryRequestId(null)} />
      )}
      <Toast message={toast} onDone={() => setToast(null)} />
    </div>
  );
}

function SelectedTask({ task, onOpen }: { task: TaskSummary; onOpen: () => void }) {
  const api = useMaintenanceApi();
  const [details, setDetails] = useState<TaskDetail | null>(null);
  const [error, setError] = useState("");
  const [retry, setRetry] = useState(0);
  useEffect(() => {
    let current = true;
    setError("");
    api.getTask(task.id).then(data => { if (current) setDetails(data); }).catch(e => { if (current) setError(describeError(e)); });
    return () => { current = false; };
  }, [api, task.id, retry]);
  const timeline = [...(details?.progressNotes ?? [])].sort((a,b) => a.createdAt.localeCompare(b.createdAt));
  return <>
    {error ? <p role="alert" className="record-muted">{error} <button onClick={() => setRetry(v => v+1)} className="underline">Thử lại</button></p> :
      !details ? <p className="record-muted">Đang tải tiến trình…</p> : timeline.length ? <ol className="record-events">
        {timeline.map(event => <li key={event.id}><time dateTime={event.createdAt}>{formatDateTime(event.createdAt)}</time>
          <strong>{EVENT_LABEL[event.action] ?? event.action}</strong><p>{[event.actorName,event.note].filter(Boolean).join(" · ")}</p></li>)}
      </ol> : <p className="record-muted">Chưa có cập nhật tiến độ.</p>}
    <dl className="mt-4"><div><dt>Lịch hẹn</dt><dd>{formatDateTime(task.scheduledAt)}</dd></div>
      <div><dt>Ưu tiên</dt><dd><PriorityBadge priority={task.priority}/></dd></div></dl>
    <footer><button type="button" className="record-action record-primary" onClick={onOpen}>{task.progress === "Assigned" ? "Xem và nhận việc" : "Xem và cập nhật công việc"}</button></footer>
  </>;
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
            <span className="text-[11px] italic text-slate-500">{CLOSED_TASK_NOTE[task.assignmentStatus] ?? "Công việc đã kết thúc."}</span>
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
            <p className="mt-1 whitespace-pre-line text-sm text-slate-500">{task.description}</p>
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
                  ...(task.materialCost != null ? [{ label: "Chi phí vật tư (hồ sơ cũ)", value: formatMoney(task.materialCost) }] : []),
                  ...(task.laborCost != null ? [{ label: "Chi phí nhân công (hồ sơ cũ)", value: formatMoney(task.laborCost) }] : []),
                ]}
              />
            </section>
          )}
          <section>
            <SectionTitle>Nhật ký công việc</SectionTitle>
            <Timeline events={task.progressNotes} requestId={task.requestId} />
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
