import { useEffect, useMemo, useState } from "react";
import type { AssignBody } from "../../data/datasources/maintenanceApi";
import {
  AVAILABILITY_LABEL,
  CATEGORIES,
  COST_PARTY_LABEL,
  IMAGE_RULES,
  PRIORITY_LABEL,
  categoryLabel,
  describeError,
  type AssessmentForm,
  type CompleteForm,
  type CostParty,
  type CostShareForm,
  type Priority,
  type Quote,
  type QuoteForm,
  type ReportableRoom,
  type RequestDetail,
  type RequestForm,
  type TechnicianOption,
} from "../../domain/entities/maintenance";
import {
  AttachmentThumb,
  Button,
  ErrorBanner,
  Field,
  ImageLightbox,
  ImagePicker,
  Loading,
  Modal,
  formatMoney,
  inputClass,
  localInputToIso,
  parseApiDate,
  useMaintenanceApi,
} from "./ui";
import { codeLabel } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

/** Runs `action`, keeps the modal open and shows the API error when it fails. */
function useSubmit() {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const run = async (action: () => Promise<void>) => {
    setBusy(true);
    setError(null);
    try {
      await action();
    } catch (e) {
      setError(describeError(e));
    } finally {
      setBusy(false);
    }
  };
  return { busy, error, setError, run };
}

