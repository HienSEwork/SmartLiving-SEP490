import { useEffect, useRef, useState, type ReactNode } from "react";
import {
  ASSIGNMENT_LABEL,
  CONSENT_WAIT_DAYS,
  PROGRESS_LABEL,
  categoryLabel,
  describeError,
  formatDuration,
  type Assignment,
  type Quote,
  type RequestDetail,
  type TimelineEvent,
} from "../../domain/entities/maintenance";
import {
  AiDiagnosisCard,
  AttachmentList,
  Drawer,
  ErrorBanner,
  Contact,
  InfoGrid,
  PhoneLink,
  visitLabel,
  Loading,
  PriorityBadge,
  ProgressBadge,
  SectionTitle,
  StatusBadge,
  Timeline,
  formatDateTime,
  formatMoney,
  parseApiDate,
  quoteOf,
  timelineEntryId,
  ExpandableText,
} from "./ui";
import { codeLabel } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

type DetailActions = {
  /** Who is looking: decides whether a waiting cost is theirs to handle. */
  viewer?: "Owner" | "Resident";
  /** Buttons for a quote that waits for approval. */
  quoteActions?: (quote: Quote, detail: RequestDetail) => ReactNode;
  /** BR-38 buttons for the cost that waits for the resident (agree / disagree, or the owner's answer). */
  costActions?: (cost: PendingCost, detail: RequestDetail) => ReactNode;
  /** The owner moves the appointment; offered until the work starts. */
  onReschedule?: (detail: RequestDetail) => void;
};

/** UC-47 / UC-61: everything about one request — report, photos, AI diagnosis, assignments, timeline, assessment. */
export function RequestDetailDrawer({ load, reloadKey = 0, onClose, actions, viewer, quoteActions, costActions, onReschedule }: {
  load: () => Promise<RequestDetail>;
  reloadKey?: number;
  onClose: () => void;
  actions?: (detail: RequestDetail) => ReactNode;
} & DetailActions) {
  const [detail, setDetail] = useState<RequestDetail | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    setError(null);
    load()
      .then((data) => !cancelled && setDetail(data))
      .catch((e) => !cancelled && setError(describeError(e)));
    return () => {
      cancelled = true;
    };
  }, [reloadKey]); // `load` changes on every render; reload only when the caller bumps reloadKey

  const waiting = detail ? waitingItems(detail, { viewer, quoteActions, costActions }) : [];

  // The timeline is at the end of a long panel: on opening, bring the entry the viewer has to answer into view (once).
  const myEntry = waiting.find((item) => item.mine && item.eventId)?.eventId;
  const shown = useRef(false);
  useEffect(() => {
    if (!detail || shown.current) return;
    shown.current = true;
    if (myEntry) document.getElementById(timelineEntryId(myEntry))?.scrollIntoView({ block: "center" });
  }, [detail, myEntry]);

  return (
    <Drawer
      onClose={onClose}
      title={
        detail ? (
          <span className="flex flex-wrap items-center gap-2">
            <span className="font-mono">{detail.requestNo}</span>
            <StatusBadge status={detail.status} />
          </span>
        ) : (
          t("Chi tiết yêu cầu")
        )
      }
      subtitle={detail && t("{0} • Phòng {1} • tạo lúc {2}", detail.location.miniHouseName, detail.location.roomCode, formatDateTime(detail.createdAt))}
      actions={detail && actions ? actions(detail) : undefined}
    >
      <ErrorBanner message={error} />
      {!detail && !error && <Loading />}
      {detail && <DetailBody detail={detail} waiting={waiting} onReschedule={onReschedule} />}
    </Drawer>
  );
}

/** The cost is only shown on its timeline entry: add one for old records that were assessed without an event. */
function timelineOf({ timeline, assessment }: RequestDetail): TimelineEvent[] {
  if (!assessment || timeline.some((e) => e.action === "Assessed")) return timeline;
  return [...timeline, {
    id: assessment.id, assignmentId: null, action: "Assessed", fromStatus: null, toStatus: null, note: null,
    actorUserId: assessment.assessedBy, actorName: t("Chủ nhà"), actorRole: "OWNER", createdAt: assessment.assessedAt, attachments: [],
  }];
}

