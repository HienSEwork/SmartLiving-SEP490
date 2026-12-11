import { useEffect, useState, type ReactNode } from "react";
import { Ban, CheckCircle2, Clock, HandCoins, XCircle, type LucideIcon } from "lucide-react";
import {
  ASSIGNMENT_LABEL,
  CONSENT_WAIT_DAYS,
  COST_PARTY_LABEL,
  RESIDENT_CONSENT_LABEL,
  SHARE_STATUS_LABEL,
  QUOTE_STATUS_LABEL,
  categoryLabel,
  describeError,
  type Assignment,
  type Quote,
  type RequestDetail,
} from "../../domain/entities/maintenance";
import {
  AiDiagnosisCard,
  AssessmentStatement,
  AttachmentList,
  Drawer,
  ErrorBanner,
  InfoGrid,
  Loading,
  PriorityBadge,
  ProgressBadge,
  SectionTitle,
  StatusBadge,
  Timeline,
  formatDateTime,
  formatMoney,
  ExpandableText,
} from "./ui";
import { codeLabel } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

/** UC-47 / UC-61: everything about one request — report, photos, AI diagnosis, assignments, timeline, assessment. */
export function RequestDetailDrawer({ load, reloadKey = 0, onClose, actions, quoteActions, costActions }: {
  load: () => Promise<RequestDetail>;
  reloadKey?: number;
  onClose: () => void;
  actions?: (detail: RequestDetail) => ReactNode;
  /** Buttons shown under a quote (approve / reject a pending one; answer a resident's refusal). */
  quoteActions?: (quote: Quote, detail: RequestDetail) => ReactNode;
  /** BR-38 buttons under the cost that waits for the resident (agree / disagree, or the owner's answer). */
  costActions?: (cost: PendingCost, detail: RequestDetail) => ReactNode;
}) {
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
      {detail && <DetailBody detail={detail} quoteActions={quoteActions} costActions={costActions} />}
    </Drawer>
  );
}

