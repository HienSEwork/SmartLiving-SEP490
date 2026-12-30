import { useEffect, useMemo, useState } from "react";
import { useSearchParams } from "react-router-dom";
import {
  AVAILABILITY_LABEL,
  MaintenanceApiError,
  PRIORITIES,
  PRIORITY_LABEL,
  categoryLabel,
  describeError,
  formatDuration,
  type Availability,
  type HistoryItem,
  type MyTechnicianInvitation,
  type MyTechnicianProfile,
  type Priority,
  type TaskDetail,
  type TaskSummary,
} from "../../domain/entities/maintenance";
import { AcceptTaskModal, CompleteModal, ProgressModal, QuoteModal } from "../components/modals";
import { PreviousRepairs } from "../components/PreviousRepairs";
import { MyBusyTimes } from "../components/MyBusyTimes";
import { TechnicianProfileModal } from "../components/TechnicianProfileModal";
import { RequestDetailDrawer } from "../components/RequestDetailDrawer";
import {
  AiDiagnosisCard,
  AttachmentList,
  Button,
  Card,
  Drawer,
  EmptyState,
  ErrorBanner,
  Icon,
  Contact,
  InfoGrid,
  visitLabel,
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
  ExpandableText,
} from "../components/ui";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { t } from "../../../../shared/i18n/language";

type Tab = "waiting" | "working" | "history";

const EMPTY_TAB: Record<Exclude<Tab, "history">, { title: string; hint: string }> = {
  waiting: { title: t("Không có việc nào chờ nhận"), hint: t("Việc mới sẽ xuất hiện khi chủ nhà phân công cho bạn.") },
  working: { title: t("Không có việc nào đang làm"), hint: t("Việc bạn đã nhận sẽ xuất hiện ở đây.") },
};

const CLOSED_TASK_NOTE: Record<string, string> = {
  Completed: t("Công việc đã hoàn thành, không còn thao tác nào."),
  Reassigned: t("Công việc đã được chuyển cho kỹ thuật viên khác."),
  Cancelled: t("Chủ nhà đã huỷ phân công công việc này."),
};

const AVAILABILITY_DOT: Record<Availability, string> = { Available: "bg-emerald-500", Busy: "bg-amber-500", Off: "bg-slate-400" };