function DetailBody({ detail, waiting, onReschedule }: {
  detail: RequestDetail; waiting: WaitingItem[]; onReschedule?: (detail: RequestDetail) => void;
}) {
  const report = detail.attachments.filter((a) => a.stage === "Report");
  const current = detail.currentAssignment;
  const ended = ["Completed", "Closed", "Cancelled", "Rejected"].includes(detail.status);
  return (
    <>
      <section>
        <h3 className="text-base font-bold text-slate-900">{detail.title}</h3>
        <ExpandableText text={detail.description} />
      </section>

      <InfoGrid
        items={[
          { label: t("Hạng mục"), value: categoryLabel(detail.category) },
          { label: t("Mức ưu tiên"), value: <PriorityBadge priority={detail.priority} /> },
          { label: t("Cư dân báo"), value: detail.owner ? detail.resident.fullName : <Contact name={detail.resident.fullName} phone={detail.resident.phone} /> },
          ...(detail.owner ? [{ label: t("Chủ nhà"), value: <Contact name={detail.owner.fullName} phone={detail.owner.phone} /> }] : []),
          { label: t("Thời gian mong muốn"), value: formatDateTime(detail.preferredTime) },
          // Once closed, the closing time says the same thing.
          ...(detail.closedAt ? [] : [{ label: t("Cập nhật lần cuối"), value: formatDateTime(detail.updatedAt) }]),
          // Shown only once they happen, instead of an empty "— / —".
          ...(detail.completedAt ? [{ label: t("Ngày hoàn thành"), value: formatDateTime(detail.completedAt) }] : []),
          ...(detail.closedAt ? [{ label: t("Ngày đóng hồ sơ"), value: formatDateTime(detail.closedAt) }] : []),
          ...(detail.cancelReason ? [{ label: detail.status === "Rejected" ? t("Lý do từ chối") : t("Lý do huỷ"), value: detail.cancelReason }] : []),
        ]}
      />

      <section>
        <SectionTitle>{t("Ảnh báo hỏng")}</SectionTitle>
        <AttachmentList attachments={report} requestId={detail.id} />
      </section>

      {detail.aiDiagnosis && <section>
        <SectionTitle>{t("Chẩn đoán AI (tham khảo)")}</SectionTitle>
        <AiDiagnosisCard diagnosis={detail.aiDiagnosis} />
      </section>}

      {!ended && (
        <section>
          <SectionTitle>{t("Phân công hiện tại")}</SectionTitle>
          {current?.scheduleConflict && (
            <p role="alert" className="mb-2 rounded-xl border border-rose-200 bg-rose-50 p-3 text-xs text-rose-700">
              {t("Trùng lịch: kỹ thuật viên bận hoặc đã nhận việc khác vào giờ hẹn này nên không thể nhận việc này. Vui lòng giao cho kỹ thuật viên khác hoặc đổi giờ hẹn.")}
            </p>
          )}
          {current ? <AssignmentCard assignment={current} onReschedule={onReschedule && (() => onReschedule(detail))} /> : <p className="text-xs italic text-slate-500">{t("Chưa có kỹ thuật viên phụ trách.")}</p>}
        </section>
      )}

      {detail.assignments.length > 0 && (
        <section>
          <SectionTitle>{t("Lịch sử phân công (")}{detail.assignments.length})</SectionTitle>
          <ol className="divide-y divide-slate-100 overflow-hidden rounded-2xl border border-slate-200 bg-white">
            {detail.assignments.map((a) => (
              <li key={a.id} className={`flex items-center justify-between gap-3 px-3.5 py-2 text-xs ${a.status === "Active" ? "bg-brand-50/40" : ""}`}>
                <span className="min-w-0 truncate">
                  <b className="text-slate-900">{a.technicianName}</b>
                  <span className="ml-2 text-[11px] text-slate-500">{formatDateTime(a.assignedAt)}</span>
                </span>
                <AssignmentOutcome assignment={a} />
              </li>
            ))}
          </ol>
        </section>
      )}

      <section>
        <SectionTitle>{t("Dòng thời gian xử lý")}</SectionTitle>
        <Timeline events={timelineOf(detail)} requestId={detail.id} quotes={detail.quotes} assessment={detail.assessment} waiting={waiting} />
      </section>
    </>
  );
}

