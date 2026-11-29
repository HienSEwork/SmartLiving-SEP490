import { useEffect, useState, type ReactNode } from "react";
import { Ban, CheckCircle2, Clock, XCircle, type LucideIcon } from "lucide-react";
import {
  ASSIGNMENT_LABEL,
  COST_PARTY_LABEL,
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
export function RequestDetailDrawer({ load, reloadKey = 0, onClose, actions, quoteActions }: {
  load: () => Promise<RequestDetail>;
  reloadKey?: number;
  onClose: () => void;
  actions?: (detail: RequestDetail) => ReactNode;
  /** Buttons shown under a quote that is waiting for the owner (approve / reject). */
  quoteActions?: (quote: Quote, detail: RequestDetail) => ReactNode;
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
      {detail && <DetailBody detail={detail} quoteActions={quoteActions} />}
    </Drawer>
  );
}

function DetailBody({ detail, quoteActions }: { detail: RequestDetail; quoteActions?: (quote: Quote, detail: RequestDetail) => ReactNode }) {
  const report = detail.attachments.filter((a) => a.stage === "Report");
  const current = detail.currentAssignment;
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
          { label: t("Cư dân báo"), value: detail.resident.fullName },
          { label: t("Thời gian mong muốn"), value: formatDateTime(detail.preferredTime) },
          { label: t("Cập nhật lần cuối"), value: formatDateTime(detail.updatedAt) },
          // Shown only once they happen, instead of an empty "— / —".
          ...(detail.completedAt ? [{ label: t("Ngày hoàn thành"), value: formatDateTime(detail.completedAt) }] : []),
          ...(detail.closedAt ? [{ label: t("Ngày đóng hồ sơ"), value: formatDateTime(detail.closedAt) }] : []),
          ...(detail.cancelReason ? [{ label: t("Lý do huỷ"), value: detail.cancelReason }] : []),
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
        {current ? <AssignmentCard assignment={current} /> : <p className="text-xs italic text-slate-500">{t("Chưa có kỹ thuật viên phụ trách.")}</p>}
      </section>

      {detail.quotes.length > 0 && (
        <section>
          <SectionTitle>{t("Báo giá của kỹ thuật viên (")}{detail.quotes.length})</SectionTitle>
          <div className="space-y-2">
            {detail.quotes.map((q) => <QuoteCard key={q.id} quote={q} costLimit={detail.assignments.find((a) => a.id === q.assignmentId)?.costLimit ?? null}>
              {q.status === "Pending" && quoteActions ? quoteActions(q, detail) : null}
            </QuoteCard>)}
          </div>
        </section>
      )}

      {detail.assignments.length > 0 && (
        <section>
          <SectionTitle>{t("Lịch sử phân công (")}{detail.assignments.length})</SectionTitle>
          <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-50 text-[10px] font-bold uppercase tracking-wider text-slate-500">
                <tr>
                  <th className="px-3 py-2">{t("Kỹ thuật viên")}</th>
                  <th className="px-3 py-2">{t("Giao lúc")}</th>
                  <th className="px-3 py-2">{t("Phân công")}</th>
                  <th className="px-3 py-2">{t("Công việc")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200">
                {detail.assignments.map((a) => (
                  <tr key={a.id}>
                    <td className="px-3 py-2 font-semibold text-slate-900">{a.technicianName}</td>
                    <td className="px-3 py-2 text-slate-500">{formatDateTime(a.assignedAt)}</td>
                    <td className="px-3 py-2">{ASSIGNMENT_LABEL[a.status]}</td>
                    <td className="px-3 py-2">{a.taskProgress ? <ProgressBadge progress={a.taskProgress} /> : "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}

      {detail.assessment && (
        <section>
          <SectionTitle>{t("Đánh giá chi phí")}</SectionTitle>
          <InfoGrid
            items={[
              { label: t("Bên chịu chi phí"), value: COST_PARTY_LABEL[detail.assessment.costParty] },
              ...(detail.assessment.materialCost != null && detail.assessment.laborCost != null
                ? [
                    { label: t("Tiền vật tư (đã duyệt)"), value: formatMoney(detail.assessment.materialCost) },
                    { label: t("Tiền công thợ"), value: formatMoney(detail.assessment.laborCost) },
                  ]
                : []),
              { label: t("Tổng chi phí"), value: formatMoney(detail.assessment.totalCost) },
              { label: t("Cư dân chịu"), value: formatMoney(detail.assessment.residentShare) },
              ...(detail.assessment.shareStatus !== "None"
                ? [{
                    label: t("Thu phần cư dân chịu"),
                    value: `${SHARE_STATUS_LABEL[detail.assessment.shareStatus]}${detail.assessment.billedAt ? t(" (cộng vào khoản thu lúc {0})", formatDateTime(detail.assessment.billedAt)) : ""}${detail.assessment.settledAt ? t(" • thu lúc {0}", formatDateTime(detail.assessment.settledAt)) : ""}${detail.assessment.settlementNote ? ` • ${detail.assessment.settlementNote}` : ""}`,
                  }]
                : []),
              { label: t("Đánh giá lúc"), value: formatDateTime(detail.assessment.assessedAt) },
              ...(detail.assessment.note ? [{ label: t("Ghi chú"), value: detail.assessment.note }] : []),
            ]}
          />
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
export function QuoteCard({ quote, costLimit, children }: { quote: Quote; costLimit: number | null; children?: ReactNode }) {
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