function DetailBody({ detail, quoteActions, costActions }: {
  detail: RequestDetail;
  quoteActions?: (quote: Quote, detail: RequestDetail) => ReactNode;
  costActions?: (cost: PendingCost, detail: RequestDetail) => ReactNode;
}) {
  const report = detail.attachments.filter((a) => a.stage === "Report");
  const current = detail.currentAssignment;
  const cost = pendingCost(detail);
  return (
    <>
      {cost && <CostConsentCallout cost={cost}>{costActions?.(cost, detail)}</CostConsentCallout>}
      <section>
        <h3 className="text-base font-bold text-slate-900">{detail.title}</h3>
        <ExpandableText text={detail.description} />
      </section>

      <InfoGrid
        items={[
          { label: t("Hạng mục"), value: categoryLabel(detail.category) },
          { label: t("Mức ưu tiên"), value: <PriorityBadge priority={detail.priority} /> },
          { label: t("Cư dân báo"), value: detail.resident.fullName },
          { label: t("Thời gian mong muốn"), value: formatDateTime(detail.preferredTime) },
          { label: t("Cập nhật lần cuối"), value: formatDateTime(detail.updatedAt) },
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

      <section>
        <SectionTitle>{t("Chẩn đoán AI (tham khảo)")}</SectionTitle>
        <AiDiagnosisCard diagnosis={detail.aiDiagnosis} />
      </section>

      <section>
        <SectionTitle>{t("Phân công hiện tại")}</SectionTitle>
        {current?.scheduleConflict && (
          <p role="alert" className="mb-2 rounded-xl border border-rose-200 bg-rose-50 p-3 text-xs text-rose-700">
            {t("Trùng lịch: kỹ thuật viên đã nhận việc khác vào giờ hẹn này nên không thể nhận việc này. Vui lòng giao cho kỹ thuật viên khác hoặc huỷ phân công để hẹn lại giờ.")}
          </p>
        )}
        {current ? <AssignmentCard assignment={current} /> : <p className="text-xs italic text-slate-500">{t("Chưa có kỹ thuật viên phụ trách.")}</p>}
      </section>

      {detail.quotes.length > 0 && (
        <section>
          <SectionTitle>{t("Báo giá của kỹ thuật viên (")}{detail.quotes.length})</SectionTitle>
          <div className="space-y-2">
            {detail.quotes.map((q) => <QuoteCard key={q.id} quote={q} costLimit={detail.assignments.find((a) => a.id === q.assignmentId)?.costLimit ?? null}
              inForce={quoteInForce(q, detail.quotes, detail.assignments.find((a) => a.id === q.assignmentId)?.status === "Active")}>
              {quoteActions ? quoteActions(q, detail) : null}
            </QuoteCard>)}
          </div>
        </section>
      )}

      {detail.assignments.length > 0 && (
        <section>
          <SectionTitle>{t("Lịch sử phân công (")}{detail.assignments.length})</SectionTitle>
          <ol className="divide-y divide-slate-100 overflow-hidden rounded-2xl border border-slate-200 bg-white">
            {detail.assignments.map((a) => (
              <li key={a.id} className={`flex items-center gap-3 px-3 py-2.5 text-xs ${a.status === "Active" ? "bg-brand-50/40" : ""}`}>
                <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-slate-100 text-[11px] font-bold text-slate-600">
                  {a.technicianName.split(" ").slice(-2).map((w) => w[0]).join("").toUpperCase()}
                </span>
                <div className="min-w-0 flex-1">
                  <div className="truncate font-semibold text-slate-900">{a.technicianName}</div>
                  <div className="text-[11px] text-slate-500">{t("Giao lúc")} {formatDateTime(a.assignedAt)}</div>
                </div>
                <span className={`shrink-0 rounded-full px-2 py-0.5 text-[10px] font-semibold ring-1 ${ASSIGNMENT_TONE[a.status]}`}>{ASSIGNMENT_LABEL[a.status]}</span>
                {a.taskProgress && <span className="hidden shrink-0 sm:inline"><ProgressBadge progress={a.taskProgress} /></span>}
              </li>
            ))}
          </ol>
        </section>
      )}

      {detail.assessment && (
        <section>
          <SectionTitle>{t("Đánh giá chi phí")}</SectionTitle>
          <AssessmentStatement assessment={detail.assessment} />
          <div className="mt-2 flex flex-wrap items-center gap-2 text-[11px] text-slate-500">
            {detail.assessment.shareStatus !== "None" && (
              <span className={`rounded-full px-2 py-0.5 font-semibold ring-1 ${SHARE_TONE[detail.assessment.shareStatus]}`}>{SHARE_STATUS_LABEL[detail.assessment.shareStatus]}</span>
            )}
            <span>{t("Đánh giá lúc")} {formatDateTime(detail.assessment.assessedAt)}</span>
            {detail.assessment.revisions > 0 && <span>• {t("đã đánh giá lại {0} lần", detail.assessment.revisions)}</span>}
            {detail.assessment.billedAt && <span>• {t("cộng vào khoản thu lúc {0}", formatDateTime(detail.assessment.billedAt))}</span>}
            {detail.assessment.settledAt && <span>• {t("thu lúc {0}", formatDateTime(detail.assessment.settledAt))}</span>}
          </div>
          {detail.assessment.settlementNote && <p className="mt-2 border-l-4 border-slate-200 pl-3 text-xs text-slate-700">{detail.assessment.settlementNote}</p>}
          {detail.assessment.residentNote && (
            <p className="mt-2 border-l-4 border-rose-300 pl-3 text-xs text-slate-700">
              <span className="text-[11px] font-semibold uppercase tracking-wide text-slate-400">{t("Ý kiến cư dân")}</span>
              <br />
              {detail.assessment.residentNote}
            </p>
          )}
        </section>
      )}

      <section>
        <SectionTitle>{t("Dòng thời gian xử lý")}</SectionTitle>
        <Timeline events={detail.timeline} requestId={detail.id} quotes={detail.quotes} assessment={detail.assessment} />
      </section>
    </>
  );
}