export function AssignmentCard({ assignment, onReschedule }: { assignment: Assignment; onReschedule?: () => void }) {
  const notStarted = assignment.status === "Active" && (assignment.taskProgress === "Assigned" || assignment.taskProgress === "Accepted");
  const missed = notStarted && !!assignment.scheduledAt && (parseApiDate(assignment.scheduledAt)?.getTime() ?? Infinity) < Date.now();
  const finished = assignment.taskProgress === "Completed" || assignment.taskProgress === "Failed";
  return (
    <div className="rounded-2xl border border-slate-200 bg-white p-4 text-xs">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <div className="text-sm font-bold text-slate-900">{assignment.technicianName}</div>
          <div className="text-[11px] text-slate-500">{codeLabel(assignment.specialty)} • <PhoneLink phone={assignment.technicianPhone} /></div>
        </div>
        {assignment.taskProgress && <ProgressBadge progress={assignment.taskProgress} />}
      </div>
      <div className="mt-3 grid grid-cols-2 gap-2 text-[11px]">
        {notStarted && (assignment.needsRepairDate || assignment.visitPurpose === "Inspection") && (
          <div className="col-span-2 rounded-xl bg-amber-50 px-3 py-2 text-amber-800">
            {assignment.needsRepairDate ? t("Đã thống nhất chi phí, cần hẹn ngày sửa") : t("Xem trước và báo giá, duyệt xong mới sửa")}
          </div>
        )}
        <div><span className="text-slate-500">{t("Giao lúc:")} </span><b>{formatDateTime(assignment.assignedAt)}</b></div>
        <div><span className="text-slate-500">{visitLabel(assignment)}: </span><b className={missed ? "text-amber-700" : ""}>{formatDateTime(assignment.scheduledAt)}</b>
          {notStarted && onReschedule && (
            <button type="button" onClick={onReschedule} className="ml-1.5 font-semibold text-brand-700 underline">{assignment.needsRepairDate ? t("Hẹn ngày sửa") : assignment.scheduledAt ? t("Đổi giờ") : t("Đặt giờ")}</button>
          )}
        </div>
        {assignment.durationMinutes != null && (
          <div><span className="text-slate-500">{t("Thời gian làm dự kiến:")} </span><b>{formatDuration(assignment.durationMinutes)}</b></div>
        )}
        {assignment.note && <div className="col-span-2"><span className="text-slate-500">{t("Ghi chú giao việc:")} </span>{assignment.note}</div>}
      </div>
      {finished && (
        <div className={`mt-3 rounded-xl p-3 ${assignment.taskProgress === "Failed" ? "bg-rose-50" : "bg-brand-50"}`}>
          {assignment.result && <div className="font-bold text-slate-900">{t("Kết quả:")} {assignment.result}</div>}
          {assignment.failureReason && <div className="mt-0.5 text-rose-700">{t("Lý do:")} {assignment.failureReason}</div>}
          <div className="mt-1 text-[11px] text-slate-500">
            {t("Hoàn thành")} {formatDateTime(assignment.completedAt)}
            {assignment.materialCost != null && <> {t("• Vật tư thợ ghi nhận")} {formatMoney(assignment.materialCost)}</>}
            {assignment.laborCost != null && <> {t("• Nhân công thợ ghi nhận")} {formatMoney(assignment.laborCost)}</>}
          </div>
        </div>
      )}
    </div>
  );
}

/**
 * BR-38: the cost that currently waits for someone — the resident's part of the approved quote of the active assignment
 * (before the repair) or the assessed cost (after it). `overdue` = the resident did not answer within the wait.
 */
