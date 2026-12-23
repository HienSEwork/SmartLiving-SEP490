import { type Attachment, type FailureCode } from "../../domain/entities/maintenance";
import { AttachmentList, formatDateTime, summarizeFailure } from "./ui";
import { t } from "../../../../shared/i18n/language";

export interface PreviousRepairItem {
  technicianName: string;
  specialty: string;
  completedAt: string | null;
  failureCode: FailureCode | null;
  failureReason: string | null;
  result: string | null;
  attachments?: Attachment[];
}

/** Earlier visits that did not fix the problem, latest first: the reason, its note and the photos. */
export function PreviousRepairs({ repairs, requestId }: { repairs: PreviousRepairItem[]; requestId?: string }) {
  if (repairs.length === 0) return null;
  return (
    <section className="rounded-2xl border border-amber-200 bg-amber-50 p-4 text-xs text-amber-900">
      <h3 className="font-bold">{t("Lần sửa trước chưa thành công")}</h3>
      <ul className="mt-2 space-y-3">
        {[...repairs].reverse().map((r, index) => {
          const failure = summarizeFailure(r.failureReason ?? "—");
          return (
          <li key={`${r.completedAt}-${index}`} className={index > 0 ? "border-t border-amber-200 pt-3" : ""}>
            <div className="text-[13px] font-semibold">{failure.main}</div>
            {failure.quoted && <div className="mt-0.5">{t("Ghi chú:")} {failure.quoted}</div>}
            <div className="mt-0.5 text-[11px]">{r.technicianName} • {formatDateTime(r.completedAt)}</div>
            {requestId && r.attachments && r.attachments.length > 0 && (
              <div className="mt-2"><AttachmentList attachments={r.attachments} requestId={requestId} small /></div>
            )}
          </li>
          );
        })}
      </ul>
    </section>
  );
}