const QUOTE_STYLE: Record<Quote["status"], { accent: string; pill: string; Icon: LucideIcon }> = {
  Pending: { accent: "border-l-amber-400", pill: "bg-amber-50 text-amber-800 ring-amber-200", Icon: Clock },
  Approved: { accent: "border-l-emerald-500", pill: "bg-emerald-50 text-emerald-700 ring-emerald-200", Icon: CheckCircle2 },
  Rejected: { accent: "border-l-rose-500", pill: "bg-rose-50 text-rose-700 ring-rose-200", Icon: XCircle },
  Cancelled: { accent: "border-l-slate-300", pill: "bg-slate-100 text-slate-600 ring-slate-200", Icon: Ban },
};

/** One quote with its figures, the owner's decision and an optional limit warning. */
/**
 * BR-38: only the latest approved quote of an assignment is in force, and one still waiting for the resident lapses when
 * its assignment ends (reassigned or cancelled).
 */
export function quoteInForce(quote: Quote, quotes: Quote[], assignmentActive: boolean): boolean {
  if (quote.status !== "Approved") return true;
  const latest = quotes.filter((q) => q.assignmentId === quote.assignmentId && q.status === "Approved")
    .sort((a, b) => (a.decidedAt ?? "").localeCompare(b.decidedAt ?? "")).pop();
  if (latest?.id !== quote.id) return false;
  return assignmentActive || (quote.residentConsent !== "Pending" && quote.residentConsent !== "Disagreed");
}

export function QuoteCard({ quote, costLimit, inForce = true, children }: {
  quote: Quote; costLimit: number | null; inForce?: boolean; children?: ReactNode;
}) {
  const over = costLimit !== null && quote.totalCost > costLimit;
  const style = QUOTE_STYLE[quote.status];
  const materialPart = quote.totalCost > 0 ? Math.round((quote.materialCost / quote.totalCost) * 100) : 0;
  const decided = quote.decidedAt && quote.status !== "Cancelled";
  return (
    <div className={`rounded-2xl border border-l-4 border-slate-200 bg-white p-4 text-xs shadow-sm ${style.accent}`}>
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div>
          <div className="text-[10px] font-semibold uppercase tracking-wider text-slate-400">{t("Tổng báo giá")}</div>
          <div className="text-lg font-bold tabular-nums text-slate-900">{formatMoney(quote.totalCost)}</div>
        </div>
        <span className={`inline-flex items-center gap-1 rounded-full px-2.5 py-1 text-[11px] font-semibold ring-1 ${style.pill}`}>
          <style.Icon size={13} aria-hidden /> {QUOTE_STATUS_LABEL[quote.status]}
        </span>
      </div>

      <div className="mt-3 flex h-2 overflow-hidden rounded-full bg-slate-100" aria-hidden>
        <div className="bg-brand-500" style={{ width: `${materialPart}%` }} />
        <div className="bg-slate-400" style={{ width: `${quote.totalCost > 0 ? 100 - materialPart : 0}%` }} />
      </div>
      <div className="mt-1.5 flex flex-wrap justify-between gap-2 text-[11px] text-slate-600">
        <span className="flex items-center gap-1.5"><span className="h-2 w-2 rounded-full bg-brand-500" />{t("Vật tư")} <b className="tabular-nums text-slate-900">{formatMoney(quote.materialCost)}</b></span>
        <span className="flex items-center gap-1.5"><span className="h-2 w-2 rounded-full bg-slate-400" />{t("Tiền công")} <b className="tabular-nums text-slate-900">{formatMoney(quote.laborCost)}</b></span>
      </div>

      {quote.note && <p className="mt-3 whitespace-pre-line border-l-4 border-slate-200 pl-3 italic text-slate-700">{quote.note}</p>}
      {quote.status === "Approved" && quote.costParty && (
        <div className="mt-3 flex flex-wrap items-center justify-between gap-2 rounded-lg bg-slate-50 px-3 py-2 text-[11px] text-slate-700">
          <span>
            {COST_PARTY_LABEL[quote.costParty]}
            {(quote.residentShare ?? 0) > 0 && <> • {t("cư dân chịu")} <b className="tabular-nums text-slate-900">{formatMoney(quote.residentShare)}</b></>}
          </span>
          {!inForce ? (
            <span className="rounded-full bg-slate-100 px-2 py-0.5 font-semibold text-slate-500 ring-1 ring-slate-200">{t("Hết hiệu lực (đã thay thế)")}</span>
          ) : quote.residentConsent !== "NotNeeded" && (
            <span className={`rounded-full px-2 py-0.5 font-semibold ring-1 ${CONSENT_TONE[quote.residentConsent]}`}>
              {RESIDENT_CONSENT_LABEL[quote.residentConsent]}
            </span>
          )}
          {quote.residentNote && <span className="w-full italic text-slate-600">{t("Cư dân:")} “{quote.residentNote}”</span>}
        </div>
      )}
      {over && (
        <p className="mt-3 rounded-lg bg-amber-50 px-3 py-2 font-semibold text-amber-800">
          {t("Vượt hạn mức")} {formatMoney(costLimit)} ({formatMoney(quote.totalCost - (costLimit ?? 0))})
        </p>
      )}

      <div className="mt-3 space-y-0.5 border-t border-slate-100 pt-2 text-[11px] text-slate-500">
        <div>{t("Gửi bởi")} <b className="text-slate-900">{quote.submittedByName}</b> • {formatDateTime(quote.submittedAt)}</div>
        {decided && (
          <div>
            {quote.status === "Rejected" ? t("Từ chối bởi") : t("Duyệt bởi")} <b className="text-slate-900">{quote.decidedByName}</b> • {formatDateTime(quote.decidedAt)}
            {quote.decisionNote && <> — “{quote.decisionNote}”</>}
          </div>
        )}
      </div>
      {children && <div className="mt-3 flex flex-wrap gap-2">{children}</div>}
    </div>
  );
}