export type PendingCost = {
  stage: "Quote" | "Assessment";
  quote: Quote | null;
  totalCost: number;
  residentShare: number;
  /** Waiting for the resident, or the resident refused and the owner has to answer. */
  state: "WaitingResident" | "ResidentDisagreed";
  residentNote: string | null;
  deadline: Date | null;
  overdue: boolean;
  /** The owner may still revise (once) after a refusal. */
  canRevise: boolean;
};

const addDays = (iso: string | null, days: number) => {
  if (!iso) return null;
  const d = new Date(/[zZ]|[+-]\d\d:?\d\d$/.test(iso) ? iso : `${iso}Z`);
  d.setDate(d.getDate() + days);
  return d;
};

export function pendingCost(detail: RequestDetail): PendingCost | null {
  const a = detail.assessment;
  if (a && (a.shareStatus === "Awaiting" || a.shareStatus === "Disputed")) {
    const deadline = addDays(a.assessedAt, CONSENT_WAIT_DAYS);
    return {
      stage: "Assessment", quote: null, totalCost: a.totalCost, residentShare: a.residentShare,
      state: a.shareStatus === "Awaiting" ? "WaitingResident" : "ResidentDisagreed", residentNote: a.residentNote,
      deadline, overdue: a.shareStatus === "Awaiting" && !!deadline && deadline <= new Date(), canRevise: a.shareStatus === "Disputed" && a.revisions < 1,
    };
  }
  const active = detail.currentAssignment?.status === "Active" ? detail.currentAssignment.id : null;
  // Only the latest approved quote of the active assignment counts: a newer one replaces an older one.
  const q = detail.quotes.filter((x) => x.status === "Approved" && x.assignmentId === active)
    .sort((a, b) => (a.decidedAt ?? "").localeCompare(b.decidedAt ?? "")).pop();
  if (!q || (q.residentConsent !== "Pending" && q.residentConsent !== "Disagreed")) return null;
  const deadline = addDays(q.consentRequestedAt, CONSENT_WAIT_DAYS);
  return {
    stage: "Quote", quote: q, totalCost: q.totalCost, residentShare: q.residentShare ?? 0,
    state: q.residentConsent === "Pending" ? "WaitingResident" : "ResidentDisagreed", residentNote: q.residentNote,
    deadline, overdue: q.residentConsent === "Pending" && !!deadline && deadline <= new Date(),
    canRevise: q.residentConsent === "Disagreed" && q.consentRevisions < 1,
  };
}

/** Where the request is now, in one sentence: shown in the action bar when there is no button for the viewer. */
export function StatusNotice({ detail, viewer }: { detail: RequestDetail; viewer: "Owner" | "Resident" }) {
  return <span className="text-[11px] italic text-slate-500">{statusNotice(detail, viewer === "Resident")}</span>;
}

function statusNotice(detail: RequestDetail, isResident: boolean): string {
  const cost = pendingCost(detail);
  if (cost && isResident && !detail.canAnswerCost) return cost.state === "WaitingResident"
    ? t("Đang chờ {0} (người đứng tên hợp đồng phòng) xác nhận chi phí.", detail.costPayerName ?? "")
    : t("{0} (người đứng tên hợp đồng phòng) đã gửi ý kiến. Đang chờ chủ nhà phản hồi.", detail.costPayerName ?? "");
  if (cost?.state === "WaitingResident") return isResident ? t("Đang chờ bạn trả lời về chi phí.") : t("Đang chờ cư dân trả lời về chi phí.");
  if (cost) return isResident ? t("Bạn không đồng ý chi phí, đang chờ chủ nhà xử lý.") : t("Cư dân không đồng ý chi phí, đang chờ bạn xử lý.");
  switch (detail.status) {
    case "Pending": return t("Đang chờ chủ nhà phân công kỹ thuật viên.");
    case "Assigned": return t("Đang chờ kỹ thuật viên nhận việc.");
    case "Accepted": {
      const current = detail.currentAssignment;
      if (current?.needsRepairDate) return isResident ? t("Đã thống nhất chi phí, chờ chủ nhà hẹn ngày sửa.") : t("Đã thống nhất chi phí, cần hẹn ngày sửa");
      const at = current?.scheduledAt;
      if (at && current.visitPurpose === "Inspection") return t("Kỹ thuật viên đã nhận việc, hẹn đến kiểm tra lúc {0}.", formatDateTime(at));
      return at ? t("Kỹ thuật viên đã nhận việc, hẹn lúc {0}.", formatDateTime(at)) : t("Kỹ thuật viên đã nhận việc.");
    }
    case "InProgress": return t("Kỹ thuật viên đang sửa chữa.");
    case "Completed": return t("Đã sửa xong, đang chờ chủ nhà đánh giá chi phí.");
    case "Rejected": return t("Chủ nhà đã từ chối yêu cầu này.");
    case "Cancelled": return t("Yêu cầu đã được huỷ.");
    case "Closed": return t("Yêu cầu đã xử lý xong và đóng hồ sơ.");
  }
}