/** Converts an API date to the value of `<input type="datetime-local">`. */
function toLocalInput(value: string | null | undefined): string {
  const date = parseApiDate(value);
  if (!date) return "";
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

// ------------------------------------------------------------------ FE-11 appointment time
/** Same rules as the server: 2 hours of work plus 30 minutes to travel and rest, so appointments start 2h30 apart. */
const BOOKED_MS = 150 * 60 * 1000;
/** Working hours: appointments start from 07:00 to 19:30; urgent work may also start in the evening until 21:30. */
const FIRST_SLOT = 7 * 60;
const LAST_SLOT = 19 * 60 + 30;
const LAST_URGENT_SLOT = 21 * 60 + 30;

const pad2 = (n: number) => String(n).padStart(2, "0");
const dayKey = (date: Date) => `${date.getFullYear()}-${pad2(date.getMonth() + 1)}-${pad2(date.getDate())}`;

/**
 * Appointment picker: a day, then a 30-minute slot. Slots in the past and slots that overlap work the technician has
 * already accepted (with this or any other owner) are locked. Urgent requests also get evening slots. The value is a
 * `datetime-local` string, or "" for none.
 */
function ScheduleField({ technicianId, urgent, value, onChange }: {
  technicianId: string; urgent: boolean; value: string; onChange: (value: string) => void;
}) {
  const api = useMaintenanceApi();
  const [day, setDay] = useState(value ? value.slice(0, 10) : "");
  const [busy, setBusy] = useState<{ start: number; end: number }[] | null>(null);
  const [loadError, setLoadError] = useState("");

  useEffect(() => {
    if (!technicianId || !day) {
      setBusy(null);
      return;
    }
    let cancelled = false;
    setBusy(null);
    setLoadError("");
    const from = new Date(`${day}T00:00`);
    const to = new Date(from.getTime() + 24 * 60 * 60 * 1000);
    api.technicianBusySlots(technicianId, from, to)
      .then((rows) => !cancelled && setBusy(rows.map((row) => ({
        start: parseApiDate(row.start)?.getTime() ?? 0,
        end: parseApiDate(row.end)?.getTime() ?? 0,
      }))))
      .catch((e) => {
        if (cancelled) return;
        setBusy([]);
        setLoadError(describeError(e));
      });
    return () => {
      cancelled = true;
    };
  }, [api, technicianId, day]);

  const slots = useMemo(() => {
    if (!day) return [];
    const list: { value: string; label: string; at: number; evening: boolean }[] = [];
    for (let minutes = FIRST_SLOT; minutes <= (urgent ? LAST_URGENT_SLOT : LAST_SLOT); minutes += 30) {
      const label = `${pad2(Math.floor(minutes / 60))}:${pad2(minutes % 60)}`;
      list.push({ value: `${day}T${label}`, label, at: new Date(`${day}T${label}`).getTime(), evening: minutes > LAST_SLOT });
    }
    return list;
  }, [day, urgent]);

  // The busy slot already includes the rest after the work; a new appointment must also end (with its rest) before it.
  const locked = (at: number) => busy?.some((b) => at > b.start - BOOKED_MS && at < b.end) ?? false;
  const past = (at: number) => at <= Date.now();

  // Another technician or fresh data can lock the time already chosen.
  useEffect(() => {
    if (!value || busy === null) return;
    const at = new Date(value).getTime();
    if (busy.some((b) => at > b.start - BOOKED_MS && at < b.end)) onChange("");
  }, [busy, value, onChange]);

  return (
    <div>
      <span className="text-xs font-bold text-slate-900">{t("Lịch hẹn")}</span>
      <p className="text-[11px] text-slate-500">
        {t("Không bắt buộc. Giờ làm việc từ 07:00 đến 19:30. Mỗi lịch hẹn tính 2 giờ làm và 30 phút nghỉ; giờ bị khoá là giờ đã qua hoặc trùng với việc kỹ thuật viên đã nhận.")}
      </p>
      {urgent && (
        <p className="mt-1 text-[11px] text-amber-700">
          {t("Việc khẩn cấp được hẹn thêm buổi tối đến 21:30 (ô màu cam). Kỹ thuật viên có thể không nhận việc ngoài giờ.")}
        </p>
      )}
      <div className="mt-1 flex items-center gap-2">
        <input type="date" className={`${inputClass} max-w-[12rem]`} min={dayKey(new Date())} value={day}
          onChange={(e) => { setDay(e.target.value); onChange(""); }} aria-label={t("Ngày hẹn")} />
        {value && <Button size="sm" variant="secondary" onClick={() => onChange("")}>{t("Bỏ chọn giờ")}</Button>}
      </div>
      {loadError && <p role="alert" className="mt-2 text-[11px] text-rose-600">{loadError}</p>}
      {!technicianId ? (
        <p className="mt-2 text-[11px] text-slate-500">{t("Chọn kỹ thuật viên để xem các giờ còn trống.")}</p>
      ) : !day ? (
        <p className="mt-2 text-[11px] text-slate-500">{t("Chọn ngày để xem các giờ còn trống.")}</p>
      ) : busy === null ? (
        <Loading text={t("Đang tải lịch của kỹ thuật viên...")} />
      ) : (
        <div className="mt-2 grid grid-cols-4 gap-1.5 sm:grid-cols-7" role="radiogroup" aria-label={t("Giờ hẹn")}>
          {slots.map((slot) => {
            const isLocked = locked(slot.at);
            const disabled = isLocked || past(slot.at);
            const selected = value === slot.value;
            return (
              <button key={slot.value} type="button" role="radio" aria-checked={selected} disabled={disabled}
                title={isLocked ? t("Kỹ thuật viên đã có lịch hẹn vào giờ này") : slot.evening ? t("Ngoài giờ làm việc") : undefined}
                onClick={() => onChange(selected ? "" : slot.value)}
                className={`rounded-lg border px-2 py-1.5 text-[11px] font-bold transition-colors ${
                  selected ? "border-brand-600 bg-brand-600 text-white"
                    : isLocked ? "cursor-not-allowed border-rose-200 bg-rose-50 text-rose-400 line-through"
                      : disabled ? "cursor-not-allowed border-slate-200 bg-slate-50 text-slate-300"
                        : slot.evening ? "border-amber-300 bg-amber-50 text-amber-800 hover:border-amber-500"
                          : "border-slate-200 text-slate-700 hover:border-brand-600"}`}>
                {slot.label}
              </button>
            );
          })}
        </div>
      )}
    </div>
  );
}

// ------------------------------------------------------------------ FE-11 assign / reassign (UC-51 … UC-53)
export function AssignModal({ request, mode, currentTechnicianId, initialQuoteRequired = false, initialCostLimit = null, onClose, onSubmit }: {
  request: { requestNo: string; title: string; roomCode: string; category: string; priority: Priority };
  mode: "assign" | "reassign";
  currentTechnicianId?: string;
  /** Reassigning pre-fills the settings of the assignment being replaced. */
  initialQuoteRequired?: boolean;
  initialCostLimit?: number | null;
  onClose: () => void;
  onSubmit: (body: AssignBody & { reason?: string }) => Promise<void>;
}) {
  const api = useMaintenanceApi();
  const [specialty, setSpecialty] = useState("");
  const [technicians, setTechnicians] = useState<TechnicianOption[] | null>(null);
  const [technicianId, setTechnicianId] = useState("");
  const [scheduledAt, setScheduledAt] = useState("");
  const [note, setNote] = useState("");
  const [reason, setReason] = useState("");
  const [quoteRequired, setQuoteRequired] = useState(initialQuoteRequired);
  const [costLimit, setCostLimit] = useState(initialCostLimit === null ? "" : String(initialCostLimit));
  const { busy, error, setError, run } = useSubmit();

  useEffect(() => {
    let cancelled = false;
    setTechnicians(null);
    const timer = window.setTimeout(() => {
      api.availableTechnicians(specialty.trim() || undefined)
        .then((list) => !cancelled && setTechnicians(list))
        .catch((e) => {
          if (cancelled) return;
          setTechnicians([]);
          setError(describeError(e));
        });
    }, 250);
    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [api, specialty, setError]);

  const submit = () => {
    if (!technicianId) {
      setError(t("Vui lòng chọn một kỹ thuật viên."));
      return;
    }
    if (costLimit !== "" && !(Number(costLimit) >= 0)) {
      setError(t("Hạn mức chi phí phải là số không âm."));
      return;
    }
    void run(() =>
      onSubmit({
        technicianId,
        scheduledAt: localInputToIso(scheduledAt),
        note: note.trim(),
        reason: reason.trim(),
        quoteRequired,
        costLimit: costLimit === "" ? null : Number(costLimit),
      }),
    );
  };

  return (
    <Modal
      wide
      title={mode === "assign" ? t("Phân công kỹ thuật viên") : t("Giao lại cho kỹ thuật viên khác")}
      subtitle={t("{0} • Phòng {1} • {2}", request.requestNo, request.roomCode, request.title)}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
          <Button busy={busy} onClick={submit}>
            {mode === "assign" ? t("Giao việc") : t("Xác nhận giao lại")}
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        <ErrorBanner message={error} onClose={() => setError(null)} />
        <Field label={t("Lọc theo chuyên môn")} hint={t("Chỉ hiển thị kỹ thuật viên đang hoạt động và sẵn sàng nhận việc. Hạng mục của yêu cầu: {0}.", categoryLabel(request.category))}>
          <input className={inputClass} value={specialty} onChange={(e) => setSpecialty(e.target.value)} placeholder={t("VD: điện, nước…")} />
        </Field>

        <div>
          <span className="text-xs font-bold text-slate-900">{t("Chọn kỹ thuật viên")} <span className="text-rose-500">*</span></span>
          {technicians === null ? (
            <Loading text={t("Đang tải kỹ thuật viên sẵn sàng...")} />
          ) : technicians.length === 0 ? (
            <p className="mt-2 rounded-xl border border-dashed border-slate-300 p-4 text-center text-xs text-slate-500">
              {t("Không có kỹ thuật viên nào sẵn sàng. Hãy kiểm tra trang Kỹ thuật viên hoặc nhờ kỹ thuật viên chuyển sang “Sẵn sàng”.")}
            </p>
          ) : (
            <div className="mt-2 grid max-h-64 gap-2 overflow-y-auto pr-1">
              {technicians.map((row) => {
                const isCurrent = row.id === currentTechnicianId;
                return (
                  <label
                    key={row.id}
                    className={`flex cursor-pointer items-center justify-between gap-3 rounded-2xl border p-3 text-xs transition-all ${
                      technicianId === row.id ? "border-brand-600 bg-brand-50" : "border-slate-200 hover:bg-slate-50"
                    } ${isCurrent ? "cursor-not-allowed opacity-50" : ""}`}
                  >
                    <span className="flex items-center gap-3">
                      <input type="radio" name="technician" disabled={isCurrent} checked={technicianId === row.id} onChange={() => setTechnicianId(row.id)} className="accent-brand-600" />
                      <span>
                        <span className="block font-bold text-slate-900">{row.fullName}{isCurrent && t(" (đang phụ trách)")}</span>
                        <span className="text-[11px] text-slate-500">{codeLabel(row.specialty)} • {row.phone}</span>
                      </span>
                    </span>
                    <span className="text-right text-[11px]">
                      <span className="block font-bold text-emerald-700">{AVAILABILITY_LABEL[row.availability]}</span>
                      <span className="text-slate-500">{row.openTaskCount} {t("việc đang mở")}</span>
                    </span>
                  </label>
                );
              })}
            </div>
          )}
        </div>

        <ScheduleField technicianId={technicianId} urgent={request.priority === "Urgent"} value={scheduledAt} onChange={setScheduledAt} />
        <Field label={t("Ghi chú cho kỹ thuật viên")}>
          <input className={inputClass} maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} placeholder="VD: Mang theo ron 21mm" />
        </Field>
        <div className="rounded-2xl border border-slate-200 bg-slate-50 p-4">
          <label className="flex cursor-pointer items-start gap-3 text-xs">
            <input type="checkbox" checked={quoteRequired} onChange={(e) => setQuoteRequired(e.target.checked)} className="mt-0.5 accent-brand-600" />
            <span>
              <span className="block font-bold text-slate-900">{t("Yêu cầu báo giá trước khi sửa")}</span>
              <span className="text-[11px] text-slate-500">
                {t("Kỹ thuật viên phải gửi báo giá và được bạn duyệt mới được cập nhật tiến độ hoặc hoàn thành. Nên bật với việc cần thay vật tư hoặc tốn công.")}
              </span>
            </span>
          </label>
          <div className="mt-3">
            <Field label={t("Hạn mức chi phí (đ)")} hint={t("Không bắt buộc. Kỹ thuật viên thấy mức này; báo giá vượt hạn mức sẽ được cảnh báo cho bạn.")}>
              <input type="number" min={0} step={1000} className={inputClass} value={costLimit} onChange={(e) => setCostLimit(e.target.value)} placeholder="VD: 300000" />
            </Field>
          </div>
        </div>
        {mode === "reassign" && (
          <Field label={t("Lý do giao lại")}>
            <input className={inputClass} maxLength={300} value={reason} onChange={(e) => setReason(e.target.value)} placeholder={t("VD: Kỹ thuật viên cũ bận đột xuất")} />
          </Field>
        )}
      </div>
    </Modal>
  );
}

// ------------------------------------------------------------------ generic confirm with reason
export function ReasonModal({ title, subtitle, label, confirmText, danger, required, onClose, onSubmit }: {
  title: string;
  subtitle?: string;
  label: string;
  confirmText: string;
  danger?: boolean;
  required?: boolean;
  onClose: () => void;
  onSubmit: (reason: string) => Promise<void>;
}) {
  const [reason, setReason] = useState("");
  const { busy, error, setError, run } = useSubmit();
  const submit = () => {
    if (required && !reason.trim()) {
      setError(t("Vui lòng nhập nội dung."));
      return;
    }
    void run(() => onSubmit(reason.trim()));
  };
  return (
    <Modal
      title={title}
      subtitle={subtitle}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Đóng")}</Button>
          <Button variant={danger ? "danger" : "primary"} busy={busy} onClick={submit}>{confirmText}</Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      <Field label={label} required={required}>
        <textarea rows={3} maxLength={300} className={inputClass} value={reason} onChange={(e) => setReason(e.target.value)} />
      </Field>
    </Modal>
  );
}

// ------------------------------------------------------------------ FE-11 owner corrects the priority
export function PriorityModal({ requestNo, current, onClose, onSubmit }: {
  requestNo: string;
  current: Priority;
  onClose: () => void;
  onSubmit: (priority: Priority) => Promise<void>;
}) {
  const [priority, setPriority] = useState<Priority>(current);
  const { busy, error, setError, run } = useSubmit();
  return (
    <Modal
      title={t("Đổi mức ưu tiên")}
      subtitle={requestNo}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
          <Button busy={busy} onClick={() => void run(() => onSubmit(priority))}>{t("Lưu")}</Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
        {(["Urgent", "High", "Medium", "Low"] as Priority[]).map((p) => (
          <button
            key={p}
            type="button"
            onClick={() => setPriority(p)}
            className={`rounded-xl border p-2.5 text-xs font-bold ${priority === p ? "border-brand-600 bg-brand-50 text-brand-700" : "border-slate-300 text-slate-500 hover:bg-slate-50"}`}
          >
            {PRIORITY_LABEL[p]}
          </button>
        ))}
      </div>
      <p className="text-[11px] text-slate-500">{t("Nâng lên Cao hoặc Khẩn cấp sẽ gửi cảnh báo khẩn như một yêu cầu khẩn mới.")}</p>
    </Modal>
  );
}

// ------------------------------------------------------------------ FE-11 quote approval with cost share (BR-38)
/**
 * Approve a quote (`mode="approve"`) saying who pays, or change the split once after the resident disagreed (`"revise"`).
 * A resident share waits for the resident's agreement; urgent work may start first.
 */
export function CostShareModal({ quote, requestNo, mode, onClose, onSubmit }: {
  quote: Quote;
  requestNo: string;
  mode: "approve" | "revise";
  onClose: () => void;
  onSubmit: (share: CostShareForm, note: string) => Promise<void>;
}) {
  const [costParty, setCostParty] = useState<CostParty>(mode === "revise" ? quote.costParty ?? "Owner" : "Owner");
  const [residentShare, setResidentShare] = useState(mode === "revise" && quote.costParty === "Shared" && quote.residentShare ? String(quote.residentShare) : "");
  const [proceedNow, setProceedNow] = useState(false);
  const [note, setNote] = useState("");
  const { busy, error, setError, run } = useSubmit();
  const share = costParty === "Owner" ? 0 : costParty === "Resident" ? quote.totalCost : Number(residentShare || 0);

  const submit = () => {
    if (costParty === "Shared" && !(share > 0 && share < quote.totalCost)) {
      setError(t("Phần cư dân chịu phải lớn hơn 0 và nhỏ hơn tổng báo giá."));
      return;
    }
    void run(() => onSubmit({ costParty, residentShare: costParty === "Shared" ? share : undefined, proceedNow }, note.trim()));
  };

  return (
    <Modal
      title={mode === "approve" ? t("Duyệt báo giá") : t("Điều chỉnh phần cư dân chịu (lần cuối)")}
      subtitle={`${requestNo} • ${formatMoney(quote.totalCost)}`}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
          <Button busy={busy} onClick={submit}>
            {share > 0 && !proceedNow ? t("Duyệt và gửi cư dân đồng ý") : mode === "approve" ? t("Duyệt báo giá") : t("Lưu")}
          </Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      {mode === "revise" && quote.residentNote && (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 p-3 text-xs text-rose-800">
          {t("Cư dân không đồng ý:")} “{quote.residentNote}”. {t("Bạn chỉ được điều chỉnh 1 lần.")}
        </div>
      )}
      <div>
        <span className="text-xs font-bold text-slate-900">{t("Ai trả chi phí sửa chữa?")} <span className="text-rose-500">*</span></span>
        <div className="mt-2 grid grid-cols-3 gap-2">
          {(["Owner", "Resident", "Shared"] as CostParty[]).map((party) => (
            <button
              key={party}
              type="button"
              onClick={() => setCostParty(party)}
              className={`rounded-xl border p-2.5 text-xs font-bold ${costParty === party ? "border-brand-600 bg-brand-50 text-brand-700" : "border-slate-300 text-slate-500 hover:bg-slate-50"}`}
            >
              {COST_PARTY_LABEL[party]}
            </button>
          ))}
        </div>
      </div>
      {costParty === "Shared" && (
        <Field label={t("Phần cư dân chịu (đ)")} required hint={t("Lớn hơn 0 và nhỏ hơn tổng báo giá.")}>
          <input type="number" min={0} step={1000} className={inputClass} value={residentShare} onChange={(e) => setResidentShare(e.target.value)} />
        </Field>
      )}
      <div className="rounded-2xl border border-slate-200 p-3 text-xs">
        {t("Cư dân chịu")} <b className="text-rose-700">{formatMoney(Number.isFinite(share) ? share : 0)}</b> {t("• chủ nhà chịu")}{" "}
        <b>{formatMoney(Number.isFinite(quote.totalCost - share) ? quote.totalCost - share : 0)}</b>
      </div>
      {share > 0 && mode === "approve" && (
        <label className="flex items-start gap-2 rounded-2xl bg-amber-50 p-3 text-xs text-amber-900">
          <input type="checkbox" className="mt-0.5" checked={proceedNow} onChange={(e) => setProceedNow(e.target.checked)} />
          <span>
            <b>{t("Việc khẩn cấp: cho sửa ngay")}</b> — {t("không chờ cư dân đồng ý trước; cư dân sẽ xác nhận chi phí sau khi sửa.")}
          </span>
        </label>
      )}
      {share > 0 && !proceedNow && (
        <p className="text-[11px] text-slate-500">{t("Kỹ thuật viên chỉ được bắt đầu sửa khi cư dân đồng ý. Cư dân có 3 ngày để trả lời.")}</p>
      )}
      {mode === "revise" && (
        <Field label={t("Ghi chú cho cư dân")}>
          <textarea rows={2} maxLength={300} className={inputClass} value={note} onChange={(e) => setNote(e.target.value)} />
        </Field>
      )}
    </Modal>
  );
}

// ------------------------------------------------------------------ FE-13 assessment (UC-64)
export function AssessmentModal({ detail, onClose, onSubmit }: {
  detail: RequestDetail;
  onClose: () => void;
  onSubmit: (input: AssessmentForm) => Promise<void>;
}) {
  const completed = [...detail.assignments].reverse().find((a) => a.status === "Completed");
  // Both amounts default to the approved quote of the completed assignment (older records may carry the technician's figures).
  const approved = [...detail.quotes].reverse().find((q) => q.assignmentId === completed?.id && q.status === "Approved");
  // A re-assessment after a dispute (BR-38) starts from the disputed figures.
  const previous = detail.assessment;
  const startMaterial = previous?.materialCost ?? approved?.materialCost ?? completed?.materialCost ?? 0;
  const startLabor = previous?.laborCost ?? approved?.laborCost ?? completed?.laborCost ?? 0;
  // What the resident agreed to pay before the repair; a larger share waits for their confirmation.
  const agreed = [...detail.quotes].reverse().find((q) => q.assignmentId === completed?.id && q.status === "Approved" && q.residentConsent === "Agreed");
  const agreedShare = agreed?.residentShare ?? 0;
  const [costParty, setCostParty] = useState<CostParty>(previous?.costParty ?? approved?.costParty ?? "Owner");
  const [materialCost, setMaterialCost] = useState(String(startMaterial));
  const [laborCost, setLaborCost] = useState(startLabor ? String(startLabor) : "");
  const [residentShare, setResidentShare] = useState(
    previous?.costParty === "Shared" ? String(previous.residentShare) : approved?.costParty === "Shared" && approved.residentShare ? String(approved.residentShare) : "",
  );
  const [note, setNote] = useState("");
  const { busy, error, setError, run } = useSubmit();

  const material = materialCost === "" ? 0 : Number(materialCost);
  const labor = laborCost === "" ? 0 : Number(laborCost);
  const total = material + labor;
  const share = costParty === "Owner" ? 0 : costParty === "Resident" ? total : Number(residentShare || 0);

  const differs = !!approved && (material !== approved.materialCost || labor !== approved.laborCost);
  const needsConfirmation = share > agreedShare;
  const submit = () => {
    if (differs && !note.trim()) {
      setError(t("Số tiền khác báo giá đã duyệt: vui lòng ghi chú lý do để hai bên đối chiếu."));
      return;
    }
    void run(() =>
      onSubmit({
        costParty,
        materialCost: material,
        laborCost: labor,
        residentShare: costParty === "Shared" && residentShare !== "" ? Number(residentShare) : undefined,
        note: note.trim(),
      }),
    );
  };

  return (
    <Modal
      title={previous ? t("Đánh giá lại chi phí (lần cuối)") : t("Đánh giá chi phí sửa chữa")}
      subtitle={`${detail.requestNo} • ${detail.title}`}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
          <Button busy={busy} onClick={submit}>{needsConfirmation ? t("Gửi cư dân xác nhận") : t("Lưu và đóng hồ sơ")}</Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      {previous?.residentNote && (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 p-3 text-xs text-rose-800">
          {t("Cư dân phản đối khoản")} <b>{formatMoney(previous.residentShare)}</b>: “{previous.residentNote}”. {t("Bạn chỉ được đánh giá lại 1 lần.")}
        </div>
      )}
      <div className="rounded-2xl bg-slate-50 p-3 text-xs text-slate-500">
        {approved ? (
          <>
            {t("Báo giá đã duyệt")}{completed ? <> {t("của")} <b className="text-slate-900">{completed.technicianName}</b></> : ""}{t(": vật tư")}{" "}
            <b className="text-slate-900">{formatMoney(approved.materialCost)}</b> {t("+ công")}{" "}
            <b className="text-slate-900">{formatMoney(approved.laborCost)}</b> = <b className="text-slate-900">{formatMoney(approved.totalCost)}</b>{t(". Số bên dưới mặc định theo báo giá; nếu sửa thì phải ghi chú lý do.")}
          </>
        ) : (
          <>{t("Hồ sơ này chưa có báo giá được duyệt. Hãy nhập tiền vật tư và tiền công theo thoả thuận với kỹ thuật viên (có thể đối chiếu ảnh hoá đơn trong nhật ký).")}</>
        )}
      </div>
      <div>
        <span className="text-xs font-bold text-slate-900">{t("Bên chịu chi phí")} <span className="text-rose-500">*</span></span>
        <div className="mt-2 grid grid-cols-3 gap-2">
          {(["Owner", "Resident", "Shared"] as CostParty[]).map((party) => (
            <button
              key={party}
              type="button"
              onClick={() => setCostParty(party)}
              className={`rounded-xl border p-2.5 text-xs font-bold ${costParty === party ? "border-brand-600 bg-brand-50 text-brand-700" : "border-slate-300 text-slate-500 hover:bg-slate-50"}`}
            >
              {COST_PARTY_LABEL[party]}
            </button>
          ))}
        </div>
      </div>
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <Field label={t("Tiền vật tư (đ)")} hint={approved ? t("Mặc định theo báo giá đã duyệt.") : t("Vật tư đã dùng, đối chiếu hoá đơn.")}>
          <input type="number" min={0} step={1000} className={inputClass} value={materialCost} onChange={(e) => setMaterialCost(e.target.value)} />
        </Field>
        <Field label={t("Tiền công thợ (đ)")} hint={t("Không bắt buộc, để trống nếu không tính công.")}>
          <input type="number" min={0} step={1000} className={inputClass} value={laborCost} onChange={(e) => setLaborCost(e.target.value)} placeholder="0" />
        </Field>
        {costParty === "Shared" && (
          <Field label={t("Phần cư dân chịu (đ)")} required hint={t("Lớn hơn 0 và nhỏ hơn tổng chi phí.")}>
            <input type="number" min={0} step={1000} className={inputClass} value={residentShare} onChange={(e) => setResidentShare(e.target.value)} />
          </Field>
        )}
      </div>
      <Field label={t("Ghi chú")} required={differs} hint={differs ? t("Bắt buộc vì số tiền khác báo giá đã duyệt.") : undefined}>
        <textarea rows={2} maxLength={300} className={inputClass} value={note} onChange={(e) => setNote(e.target.value)} placeholder={t("VD: Hư hỏng do hao mòn tự nhiên")} />
      </Field>
      <div className="rounded-2xl border border-slate-200 p-3 text-xs">
        {t("Xem trước: vật tư")} {formatMoney(Number.isFinite(material) ? material : 0)} {t("+ công")} {formatMoney(Number.isFinite(labor) ? labor : 0)} {t("= tổng")}{" "}
        <b>{formatMoney(Number.isFinite(total) ? total : 0)}</b> {t("• cư dân chịu")}{" "}
        <b className="text-rose-700">{formatMoney(Number.isFinite(share) ? share : 0)}</b> {t("• chủ nhà chịu")}{" "}
        <b>{formatMoney(Number.isFinite(total - share) ? total - share : 0)}</b>
      </div>
      <p className={`rounded-2xl p-3 text-xs ${needsConfirmation ? "bg-amber-50 text-amber-800" : "bg-emerald-50 text-emerald-800"}`}>
        {needsConfirmation
          ? t("Cư dân đã đồng ý trước khi sửa: {0}. Phần cư dân chịu cao hơn mức này nên hồ sơ sẽ chờ cư dân xác nhận (tối đa 3 ngày) rồi mới đóng.", formatMoney(agreedShare))
          : t("Phần cư dân chịu không vượt mức đã đồng ý: hồ sơ sẽ đóng ngay.")}
      </p>
    </Modal>
  );
}

// ------------------------------------------------------------------ FE-10 create / edit (UC-45, UC-48)
export function RequestFormModal({ initial, onClose, onSubmit }: {
  initial?: RequestDetail;
  onClose: () => void;
  onSubmit: (input: RequestForm, images: File[]) => Promise<void>;
}) {
  const api = useMaintenanceApi();
  const editing = !!initial;
  const [category, setCategory] = useState(initial?.category ?? "Electrical");
  const [title, setTitle] = useState(initial?.title ?? "");
  const [description, setDescription] = useState(initial?.description ?? "");
  const [priority, setPriority] = useState<Priority>(initial?.priority ?? "Medium");
  const [preferredTime, setPreferredTime] = useState(toLocalInput(initial?.preferredTime));
  const [aiDiagnosisId, setAiDiagnosisId] = useState("");
  const [images, setImages] = useState<File[]>([]);
  const { busy, error, setError, run } = useSubmit();
  const categories = CATEGORIES.some((c) => c.value === category) ? CATEGORIES : [{ value: category, label: category }, ...CATEGORIES];

  // UC-45 / BR-08: the request is filed against a room the resident currently occupies.
  const [rooms, setRooms] = useState<ReportableRoom[] | null>(editing ? [] : null);
  const [roomId, setRoomId] = useState("");
  useEffect(() => {
    if (editing) return;
    let cancelled = false;
    api.reportableRooms()
      .then((list) => {
        if (cancelled) return;
        setRooms(list);
        if (list.length === 1) setRoomId(list[0].roomId);
      })
      .catch((e) => {
        if (cancelled) return;
        setRooms([]);
        setError(describeError(e));
      });
    return () => {
      cancelled = true;
    };
  }, [api, editing, setError]);
  const noRoom = !editing && rooms !== null && rooms.length === 0;

  // UC-48: report photos already stored, the ones marked for removal, and room left for new photos.
  const stored = (initial?.attachments ?? []).filter((a) => a.stage === "Report");
  const [removed, setRemoved] = useState<string[]>([]);
  const [preview, setPreview] = useState<string | null>(null);
  const remaining = IMAGE_RULES.maxFiles - (stored.length - removed.length);
  const toggleRemoved = (id: string) => {
    const next = removed.includes(id) ? removed.filter((x) => x !== id) : [...removed, id];
    // Undoing a removal must not push the total above the limit.
    if (IMAGE_RULES.maxFiles - (stored.length - next.length) < images.length) {
      setError(t("Mỗi yêu cầu giữ tối đa {0} ảnh. Hãy bỏ bớt ảnh mới trước.", IMAGE_RULES.maxFiles));
      return;
    }
    setRemoved(next);
  };

  const submit = () => {
    if (!editing && !roomId) {
      setError(noRoom ? t("Bạn chưa có phòng đang ở nên không thể báo sự cố.") : t("Vui lòng chọn phòng gặp sự cố."));
      return;
    }
    if (!title.trim() || !description.trim()) {
      setError(t("Vui lòng nhập tiêu đề và mô tả sự cố."));
      return;
    }
    void run(() =>
      onSubmit(
        {
          roomId: editing ? undefined : roomId,
          category,
          title: title.trim(),
          description: description.trim(),
          priority,
          preferredTime: localInputToIso(preferredTime),
          aiDiagnosisId: editing ? undefined : aiDiagnosisId.trim() || undefined,
          removeAttachmentIds: editing ? removed : undefined,
        },
        images,
      ),
    );
  };

  return (
    <Modal
      wide
      title={editing ? t("Sửa yêu cầu {0}", initial!.requestNo) : t("Báo sự cố mới")}
      subtitle={editing ? t("Bạn chỉ có thể chỉnh sửa khi yêu cầu chưa được phân công.") : t("Yêu cầu sẽ được gửi tới chủ nhà của phòng bạn đang ở.")}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
          <Button busy={busy} disabled={!editing && (rooms === null || noRoom)} onClick={submit}>
            {editing ? t("Lưu thay đổi") : t("Gửi yêu cầu")}
          </Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      {!editing && (
        rooms === null ? (
          <Loading text={t("Đang tải phòng bạn đang ở...")} />
        ) : noRoom ? (
          <p className="rounded-xl border border-amber-200 bg-amber-50 p-3 text-xs text-amber-800">
            {t("Bạn chưa có phòng nào đang ở (chưa nhận phòng hoặc đã trả phòng) nên chưa thể báo sự cố. Hãy liên hệ chủ nhà.")}
          </p>
        ) : (
          <Field label={t("Phòng gặp sự cố")} required hint={rooms.length === 1 ? t("Phòng bạn đang ở.") : t("Bạn đang ở nhiều phòng, hãy chọn đúng phòng có sự cố.")}>
            <select className={inputClass} value={roomId} disabled={rooms.length === 1} onChange={(e) => setRoomId(e.target.value)}>
              {rooms.length > 1 && <option value="">{t("— Chọn phòng —")}</option>}
              {rooms.map((r) => (
                <option key={r.roomId} value={r.roomId}>
                  {t("Phòng")} {r.roomCode}{r.floor !== null ? t(" (tầng {0})", r.floor) : ""} • {r.miniHouseName}
                </option>
              ))}
            </select>
          </Field>
        )
      )}
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <Field label={t("Hạng mục thiết bị")} required>
          <select className={inputClass} value={category} onChange={(e) => setCategory(e.target.value)}>
            {categories.map((c) => <option key={c.value} value={c.value}>{c.label}</option>)}
          </select>
        </Field>
        <Field label={t("Mức ưu tiên")} required>
          <select className={inputClass} value={priority} onChange={(e) => setPriority(e.target.value as Priority)}>
            {(["Urgent", "High", "Medium", "Low"] as Priority[]).map((p) => <option key={p} value={p}>{PRIORITY_LABEL[p]}</option>)}
          </select>
        </Field>
      </div>
      <Field label={t("Tiêu đề sự cố")} required>
        <input className={inputClass} maxLength={200} value={title} onChange={(e) => setTitle(e.target.value)} placeholder={t("VD: Máy lạnh không mát")} />
      </Field>
      <Field label={t("Mô tả chi tiết")} required>
        <textarea rows={4} maxLength={2000} className={inputClass} value={description} onChange={(e) => setDescription(e.target.value)} placeholder={t("Mô tả biểu hiện, thời điểm xảy ra, vị trí trong phòng…")} />
      </Field>
      <Field label={t("Thời gian mong muốn kỹ thuật viên đến")} hint={t("Không bắt buộc, phải là thời điểm trong tương lai.")}>
        <input type="datetime-local" className={inputClass} value={preferredTime} onChange={(e) => setPreferredTime(e.target.value)} />
      </Field>
      {editing && stored.length > 0 && (
        <div>
          <span className="text-xs font-bold text-slate-900">{t("Ảnh đã gửi")}</span>
          <div className="mt-2 flex flex-wrap gap-2">
            {stored.map((a) => {
              const isRemoved = removed.includes(a.id);
              return (
                <AttachmentThumb key={a.id} requestId={initial!.id} attachment={a} dimmed={isRemoved} onOpen={setPreview}>
                  <button
                    type="button"
                    onClick={() => toggleRemoved(a.id)}
                    className={`absolute inset-x-0 bottom-0 py-0.5 text-[10px] font-bold text-white ${isRemoved ? "bg-slate-600" : "bg-rose-600/90"}`}
                  >
                    {isRemoved ? t("Hoàn tác") : t("Xoá")}
                  </button>
                </AttachmentThumb>
              );
            })}
          </div>
          {removed.length > 0 && <p className="mt-1 text-[11px] text-rose-600">{removed.length} {t("ảnh sẽ bị xoá khi bạn lưu.")}</p>}
          <ImageLightbox url={preview} onClose={() => setPreview(null)} />
        </div>
      )}
      <div>
        <span className="text-xs font-bold text-slate-900">{editing ? t("Thêm ảnh mới") : t("Ảnh sự cố")}</span>
        <div className="mt-2"><ImagePicker files={images} onChange={setImages} max={remaining} /></div>
      </div>
      {!editing && (
        <>
          <Field label={t("Mã kết quả chẩn đoán AI (không bắt buộc)")} hint={t("Nếu đã dùng tính năng chẩn đoán AI, dán mã kết quả vào đây để kỹ thuật viên tham khảo.")}>
            <input className={inputClass} value={aiDiagnosisId} onChange={(e) => setAiDiagnosisId(e.target.value)} placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx" />
          </Field>
        </>
      )}
    </Modal>
  );
}

// ------------------------------------------------------------------ FE-12 quote (price agreed before the repair)
export function QuoteModal({ requestNo, costLimit, previous, onClose, onSubmit }: {
  requestNo: string;
  costLimit: number | null;
  /** The last rejected quote, to start from its figures. */
  previous?: Quote;
  onClose: () => void;
  onSubmit: (input: QuoteForm) => Promise<void>;
}) {
  const [materialCost, setMaterialCost] = useState(previous ? String(previous.materialCost) : "");
  const [laborCost, setLaborCost] = useState(previous ? String(previous.laborCost) : "");
  const [note, setNote] = useState(previous?.note ?? "");
  const { busy, error, setError, run } = useSubmit();

  const material = materialCost === "" ? 0 : Number(materialCost);
  const labor = laborCost === "" ? 0 : Number(laborCost);
  const total = material + labor;
  const overLimit = costLimit !== null && total > costLimit;

  const submit = () => {
    if (!(material >= 0) || !(labor >= 0) || !(total > 0)) {
      setError(t("Nhập ít nhất một khoản tiền lớn hơn 0 (vật tư hoặc công)."));
      return;
    }
    if (!note.trim()) {
      setError(t("Vui lòng mô tả việc sẽ làm và vật tư sẽ dùng."));
      return;
    }
    void run(() => onSubmit({ materialCost: material, laborCost: labor, note: note.trim() }));
  };

  return (
    <Modal
      wide
      title={t("Gửi báo giá cho chủ nhà")}
      subtitle={t("{0} — chủ nhà duyệt hoặc từ chối trước khi bạn sửa.", requestNo)}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
          <Button busy={busy} onClick={submit}>{t("Gửi báo giá")}</Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      <p className="rounded-2xl bg-amber-50 p-3 text-xs text-amber-800">
        {t("Ghi tổng chi phí của cả việc sửa. Nếu đã có báo giá được duyệt, báo giá này sẽ thay thế báo giá đó (không cộng dồn).")}
      </p>
      {costLimit !== null && (
        <div className="rounded-2xl bg-slate-50 p-3 text-xs text-slate-500">
          {t("Chủ nhà mong muốn chi phí trong hạn mức")} <b className="text-slate-900">{formatMoney(costLimit)}</b>.
        </div>
      )}
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <Field label={t("Tiền vật tư (đ)")} hint={t("Vật tư dự kiến dùng.")}>
          <input type="number" min={0} step={1000} className={inputClass} value={materialCost} onChange={(e) => setMaterialCost(e.target.value)} placeholder="0" />
        </Field>
        <Field label={t("Tiền công (đ)")} hint={t("Công sửa chữa.")}>
          <input type="number" min={0} step={1000} className={inputClass} value={laborCost} onChange={(e) => setLaborCost(e.target.value)} placeholder="0" />
        </Field>
      </div>
      <Field label={t("Việc sẽ làm và vật tư sẽ dùng")} required>
        <textarea rows={3} maxLength={500} className={inputClass} value={note} onChange={(e) => setNote(e.target.value)} placeholder={t("VD: Thay ổ cắm đôi và 5m dây điện 2.5mm")} />
      </Field>
      <div className={`rounded-2xl border p-3 text-xs ${overLimit ? "border-amber-300 bg-amber-50 text-amber-800" : "border-slate-200"}`}>
        {t("Tổng báo giá:")} <b>{formatMoney(Number.isFinite(total) ? total : 0)}</b>
        {overLimit && <> — <b>{t("vượt hạn mức")}</b> {formatMoney(costLimit)}{t(", chủ nhà sẽ thấy cảnh báo.")}</>}
      </div>
    </Modal>
  );
}

// ------------------------------------------------------------------ FE-12 progress (UC-58)
export function ProgressModal({ requestNo, onClose, onSubmit }: {
  requestNo: string;
  onClose: () => void;
  onSubmit: (note: string, images: File[]) => Promise<void>;
}) {
  const [note, setNote] = useState("");
  const [images, setImages] = useState<File[]>([]);
  const { busy, error, setError, run } = useSubmit();
  const submit = () => {
    if (!note.trim()) {
      setError(t("Vui lòng nhập ghi chú tiến độ."));
      return;
    }
    void run(() => onSubmit(note.trim(), images));
  };
  return (
    <Modal
      title={t("Cập nhật tiến độ")}
      subtitle={t("{0} — ghi chú và ảnh được thêm vào dòng thời gian.", requestNo)}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
          <Button busy={busy} onClick={submit}>{t("Lưu tiến độ")}</Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      <Field label={t("Ghi chú tiến độ")} required>
        <textarea rows={4} maxLength={1000} className={inputClass} value={note} onChange={(e) => setNote(e.target.value)} placeholder={t("VD: Đã kiểm tra, cần thay ron vòi nước")} />
      </Field>
      <div>
        <span className="text-xs font-bold text-slate-900">{t("Ảnh hiện trường")}</span>
        <div className="mt-2"><ImagePicker files={images} onChange={setImages} /></div>
      </div>
    </Modal>
  );
}

// ------------------------------------------------------------------ FE-12 complete (UC-59)
export function CompleteModal({ requestNo, failedOnly = false, onClose, onSubmit }: {
  requestNo: string;
  /** The repair may not start yet (quote or resident agreement missing): only "could not repair" can be reported. */
  failedOnly?: boolean;
  onClose: () => void;
  onSubmit: (input: CompleteForm, images: File[]) => Promise<void>;
}) {
  const [outcome, setOutcome] = useState<CompleteForm["outcome"]>(failedOnly ? "Failed" : "Success");
  const [result, setResult] = useState("");
  const [failureReason, setFailureReason] = useState("");
  const [images, setImages] = useState<File[]>([]);
  const { busy, error, setError, run } = useSubmit();

  const submit = () => {
    if (outcome === "Success" && images.length === 0) {
      setError(t("Vui lòng đính kèm ít nhất một ảnh sau khi sửa xong."));
      return;
    }
    if (!result.trim()) {
      setError(t("Vui lòng nhập kết quả xử lý."));
      return;
    }
    if (outcome === "Failed" && !failureReason.trim()) {
      setError(t("Vui lòng nêu lý do khi sửa chữa không thành công."));
      return;
    }
    void run(() =>
      onSubmit(
        {
          outcome,
          result: result.trim(),
          failureReason: outcome === "Failed" ? failureReason.trim() : undefined,
        },
        images,
      ),
    );
  };

  return (
    <Modal
      wide
      title={t("Hoàn thành công việc")}
      subtitle={t("{0} — chủ nhà và cư dân sẽ nhận được thông báo.", requestNo)}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
          <Button variant={outcome === "Failed" ? "danger" : "primary"} busy={busy} onClick={submit}>{t("Xác nhận hoàn thành")}</Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      <div className="grid grid-cols-2 gap-2">
        {(failedOnly ? (["Failed"] as const) : (["Success", "Failed"] as const)).map((value) => (
          <button
            key={value}
            type="button"
            onClick={() => setOutcome(value)}
            className={`rounded-xl border p-3 text-xs font-bold ${
              outcome === value
                ? value === "Success" ? "border-brand-600 bg-brand-50 text-brand-700" : "border-rose-300 bg-rose-50 text-rose-700"
                : "border-slate-300 text-slate-500 hover:bg-slate-50"
            }`}
          >
            {value === "Success" ? t("✔ Sửa thành công") : t("✖ Không sửa được")}
          </button>
        ))}
      </div>
      <Field label={t("Kết quả xử lý")} required>
        <textarea rows={3} maxLength={500} className={inputClass} value={result} onChange={(e) => setResult(e.target.value)} placeholder={t("VD: Đã thay ron mới, hết rò rỉ")} />
      </Field>
      {outcome === "Failed" && (
        <Field label={t("Lý do không thành công")} required>
          <textarea rows={2} maxLength={500} className={inputClass} value={failureReason} onChange={(e) => setFailureReason(e.target.value)} placeholder={t("VD: Cần thay máy nén mới, chờ chủ nhà duyệt")} />
        </Field>
      )}
      <div>
        <span className="text-xs font-bold text-slate-900">{t("Ảnh nghiệm thu và hoá đơn vật tư")}</span>
        <p className="mt-0.5 text-[11px] text-slate-500">{t("Chụp kèm hoá đơn nếu có mua vật tư để chủ nhà đối chiếu. Chi phí do chủ nhà chốt theo báo giá đã duyệt.")}</p>
        <div className="mt-2"><ImagePicker files={images} onChange={setImages} /></div>
      </div>
    </Modal>
  );
}