/** FE-12 Maintenance Task Management (UC-55 … UC-59) plus the technician's availability (UC-68) and history (UC-63). */
export function TechnicianTasksPage() {
  const api = useMaintenanceApi();
  const [chosenTab, setTab] = useState<Tab | null>(null);
  const [priority, setPriority] = useState<Priority | "">("");
  const [tasks, setTasks] = useState<TaskSummary[] | null>(null);
  // Each tab is one step of the technician's work: accept, then repair (a quote that waits for the owner is marked on its row).
  const queues = useMemo(() => {
    const list = tasks ?? [];
    const open = list.filter((row2) => row2.assignmentStatus === "Active");
    return {
      waiting: open.filter((row3) => row3.progress === "Assigned"),
      working: open.filter((row4) => row4.progress === "Accepted" || row4.progress === "InProgress"),
    };
  }, [tasks]);
  const tab = chosenTab ?? (queues.waiting.length && !queues.working.length ? "waiting" : "working");
  const shown = tab === "history" ? [] : queues[tab];
  const taskPage = usePagination(shown, 10);
  const [historyRequestId, setHistoryRequestId] = useState<string | null>(null);
  const [history, setHistory] = useState<HistoryItem[] | null>(null);
  const historyPage = usePagination(history ?? [], 15);
  const [profile, setProfile] = useState<MyTechnicianProfile | null>(null);
  const [invitations, setInvitations] = useState<MyTechnicianInvitation[]>([]);
  const [answering, setAnswering] = useState<string | null>(null);
  const [joinTarget, setJoinTarget] = useState<MyTechnicianInvitation | null>(null);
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
    const task = linkedRequest ? tasks?.find((row6) => row6.requestId === linkedRequest) : undefined;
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
    api.myInvitations().then(rows => { if (current) setInvitations(rows); }).catch(e => {
      if (current) setError(describeError(e));
    });
    return () => { current = false; };
  }, [api, reloadKey]);

  const done = (message: string) => {
    setToast(message);
    setReloadKey((k) => k + 1);
  };

  // The owner sees the technician's own profile. An account without a phone or specialty gives them once, when joining.
  const needsDetails = !profile?.phone || !profile?.specialty;

  // An owner's invitation: accepting joins their team with this profile, declining adds nobody.
  const answerInvitation = async (invitation: MyTechnicianInvitation, accept: boolean) => {
    if (accept && needsDetails) {
      setJoinTarget(invitation);
      return;
    }
    setAnswering(invitation.id);
    try {
      if (accept) {
        setProfile((await api.acceptMyInvitation(invitation.id)).profile);
        done(t("Đã tham gia đội kỹ thuật của {0}. Bạn có thể nhận việc từ chủ nhà này.", invitation.ownerName));
      } else {
        await api.declineMyInvitation(invitation.id);
        done(t("Đã từ chối lời mời của {0}.", invitation.ownerName));
      }
    } catch (e) {
      // MSG04 here: the technician is already on this owner's team through another invitation.
      setError(e instanceof MaintenanceApiError && e.code === "MSG04"
        ? t("Bạn đã ở trong đội kỹ thuật của {0}.", invitation.ownerName)
        : describeError(e));
      setReloadKey((k) => k + 1);
    } finally {
      setAnswering(null);
    }
  };

  const changeAvailability = async (availability: Availability) => {
    try {
      setProfile(await api.setMyAvailability(availability));
      setToast(t("Đã chuyển sang “{0}”. Việc đang có không bị ảnh hưởng.", AVAILABILITY_LABEL[availability]));
    } catch (e) {
      setError(describeError(e));
    }
  };

  return (
    <div className="record-desk">
      <header className="record-title"><div><h1>{t("Công việc của tôi")}</h1><p>{t("Nhận việc, theo dõi lịch hẹn và cập nhật tiến độ sửa chữa.")}</p></div></header>
      <ErrorBanner message={error} onClose={() => setError(null)} />
      {invitations.length > 0 && (
        <section className="record-card" aria-label={t("Lời mời tham gia đội")}>
          <div className="record-card-heading"><h2>{t("Lời mời tham gia đội")}</h2><span>{invitations.length} {t("mục")}</span></div>
          <ul className="divide-y divide-slate-200">
            {invitations.map((inv) => (
              <li key={inv.id} className="flex flex-wrap items-center justify-between gap-3 px-4 py-3 text-sm">
                <div>
                  <b>{inv.ownerName}</b> {t("mời bạn tham gia đội kỹ thuật.")}
                  <div className="text-[11px] text-slate-500">
                    {t("Chủ nhà sẽ thấy hồ sơ của bạn (họ tên, số điện thoại, chuyên môn).")} · {t("Hết hạn lúc {0}", formatDateTime(inv.expiresAt))}
                  </div>
                </div>
                <div className="flex gap-2">
                  <Button size="sm" variant="secondary" disabled={answering !== null} onClick={() => void answerInvitation(inv, false)}>{t("Từ chối")}</Button>
                  <Button size="sm" disabled={answering !== null} onClick={() => void answerInvitation(inv, true)}>{answering === inv.id ? t("Đang xử lý…") : t("Chấp nhận")}</Button>
                </div>
              </li>
            ))}
          </ul>
        </section>
      )}
      <div className="record-filter"><nav aria-label={t("Trạng thái công việc")}>
        {([["waiting",t("Chờ nhận"),queues.waiting.length],["working",t("Đang thực hiện"),queues.working.length],["history",t("Lịch sử"),history?.length]] as const).map(([key,label,count]) =>
          <button key={key} type="button" className="record-tab" aria-pressed={tab === key} onClick={() => {setTab(key);taskPage.setPage(1);}}>
            {label}{count != null && count > 0 && <span> · {count}</span>}
          </button>)}
      </nav>{tab !== "history" && <select className="sm:ml-auto" aria-label={t("Lọc mức ưu tiên")} value={priority} onChange={e => {setPriority(e.target.value as Priority | "");taskPage.setPage(1);}}>
        <option value="">{t("Mọi mức ưu tiên")}</option>{PRIORITIES.map(p => <option key={p} value={p}>{PRIORITY_LABEL[p]}</option>)}
      </select>}</div>

      {tab !== "history" ? (
          <section className="record-card" aria-busy={tasks === null} aria-label={tab === "working" ? t("Công việc đang thực hiện") : t("Công việc chờ nhận")}>
            {listError ? <p role="alert" className="record-empty">{listError} <button type="button" className="underline" onClick={() => setReloadKey(k => k + 1)}>{t("Thử lại")}</button></p> : tasks === null ? <Loading/> : !shown.length ? <div className="record-empty text-center"><strong className="text-slate-900">{EMPTY_TAB[tab].title}</strong><p>{EMPTY_TAB[tab].hint}</p></div> :
              <table className="record-table"><thead><tr><th>{t("Hạng mục / phòng")}</th><th className="record-desktop text-center">{t("Ưu tiên")}</th><th className="record-desktop text-center">{t("Lịch hẹn")}</th><th className="text-center">{t("Tình trạng")}</th><th className="record-desktop w-28"><span className="sr-only">{t("Chi tiết")}</span></th></tr></thead>
                <tbody>{taskPage.items.map(task => <tr key={task.id} onClick={() => setTaskId(task.id)}>
                  <td><button type="button" onClick={e => {e.stopPropagation();setTaskId(task.id);}}>{task.title}</button>
                    <small>{task.roomCode} · {task.miniHouseName}</small>
                    <small className="record-mobile">{visitLabel(task)}: {formatDateTime(task.scheduledAt)}</small></td>
                  <td className="record-desktop text-center"><PriorityBadge priority={task.priority}/></td><td className="record-desktop text-center">{formatDateTime(task.scheduledAt)}<small>{visitLabel(task)}</small></td>
                  <td className="text-center"><ProgressBadge progress={task.progress}/>{task.needsQuote && <small className="!text-amber-600">{t("Cần gửi báo giá")}</small>}{task.hasPendingQuote && <small>{t("Báo giá chờ duyệt")}</small>}{task.awaitingResident && <small className="!text-amber-600">{t("Chờ cư dân đồng ý")}</small>}{task.needsRepairDate && <small className="!text-amber-600">{t("Chờ chủ nhà hẹn ngày sửa")}</small>}{task.scheduleConflict && <small className="!text-rose-600">{t("Trùng giờ bận hoặc việc đã nhận")}</small>}</td>
                  <td className="record-desktop text-right"><Button size="sm" variant="secondary" onClick={() => setTaskId(task.id)}>{t("Chi tiết")}</Button></td>
                </tr>)}</tbody></table>}
            <div className="record-pages"><Pagination state={taskPage} unit={t("công việc")}/></div>
          </section>
      ) : (
        <Card className="overflow-hidden">
          {historyError ? <p role="alert" className="record-empty">{historyError} <button type="button" className="underline" onClick={() => setReloadKey(k => k + 1)}>{t("Thử lại")}</button></p> : history === null ? (
            <Loading />
          ) : history.length === 0 ? (
            <EmptyState title={t("Chưa có lịch sử công việc")} />
          ) : (
            <>
            <div className="overflow-x-auto" role="region" aria-label={t("Lịch sử công việc")} tabIndex={0}><table className="w-full text-left text-xs">
              <thead className="border-b border-slate-200 bg-slate-50 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                <tr>
                  <th className="px-4 py-3">{t("Mã")}</th>
                  <th className="px-4 py-3">{t("Sự cố")}</th>
                  <th className="px-4 py-3">{t("Kết quả của bạn")}</th>
                  <th className="px-4 py-3">{t("Trạng thái yêu cầu")}</th>
                  <th className="px-4 py-3">{t("Hoàn thành")}</th>
                  <th className="px-4 py-3 text-right">{t("Thao tác")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200">
                {historyPage.items.map((h) => (
                  <tr key={h.id} className="cursor-pointer transition-colors hover:bg-slate-50/60" onClick={() => setHistoryRequestId(h.id)}>
                    <td className="whitespace-nowrap px-4 py-3 font-mono font-bold">{h.requestNo}</td>
                    <td className="px-4 py-3"><b className="line-clamp-2" title={h.title}>{h.title}</b><div className="text-[11px] text-slate-500">{t("Phòng")} {h.roomCode} • {h.miniHouseName}</div></td>
                    <td className="px-4 py-3">{h.taskProgress ? <ProgressBadge progress={h.taskProgress} /> : "—"}{h.result && <div className="mt-1 text-[11px] text-slate-500">{h.result}</div>}</td>
                    <td className="px-4 py-3"><StatusBadge status={h.status} /></td>
                    <td className="px-4 py-3 text-[11px] text-slate-500">{formatDateTime(h.completedAt)}</td>
                    <td className="px-4 py-3 text-right"><Button size="sm" variant="secondary" onClick={() => setHistoryRequestId(h.id)}>{t("Chi tiết")}</Button></td>
                  </tr>
                ))}
              </tbody>
            </table></div>
            <Pagination state={historyPage} unit={t("hồ sơ bảo trì")} />
            </>
          )}
        </Card>
      )}

      <MyBusyTimes
        reloadKey={reloadKey}
        onChanged={done}
        owners={!profile ? t("Đang tải hồ sơ kỹ thuật viên…")
          : profile.teams.length === 0 ? t("Bạn chưa thuộc đội kỹ thuật nào. Lời mời của chủ nhà sẽ hiển thị ở đầu trang này.")
          : <ul className="space-y-2">{profile.teams.map((team) => (
              <li key={team.technicianId} className="flex flex-wrap items-center gap-2.5">
                <span aria-hidden="true" className="record-avatar !h-7 !w-7 !text-xs">{team.ownerName.trim().split(/\s+/).pop()?.charAt(0).toUpperCase()}</span>
                <b className="text-slate-900">{team.ownerName}</b>
                {team.openTaskCount > 0 && <span className="record-tag">{t("{0} việc", team.openTaskCount)}</span>}
                {team.status === "Inactive" && <span className="font-semibold !text-amber-600">{t("Chủ nhà đã ngưng hoạt động")}</span>}
              </li>
            ))}</ul>}
        status={
          <label className="record-filter relative">
            {profile && <i aria-hidden="true" className={`pointer-events-none absolute left-3 h-2 w-2 rounded-full ${AVAILABILITY_DOT[profile.availability]}`} />}
            <select aria-label={t("Trạng thái nhận việc")} className={profile ? "!pl-7" : ""} value={profile?.availability ?? ""} disabled={!profile || profile.teams.length === 0} onChange={e => void changeAvailability(e.target.value as Availability)}>
              {!profile && <option value="">{t("Đang tải…")}</option>}{(["Available","Busy","Off"] as Availability[]).map(a => <option key={a} value={a}>{AVAILABILITY_LABEL[a]}</option>)}
            </select>
          </label>
        }
      />

      {joinTarget && (
        <TechnicianProfileModal
          title={t("Chấp nhận lời mời")}
          subtitle={t("Tài khoản của bạn chưa có số điện thoại hoặc chuyên môn. Vui lòng bổ sung để {0} liên hệ khi giao việc.", joinTarget.ownerName)}
          initial={{ fullName: profile?.fullName ?? "", phone: profile?.phone ?? "", specialty: profile?.specialty ?? "" }}
          askName={false}
          submitLabel={t("Chấp nhận")}
          onClose={() => setJoinTarget(null)}
          onSubmit={async ({ phone, specialty }) => {
            setProfile((await api.acceptMyInvitation(joinTarget.id, { phone, specialty })).profile);
            const owner = joinTarget.ownerName;
            setJoinTarget(null);
            done(t("Đã tham gia đội kỹ thuật của {0}. Bạn có thể nhận việc từ chủ nhà này.", owner));
          }}
        />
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
  const [modal, setModal] = useState<"accept" | "progress" | "complete" | "quote" | null>(null);

  useEffect(() => {
    let cancelled = false;
    api.getTask(taskId).then((row10) => !cancelled && setTask(row10)).catch((e) => !cancelled && setError(describeError(e)));
    return () => {
      cancelled = true;
    };
  }, [api, taskId, reloadKey]);

  const open = task?.assignmentStatus === "Active";
  // The owner may require an approved quote before the repair; waiting for the decision locks progress and completion.
  const approvedQuote = task?.quotes.some((q) => q.status === "Approved") ?? false;
  const pendingQuote = task?.quotes.some((q) => q.status === "Pending") ?? false;
  const lastRejected = [...(task?.quotes ?? [])].reverse().find((q) => q.status === "Rejected");
  // BR-38: the latest approved quote may still wait for the resident to agree to their part.
  const latestApproved = [...(task?.quotes ?? [])].filter((q) => q.status === "Approved")
    .sort((a, b) => (a.decidedAt ?? "").localeCompare(b.decidedAt ?? "")).pop();
  const waitingResident = !!latestApproved && (latestApproved.residentConsent === "Pending" || latestApproved.residentConsent === "Disagreed");
  const locked = (!!task?.quoteRequired && !approvedQuote) || waitingResident;
  return (
    <Drawer
      onClose={onClose}
      title={task ? <span className="flex flex-wrap items-center gap-2"><span className="font-mono">{task.requestNo}</span><ProgressBadge progress={task.progress} /></span> : t("Chi tiết công việc")}
      subtitle={task && t("{0} • Phòng {1} • giao lúc {2}", task.location.miniHouseName, task.location.roomCode, formatDateTime(task.assignedAt))}
      actions={
        task && (
          open ? (
            <>
              {task.progress === "Assigned" && <Button size="sm" onClick={() => setModal("accept")}>{t("Nhận việc")}</Button>}
              {task.progress === "Assigned" && task.quoteRequired && (
                <span className="basis-full text-[11px] font-semibold text-amber-700">{t("Chủ nhà yêu cầu báo giá được duyệt trước khi sửa")}</span>
              )}
              {(task.progress === "Accepted" || task.progress === "InProgress") && (
                <>
                  {!pendingQuote && <Button size="sm" variant="secondary" onClick={() => setModal("quote")}>{t("Gửi báo giá")}</Button>}
                  <Button size="sm" variant="secondary" disabled={locked} onClick={() => setModal("progress")}>{t("Cập nhật tiến độ")}</Button>
                  {locked
                    ? <Button size="sm" variant="danger" onClick={() => setModal("complete")}>{t("Báo không sửa được")}</Button>
                    : <Button size="sm" onClick={() => setModal("complete")}>{t("Hoàn thành")}</Button>}
                  {locked && (
                    <span className="basis-full text-[11px] font-semibold text-amber-700">
                      {waitingResident
                        ? t("Báo giá đã duyệt nhưng cư dân chưa đồng ý phần chi phí — chờ chủ nhà báo bắt đầu sửa.")
                        : pendingQuote ? t("Báo giá đang chờ chủ nhà duyệt — bạn chỉ sửa được sau khi báo giá được duyệt.") : t("Chủ nhà yêu cầu báo giá được duyệt trước khi sửa. Hãy gửi báo giá.")}
                    </span>
                  )}
                </>
              )}
            </>
          ) : (
            <span className="text-[11px] italic text-slate-500">{CLOSED_TASK_NOTE[task.assignmentStatus] ?? t("Công việc đã kết thúc.")}</span>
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
          <PreviousRepairs repairs={task.previousRepairs ?? []} requestId={task.requestId} />
          <InfoGrid
            items={[
              { label: t("Hạng mục"), value: categoryLabel(task.category) },
              { label: t("Mức ưu tiên"), value: <PriorityBadge priority={task.priority} /> },
              { label: visitLabel(task), value: <>{formatDateTime(task.scheduledAt)}{task.needsRepairDate && <span className="block text-[11px] text-amber-700">{t("Chờ chủ nhà hẹn ngày sửa")}</span>}</> },
              ...(task.durationMinutes != null ? [{ label: t("Thời gian làm dự kiến"), value: formatDuration(task.durationMinutes) }] : []),
              { label: t("Cư dân"), value: <Contact name={task.residentName} phone={task.residentPhone} /> },
              { label: t("Chủ nhà"), value: <Contact name={task.ownerName} phone={task.ownerPhone} /> },
              { label: t("Thời gian cư dân mong muốn"), value: formatDateTime(task.preferredTime) },
              ...(task.assignmentNote ? [{ label: t("Ghi chú của chủ nhà"), value: task.assignmentNote }] : []),
            ]}
          />
          <section>
            <SectionTitle>{t("Vị trí")}</SectionTitle>
            <div className="rounded-2xl border border-slate-200 bg-white p-4 text-xs">
              <div className="font-bold text-slate-900">{task.location.miniHouseName} {t("• Phòng")} {task.location.roomCode}{task.location.floor !== null && t(", tầng {0}", task.location.floor)}</div>
              <div className="text-slate-500">{task.location.address}</div>
              {task.location.latitude !== null && task.location.longitude !== null && (
                <a
                  className="mt-2 inline-flex items-center gap-1 font-bold text-brand-700 hover:underline"
                  href={`https://www.google.com/maps?q=${task.location.latitude},${task.location.longitude}`}
                  target="_blank"
                  rel="noreferrer"
                >
                  <Icon path="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" className="h-3.5 w-3.5" /> {t("Mở bản đồ")}
                </a>
              )}
            </div>
          </section>
          <section>
            <SectionTitle>{t("Ảnh báo hỏng")}</SectionTitle>
            <AttachmentList attachments={task.attachments} requestId={task.requestId} />
          </section>
          {task.aiDiagnosis && <section>
            <SectionTitle>{t("Chẩn đoán AI (tham khảo)")}</SectionTitle>
            <AiDiagnosisCard diagnosis={task.aiDiagnosis} />
          </section>}
          {(task.progress === "Completed" || task.progress === "Failed") && (
            <section>
              <SectionTitle>{t("Kết quả đã báo cáo")}</SectionTitle>
              <InfoGrid
                items={[
                  ...(task.progress === "Completed" ? [{ label: t("Kết quả"), value: task.result ?? "—" }] : []),
                  ...(task.progress === "Failed" ? [{ label: t("Lý do không sửa được"), value: task.failureReason ?? "—" }] : []),
                  ...(task.materialCost != null ? [{ label: t("Vật tư thợ ghi nhận khi hoàn thành"), value: formatMoney(task.materialCost) }] : []),
                  ...(task.laborCost != null ? [{ label: t("Nhân công thợ ghi nhận khi hoàn thành"), value: formatMoney(task.laborCost) }] : []),
                ]}
              />
            </section>
          )}
          <section>
            <SectionTitle>{t("Nhật ký công việc")}</SectionTitle>
            <Timeline events={task.progressNotes} requestId={task.requestId} quotes={task.quotes} />
          </section>
        </>
      )}

      {task && modal === "accept" && (
        <AcceptTaskModal
          requestNo={task.requestNo}
          scheduledAt={task.scheduledAt}
          onClose={() => setModal(null)}
          onSubmit={async (durationMinutes) => {
            setTask(await api.acceptTask(task.id, durationMinutes));
            setModal(null);
            onChanged(t("Đã nhận việc. Chủ nhà và cư dân đã được thông báo."));
          }}
        />
      )}
      {task && modal === "quote" && (
        <QuoteModal
          requestNo={task.requestNo}
          previous={lastRejected}
          onClose={() => setModal(null)}
          onSubmit={async (input) => {
            setTask(await api.submitQuote(task.id, input));
            setModal(null);
            onChanged(t("Đã gửi báo giá. Chủ nhà sẽ được thông báo để duyệt."));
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
            onChanged(t("Đã ghi nhận tiến độ."));
          }}
        />
      )}
      {task && modal === "complete" && (
        <CompleteModal
          requestNo={task.requestNo}
          failedOnly={locked}
          onClose={() => setModal(null)}
          onSubmit={async (input, images) => {
            setTask(await api.completeTask(task.id, input, images));
            setModal(null);
            onChanged(input.outcome === "Success" ? t("Đã hoàn thành công việc.") : t("Đã báo cáo sửa chữa không thành công."));
          }}
        />
      )}
    </Drawer>
  );
}