/** One thing in the request that waits for someone: its buttons sit on the timeline entry that raised it. */
type WaitingItem = {
  key: string;
  /** The timeline entry that carries the buttons; null when the history has no entry at all. */
  eventId: string | null;
  /** True when the person looking at the request is the one who has to act. */
  mine: boolean;
  footer: ReactNode;
};

function waitingItems(detail: RequestDetail, { viewer, quoteActions, costActions }: DetailActions): WaitingItem[] {
  const newestFirst = [...detail.timeline].reverse();
  const fallback = newestFirst[0]?.id ?? null;
  const items: WaitingItem[] = [];

  for (const quote of detail.quotes.filter((q) => q.status === "Pending")) {
    const buttons = quoteActions?.(quote, detail);
    if (!buttons) continue;
    items.push({
      key: quote.id,
      eventId: newestFirst.find((e) => e.action === "QuoteSubmitted" && quoteOf(e, detail.quotes)?.id === quote.id)?.id ?? fallback,
      mine: true,
      footer: <div className="flex flex-wrap gap-2">{buttons}</div>,
    });
  }

  const cost = pendingCost(detail);
  if (cost) {
    const waiting = cost.state === "WaitingResident";
    const buttons = costActions?.(cost, detail);
    const raisedBy = waiting ? "ConsentRequested" : "ResidentDisagreed";
    items.push({
      key: "cost",
      eventId: newestFirst.find((e) => e.action === raisedBy)?.id ?? fallback,
      mine: viewer === "Resident" ? waiting && detail.canAnswerCost : viewer === "Owner" && (!waiting || cost.overdue),
      footer: (
        <>
          {waiting && cost.deadline && (
            <p className="text-[11px] text-slate-600">
              {cost.overdue
                ? t("Đã quá {0} ngày cư dân chưa trả lời: chủ nhà có thể tự quyết.", CONSENT_WAIT_DAYS)
                : t("Hạn trả lời: {0}. Sau hạn này chủ nhà có thể tự quyết.", formatDateTime(cost.deadline.toISOString()))}
            </p>
          )}
          {buttons && <div className="mt-2 flex flex-wrap gap-2 empty:hidden">{buttons}</div>}
        </>
      ),
    });
  }
  return items;
}

/** One state per assignment: how the work went, or that it was cancelled / handed over before the end. */
function AssignmentOutcome({ assignment: a }: { assignment: Assignment }) {
  const ended = a.status === "Cancelled" || a.status === "Reassigned";
  const label = ended || !a.taskProgress ? ASSIGNMENT_LABEL[a.status] : PROGRESS_LABEL[a.taskProgress];
  const tone = ended ? "text-slate-500" : a.taskProgress === "Failed" ? "text-rose-600" : a.status === "Completed" ? "text-emerald-700" : "text-brand-700";
  return (
    <span className={`inline-flex shrink-0 items-center gap-1.5 text-[11px] font-semibold ${tone}`}>
      <span className="h-2 w-2 rounded-full bg-current" aria-hidden />{label}
    </span>
  );
}