export function AssignmentCard({ assignment }: { assignment: Assignment }) {
  const finished = assignment.taskProgress === "Completed" || assignment.taskProgress === "Failed";
  return (
    <div className="rounded-2xl border border-slate-200 bg-white p-4 text-xs">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <div className="text-sm font-bold text-slate-900">{assignment.technicianName}</div>
          <div className="text-[11px] text-slate-500">{codeLabel(assignment.specialty)} • {assignment.technicianPhone}</div>
        </div>
        {assignment.taskProgress && <ProgressBadge progress={assignment.taskProgress} />}
      </div>
      <div className="mt-3 grid grid-cols-2 gap-2 text-[11px]">
        {(assignment.quoteRequired || assignment.costLimit != null) && (
          <div className="col-span-2 rounded-xl bg-amber-50 px-3 py-2 text-amber-800">
            {assignment.quoteRequired ? t("Yêu cầu báo giá được duyệt trước khi sửa") : t("Không bắt buộc báo giá")}
            {assignment.costLimit != null && <> {t("• Hạn mức")} <b>{formatMoney(assignment.costLimit)}</b></>}
          </div>
        )}
        <div><span className="text-slate-500">{t("Giao lúc:")} </span><b>{formatDateTime(assignment.assignedAt)}</b></div>
        <div><span className="text-slate-500">{t("Lịch hẹn:")} </span><b>{formatDateTime(assignment.scheduledAt)}</b></div>
        {assignment.note && <div className="col-span-2"><span className="text-slate-500">{t("Ghi chú giao việc:")} </span>{assignment.note}</div>}
      </div>
      {finished && (
        <div className={`mt-3 rounded-xl p-3 ${assignment.taskProgress === "Failed" ? "bg-rose-50" : "bg-brand-50"}`}>
          <div className="font-bold text-slate-900">{t("Kết quả:")} {assignment.result}</div>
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

const CONSENT_TONE: Record<Quote["residentConsent"], string> = {
  NotNeeded: "bg-slate-100 text-slate-600 ring-slate-200",
  Pending: "bg-amber-50 text-amber-800 ring-amber-200",
  Agreed: "bg-emerald-50 text-emerald-700 ring-emerald-200",
  Disagreed: "bg-rose-50 text-rose-700 ring-rose-200",
  OwnerDecided: "bg-slate-100 text-slate-700 ring-slate-200",
};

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

/** Banner at the top of the detail: what the resident is asked to pay and what happens next. */
function CostConsentCallout({ cost, children }: { cost: PendingCost; children?: ReactNode }) {
  const waiting = cost.state === "WaitingResident";
  return (
    <section className={`rounded-2xl border p-4 text-xs ${waiting ? "border-amber-200 bg-amber-50" : "border-rose-200 bg-rose-50"}`}>
      <div className="flex items-start gap-3">
        <HandCoins className={`mt-0.5 h-5 w-5 shrink-0 ${waiting ? "text-amber-700" : "text-rose-700"}`} aria-hidden />
        <div className="min-w-0 flex-1">
          <div className="text-sm font-bold text-slate-900">
            {cost.stage === "Quote"
              ? waiting ? t("Chờ cư dân đồng ý chi phí trước khi sửa") : t("Cư dân không đồng ý chi phí của báo giá")
              : waiting ? t("Chờ cư dân xác nhận chi phí sau khi sửa") : t("Cư dân phản đối chi phí đã đánh giá")}
          </div>
          <div className="mt-2.5 space-y-1 rounded-xl bg-white/70 p-3">
            <div className="flex items-center justify-between gap-3 text-sm font-bold text-slate-900">
              <span>{t("Cư dân chịu")}</span>
              <span className="tabular-nums">{formatMoney(cost.residentShare)}</span>
            </div>
            <div className="flex items-center justify-between gap-3 text-slate-600">
              <span>{t("Tổng chi phí")}</span>
              <span className="tabular-nums">{formatMoney(cost.totalCost)}</span>
            </div>
            {cost.totalCost > cost.residentShare && (
              <div className="flex items-center justify-between gap-3 text-slate-600">
                <span>{t("Chủ nhà chịu")}</span>
                <span className="tabular-nums">{formatMoney(cost.totalCost - cost.residentShare)}</span>
              </div>
            )}
          </div>
          {cost.residentNote && (
            <p className="mt-2.5 border-l-4 border-rose-300 pl-3 text-slate-700">
              <span className="text-[11px] font-semibold uppercase tracking-wide text-slate-400">{t("Lý do của cư dân")}</span>
              <br />
              {cost.residentNote}
            </p>
          )}
          {waiting && cost.deadline && (
            <p className="mt-1 text-[11px] text-slate-600">
              {cost.overdue
                ? t("Đã quá {0} ngày cư dân chưa trả lời: chủ nhà có thể tự quyết.", CONSENT_WAIT_DAYS)
                : t("Hạn trả lời: {0}. Sau hạn này chủ nhà có thể tự quyết.", formatDateTime(cost.deadline.toISOString()))}
            </p>
          )}
          {cost.stage === "Quote" && <p className="mt-1 text-[11px] text-slate-600">{t("Kỹ thuật viên chưa được bắt đầu sửa cho đến khi việc này được giải quyết.")}</p>}
          {children && <div className="mt-3 flex flex-wrap gap-2">{children}</div>}
        </div>
      </div>
    </section>
  );
}

const ASSIGNMENT_TONE: Record<Assignment["status"], string> = {
  Active: "bg-brand-50 text-brand-700 ring-brand-100",
  Reassigned: "bg-amber-50 text-amber-800 ring-amber-200",
  Cancelled: "bg-rose-50 text-rose-700 ring-rose-200",
  Completed: "bg-emerald-50 text-emerald-700 ring-emerald-200",
};

const SHARE_TONE: Record<string, string> = {
  Pending: "bg-amber-50 text-amber-800 ring-amber-200",
  Billed: "bg-brand-50 text-brand-700 ring-brand-100",
  Collected: "bg-emerald-50 text-emerald-700 ring-emerald-200",
  Waived: "bg-slate-100 text-slate-600 ring-slate-200",
  Awaiting: "bg-amber-50 text-amber-800 ring-amber-200",
  Disputed: "bg-rose-50 text-rose-700 ring-rose-200",
  Unagreed: "bg-slate-100 text-slate-700 ring-slate-200",
};
