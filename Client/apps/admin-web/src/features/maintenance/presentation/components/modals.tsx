import { useEffect, useState } from "react";
import type { AssignBody } from "../../data/datasources/maintenanceApi";
import {
  AVAILABILITY_LABEL,
  CATEGORIES,
  COST_PARTY_LABEL,
  FAILURE_REASONS,
  IMAGE_RULES,
  PRIORITIES,
  PRIORITY_LABEL,
  priorityLevel,
  WORK_RULES,
  describeError,
  formatDuration,
  type Assignment,
  type AssessmentForm,
  type CompleteForm,
  type CostParty,
  type CostShareForm,
  type FailureCode,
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
  PhoneLink,
  formatMoney,
  inputClass,
  localInputToIso,
  parseApiDate,
  useMaintenanceApi,
} from "./ui";
import { PreviousRepairs } from "./PreviousRepairs";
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
/** Same rule as the server: the technician gives the length when accepting, so here only the shortest visit has to fit. */
const SHORTEST_MS = (WORK_RULES.minMinutes + WORK_RULES.restMinutes) * 60 * 1000;
/** Working hours: appointments start from 07:00 to 19:30; urgent work may also start in the evening until 21:30. */
const FIRST_SLOT = 7 * 60;
const LAST_SLOT = 19 * 60 + 30;
const LAST_URGENT_SLOT = 21 * 60 + 30;

const pad2 = (n: number) => String(n).padStart(2, "0");
const dayKey = (date: Date) => `${date.getFullYear()}-${pad2(date.getMonth() + 1)}-${pad2(date.getDate())}`;

type Slot = { value: string; label: string; at: number; evening: boolean };

/** The 30-minute slots of a day; urgent work also gets the evening ones. */
function slotsOf(day: string, urgent: boolean): Slot[] {
  const list: Slot[] = [];
  for (let minutes = FIRST_SLOT; minutes <= (urgent ? LAST_URGENT_SLOT : LAST_SLOT); minutes += 30) {
    const label = `${pad2(Math.floor(minutes / 60))}:${pad2(minutes % 60)}`;
    list.push({ value: `${day}T${label}`, label, at: new Date(`${day}T${label}`).getTime(), evening: minutes > LAST_SLOT });
  }
  return list;
}

function SlotGrid({ day, urgent, value, onChange, locked }: {
  day: string; urgent: boolean; value: string; onChange: (value: string) => void;
  /** Times the technician is not free. */
  locked?: (at: number) => boolean;
}) {
  return (
    <div className="mt-2 grid grid-cols-4 gap-1.5 sm:grid-cols-7" role="radiogroup" aria-label={t("Giờ hẹn")}>
      {slotsOf(day, urgent).map((slot) => {
        const isLocked = locked?.(slot.at) ?? false;
        const disabled = isLocked || slot.at <= Date.now();
        const selected = value === slot.value;
        return (
          <button key={slot.value} type="button" role="radio" aria-checked={selected} disabled={disabled}
            title={isLocked ? t("Kỹ thuật viên bận vào giờ này") : slot.evening ? t("Ngoài giờ làm việc") : undefined}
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
  );
}

/** FE-10: when the resident would like the visit, within the hours the owner can book. `stored` is the time saved before. */
function PreferredTimeField({ urgent, stored, value, onChange }: {
  urgent: boolean; stored: string; value: string; onChange: (value: string) => void;
}) {
  const [day, setDay] = useState(value.slice(0, 10));
  const offered = !value || slotsOf(value.slice(0, 10), urgent).some((slot) => slot.value === value);

  // An evening slot is no longer offered once the request stops being urgent.
  useEffect(() => {
    if (!offered && value !== stored) onChange("");
  }, [offered, value, stored, onChange]);

  return (
    <div>
      <span className="text-xs font-bold text-slate-900">{t("Thời gian mong muốn kỹ thuật viên đến")}</span>
      <div className="mt-1 flex items-center gap-2">
        <input type="date" className={`${inputClass} max-w-[12rem]`} min={dayKey(new Date())} value={day}
          onChange={(e) => { setDay(e.target.value); onChange(""); }} aria-label={t("Ngày hẹn")} />
        {/* Older requests may hold a time that is not one of the slots. */}
        {!offered && <span className="text-xs font-bold text-slate-900">{value.slice(11)}</span>}
        {value && <Button size="sm" variant="secondary" onClick={() => onChange("")}>{t("Bỏ chọn giờ")}</Button>}
      </div>
      {day && <SlotGrid day={day} urgent={urgent} value={value} onChange={onChange} />}
    </div>
  );
}

/**
 * Appointment picker: a day, then a 30-minute slot. Slots in the past and slots that overlap work the technician has
 * already accepted (with this or any other owner) are locked. Urgent requests also get evening slots. The value is a
 * `datetime-local` string, or "" for none.
 */
function ScheduleField({ technicianId, urgent, value, onChange, moving }: {
  technicianId: string; urgent: boolean; value: string; onChange: (value: string) => void;
  /** Moving an appointment: its own slot does not block it, and accepted work keeps its length. */
  moving?: { from: number | null; minutes: number | null };
}) {
  const span = moving?.minutes ? (moving.minutes + WORK_RULES.restMinutes) * 60 * 1000 : SHORTEST_MS;
  const ownStart = moving?.minutes ? moving.from : null;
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
      })).filter((row) => row.start !== ownStart)))
      .catch((e) => {
        if (cancelled) return;
        setBusy([]);
        setLoadError(describeError(e));
      });
    return () => {
      cancelled = true;
    };
  }, [api, technicianId, day, ownStart]);

  // The busy slot already includes the rest after the work; a new appointment must also end (with its rest) before it.
  const locked = (at: number) => busy?.some((b) => at > b.start - span && at < b.end) ?? false;

  // Another technician or fresh data can lock the time already chosen.
  useEffect(() => {
    if (!value || busy === null) return;
    const at = new Date(value).getTime();
    if (busy.some((b) => at > b.start - span && at < b.end)) onChange("");
  }, [busy, value, onChange, span]);

  return (
    <div>
      {!moving && <span className="text-xs font-bold text-slate-900">{t("Lịch hẹn")}</span>}
      <div className="mt-1 flex items-center gap-2">
        <input type="date" className={`${inputClass} max-w-[12rem]`} min={dayKey(new Date())} value={day}
          onChange={(e) => { setDay(e.target.value); onChange(""); }} aria-label={t("Ngày hẹn")} />
        {value && <Button size="sm" variant="secondary" onClick={() => onChange("")}>{t("Bỏ chọn giờ")}</Button>}
      </div>
      {loadError && <p role="alert" className="mt-2 text-[11px] text-rose-600">{loadError}</p>}
      {!day ? null : !technicianId ? (
        <p className="mt-2 text-[11px] text-slate-500">{t("Chọn kỹ thuật viên để xem các giờ còn trống.")}</p>
      ) : busy === null ? (
        <Loading text={t("Đang tải lịch của kỹ thuật viên...")} />
      ) : (
        <SlotGrid day={day} urgent={urgent} value={value} onChange={onChange} locked={locked} />
      )}
    </div>
  );
}

/** The owner moves the appointment of the current technician; quote and resident consent stay. */
export function RescheduleModal({ detail, onClose, onSubmit }: {
  detail: RequestDetail;
  onClose: () => void;
  onSubmit: (scheduledAt: string) => Promise<void>;
}) {
  const [value, setValue] = useState("");
  const { busy, error, setError, run } = useSubmit();
  const assignment = detail.currentAssignment!;
  return (
    <Modal
      title={assignment.needsRepairDate ? t("Hẹn ngày sửa") : assignment.scheduledAt ? t("Đổi giờ hẹn") : t("Đặt giờ hẹn")}
      subtitle={`${detail.requestNo} • ${assignment.technicianName}`}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
          <Button busy={busy} disabled={!value} onClick={() => void run(() => onSubmit(localInputToIso(value)!))}>{t("Lưu")}</Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      <p className="mb-3 rounded-xl bg-slate-50 px-3 py-2 text-xs text-slate-600">
        {t("Hỏi giờ cư dân:")} <b className="text-slate-900">{detail.resident.fullName}</b> • <PhoneLink phone={detail.resident.phone} />
      </p>
      <ScheduleField
        technicianId={assignment.technicianId}
        urgent={detail.priority === "Urgent"}
        value={value}
        onChange={setValue}
        moving={{
          from: parseApiDate(assignment.scheduledAt)?.getTime() ?? null,
          minutes: assignment.taskProgress === "Accepted" ? assignment.durationMinutes ?? 120 : null,
        }}
      />
    </Modal>
  );
}

// ------------------------------------------------------------------ FE-11 assign / reassign (UC-51 … UC-53)
export function AssignModal({ request, requestId, mode, currentTechnicianId, initialQuoteRequired = false, onClose, onSubmit }: {
  request: { requestNo: string; title: string; roomCode: string; category: string; priority: Priority };
  /** Used to show why earlier visits failed, so the owner picks the right technician. */
  requestId: string;
  mode: "assign" | "reassign";
  currentTechnicianId?: string;
  /** Reassigning pre-fills the settings of the assignment being replaced. */
  initialQuoteRequired?: boolean;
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
  const [failed, setFailed] = useState<Assignment[]>([]);
  const { busy, error, setError, run } = useSubmit();

  useEffect(() => {
    let cancelled = false;
    // Only a hint: when it cannot be loaded the owner can still assign.
    api.getRequest(requestId)
      .then((d) => !cancelled && setFailed(d.assignments.filter((a) => a.taskProgress === "Failed")))
      .catch(() => undefined);
    return () => {
      cancelled = true;
    };
  }, [api, requestId]);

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
    void run(() =>
      onSubmit({
        technicianId,
        scheduledAt: localInputToIso(scheduledAt),
        note: note.trim(),
        reason: reason.trim(),
        quoteRequired,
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
        <PreviousRepairs repairs={failed} />
        <Field label={t("Lọc theo chuyên môn")}>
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
        <fieldset>
          <legend className="text-xs font-bold text-slate-900">{t("Kỹ thuật viên đến để")}</legend>
          <div className="mt-1 grid gap-2 sm:grid-cols-2">
            {[
              { quote: false, label: t("Sửa luôn") },
              { quote: true, label: t("Xem trước và báo giá") },
            ].map((option) => (
              <label key={option.label} className={`flex cursor-pointer items-center gap-3 rounded-2xl border p-3 text-xs ${quoteRequired === option.quote ? "border-brand-600 bg-brand-50" : "border-slate-200 bg-white"}`}>
                <input type="radio" name="visit-purpose" checked={quoteRequired === option.quote} onChange={() => setQuoteRequired(option.quote)} className="accent-brand-600" />
                <span>
                  <span className="block font-bold text-slate-900">{option.label}</span>
                </span>
              </label>
            ))}
          </div>
        </fieldset>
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
export function ReasonModal({ title, subtitle, amount, label, placeholder, confirmText, danger, required, onClose, onSubmit }: {
  title: string;
  subtitle?: string;
  /** The amount the decision is about, shown above the reason. */
  amount?: { label: string; value: number };
  label: string;
  placeholder?: string;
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
      {amount && (
        <div className="flex items-center justify-between gap-3 rounded-2xl bg-slate-50 p-3 text-sm font-bold text-slate-900">
          <span>{amount.label}</span><span className="tabular-nums">{formatMoney(amount.value)}</span>
        </div>
      )}
      <Field label={label} required={required}>
        <textarea rows={3} maxLength={300} className={inputClass} value={reason} onChange={(e) => setReason(e.target.value)} placeholder={placeholder} />
      </Field>
    </Modal>
  );
}

// ------------------------------------------------------------------ FE-11 owner corrects the priority
export function PriorityModal({ requestNo, current, onClose, onSubmit }: {
  requestNo: string;
  current: Priority;
  onClose: () => void;
  onSubmit: (priority: Priority, reason: string) => Promise<void>;
}) {
  const level = priorityLevel(current);
  const [priority, setPriority] = useState<Priority>(level);
  const [reason, setReason] = useState("");
  // Lowering may make the resident wait longer, so they are told why.
  const lowered = PRIORITIES.indexOf(priority) > PRIORITIES.indexOf(level);
  const { busy, error, setError, run } = useSubmit();
  const submit = () => {
    if (lowered && !reason.trim()) return setError(t("Vui lòng nhập lý do hạ mức ưu tiên."));
    void run(() => onSubmit(priority, lowered ? reason.trim() : ""));
  };
  return (
    <Modal
      title={t("Đổi mức ưu tiên")}
      subtitle={requestNo}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
          <Button busy={busy} disabled={priority === level} onClick={submit}>{t("Lưu")}</Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      <div className="grid grid-cols-3 gap-2">
        {PRIORITIES.map((p) => (
          <button
            key={p}
            type="button"
            aria-pressed={priority === p}
            onClick={() => { setPriority(p); setError(null); }}
            className={`rounded-xl border p-2.5 text-xs font-bold ${priority === p ? "border-brand-600 bg-brand-50 text-brand-700" : "border-slate-300 text-slate-500 hover:bg-slate-50"}`}
          >
            {PRIORITY_LABEL[p]}
          </button>
        ))}
      </div>
      {lowered && (
        <Field label={t("Lý do")} required>
          <textarea rows={3} maxLength={300} className={inputClass} value={reason} onChange={(e) => setReason(e.target.value)}
            placeholder={t("Cư dân sẽ nhận được lý do này")} />
        </Field>
      )}
      {PRIORITIES.indexOf(priority) < PRIORITIES.indexOf(level) && (
        <p className="text-[11px] text-slate-500">{t("Nâng lên Cao hoặc Khẩn cấp sẽ gửi cảnh báo khẩn như một yêu cầu khẩn mới.")}</p>
      )}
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
  const revising = mode === "revise";
  // What the resident refused: the new amount has to be lower, otherwise the only revision is spent on the same question.
  const refused = quote.residentShare ?? quote.totalCost;
  const [party, setCostParty] = useState<CostParty>("Owner");
  const [residentShare, setResidentShare] = useState("");
  const [proceedNow, setProceedNow] = useState(false);
  const [note, setNote] = useState("");
  const { busy, error, setError, run } = useSubmit();
  // A revision only asks for the amount; who pays follows from it.
  const costParty: CostParty = !revising ? party : Number(residentShare || 0) > 0 ? "Shared" : "Owner";
  const share = costParty === "Owner" ? 0 : costParty === "Resident" ? quote.totalCost : Number(residentShare || 0);

  const submit = () => {
    if (revising && (residentShare === "" || !(Number(residentShare) >= 0 && Number(residentShare) < refused))) {
      setError(t("Vui lòng nhập số tiền mới, từ 0 đến dưới {0}.", formatMoney(refused)));
      return;
    }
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
            {revising && share > 0 ? t("Gửi lại cho cư dân") : share > 0 && !proceedNow ? t("Duyệt và gửi cư dân đồng ý") : mode === "approve" ? t("Duyệt báo giá") : t("Lưu")}
          </Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      {mode === "revise" && quote.residentNote && (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 p-3 text-xs text-rose-800">
          {t("Cư dân không đồng ý:")} {quote.residentNote}. {t("Bạn chỉ được điều chỉnh 1 lần.")}
        </div>
      )}
      {revising ? (
        <Field label={t("Số tiền mới cư dân chịu (đ)")} required hint={t("Cư dân đã không đồng ý {0}. Nhập 0 nếu bạn chịu hết.", formatMoney(refused))}>
          <input type="number" min={0} step={1000} autoFocus className={inputClass} value={residentShare} onChange={(e) => setResidentShare(e.target.value)} placeholder="VD: 100000" />
        </Field>
      ) : (
        <div>
          <span className="text-xs font-bold text-slate-900">{t("Ai trả chi phí sửa chữa?")} <span className="text-rose-500">*</span></span>
          <div className="mt-2 grid grid-cols-3 gap-2">
            {(["Owner", "Resident", "Shared"] as CostParty[]).map((option) => (
              <button
                key={option}
                type="button"
                onClick={() => setCostParty(option)}
                className={`rounded-xl border p-2.5 text-xs font-bold ${costParty === option ? "border-brand-600 bg-brand-50 text-brand-700" : "border-slate-300 text-slate-500 hover:bg-slate-50"}`}
              >
                {COST_PARTY_LABEL[option]}
              </button>
            ))}
          </div>
        </div>
      )}
      {!revising && costParty === "Shared" && (
        <Field label={t("Phần cư dân chịu (đ)")} required>
          <input type="number" min={0} step={1000} className={inputClass} value={residentShare} onChange={(e) => setResidentShare(e.target.value)} />
        </Field>
      )}
      <div className="rounded-2xl border border-slate-200 p-3 text-xs">
        {costParty !== "Owner" && <>{t("Cư dân chịu")} <b className="text-rose-700">{formatMoney(Number.isFinite(share) ? share : 0)}</b></>}
        {costParty === "Shared" && " • "}
        {costParty !== "Resident" && <>{t("Chủ nhà chịu")} <b>{formatMoney(Number.isFinite(quote.totalCost - share) ? quote.totalCost - share : 0)}</b></>}
      </div>
      {share > 0 && mode === "approve" && (
        <label className="flex items-center gap-2 rounded-2xl bg-amber-50 p-3 text-xs text-amber-900">
          <input type="checkbox" checked={proceedNow} onChange={(e) => setProceedNow(e.target.checked)} />
          <b>{t("Việc khẩn cấp: cho sửa ngay")}</b>
        </label>
      )}
      {mode === "revise" && (
        <Field label={t("Ghi chú thêm (không bắt buộc)")}>
          <textarea rows={2} maxLength={300} className={inputClass} value={note} onChange={(e) => setNote(e.target.value)} placeholder={t("VD: Tôi chịu phần tiền công")} />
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
  // As the server counts it: nothing when the repair failed, or when the person who agreed no longer heads the room.
  const agreedShare = completed?.taskProgress === "Failed" || detail.costPayerChanged ? 0 : agreed?.residentShare ?? 0;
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
  const money = (value: number) => formatMoney(Number.isFinite(value) ? value : 0);
  const needsConfirmation = share > agreedShare;
  // The resident has to read why they pay more than the share set with the quote.
  const paysMore = share > (approved?.residentShare ?? 0);
  const submit = () => {
    if (differs && !note.trim()) {
      setError(t("Số tiền khác báo giá đã duyệt: vui lòng ghi chú lý do để hai bên đối chiếu."));
      return;
    }
    if (paysMore && !note.trim()) {
      setError(t("Cư dân phải trả nhiều hơn lúc duyệt báo giá: vui lòng ghi chú lý do."));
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
      subtitle={detail.requestNo}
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
          {t("Cư dân phản đối khoản")} <b>{formatMoney(previous.residentShare)}</b>: {previous.residentNote}. {t("Bạn chỉ được đánh giá lại 1 lần.")}
        </div>
      )}
      <div className="rounded-2xl bg-slate-50 p-3 text-xs text-slate-500">
        {approved ? (
          <>
            <div className="flex items-center justify-between gap-3 text-sm font-bold text-slate-900">
              <span>{t("Báo giá đã duyệt")}</span><span className="tabular-nums">{formatMoney(approved.totalCost)}</span>
            </div>
            <div className="mt-1 flex flex-wrap items-center justify-between gap-x-3">
              <span>{completed?.technicianName}</span>
              <span className="tabular-nums">{t("Vật tư")} {formatMoney(approved.materialCost)} • {t("Tiền công")} {formatMoney(approved.laborCost)}</span>
            </div>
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
        <Field label={t("Tiền vật tư (đ)")}>
          <input type="number" min={0} step={1000} className={inputClass} value={materialCost} onChange={(e) => setMaterialCost(e.target.value)} />
        </Field>
        <Field label={t("Tiền công thợ (đ)")}>
          <input type="number" min={0} step={1000} className={inputClass} value={laborCost} onChange={(e) => setLaborCost(e.target.value)} placeholder="0" />
        </Field>
        {costParty === "Shared" && (
          <Field label={t("Phần cư dân chịu (đ)")} required>
            <input type="number" min={0} step={1000} className={inputClass} value={residentShare} onChange={(e) => setResidentShare(e.target.value)} />
          </Field>
        )}
      </div>
      <Field label={t("Ghi chú")} required={differs || paysMore}>
        <textarea rows={2} maxLength={300} className={inputClass} value={note} onChange={(e) => setNote(e.target.value)} placeholder={t("VD: Hư hỏng do hao mòn tự nhiên")} />
      </Field>
      <dl className="space-y-1.5 rounded-2xl border border-slate-200 p-3 text-xs">
        <div className="flex items-center justify-between text-sm font-bold text-slate-900">
          <dt>{t("Tổng chi phí")}</dt><dd className="tabular-nums">{money(total)}</dd>
        </div>
        {costParty !== "Owner" && (
          <div className="flex items-center justify-between text-slate-600"><dt>{t("Cư dân chịu")}</dt><dd className="font-semibold tabular-nums text-rose-700">{money(share)}</dd></div>
        )}
        {costParty !== "Resident" && (
          <div className="flex items-center justify-between text-slate-600"><dt>{t("Chủ nhà chịu")}</dt><dd className="font-semibold tabular-nums text-slate-900">{money(total - share)}</dd></div>
        )}
      </dl>
      {share > 0 && (
        <p className={`rounded-2xl p-3 text-xs ${needsConfirmation ? "bg-amber-50 text-amber-800" : "bg-emerald-50 text-emerald-800"}`}>
          {!needsConfirmation ? t("Phần cư dân chịu không vượt mức đã đồng ý.")
            : detail.costPayerChanged ? t("Người đứng tên hợp đồng phòng đã thay đổi. Cần chờ {0} xác nhận khoản này.", detail.costPayerName ?? "")
            : agreedShare > 0 ? t("Cư dân đã đồng ý trước khi sửa: {0}. Phần cư dân chịu cao hơn mức này nên cần chờ cư dân xác nhận.", formatMoney(agreedShare))
            : t("Cần chờ cư dân xác nhận phần chi phí này.")}
        </p>
      )}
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
  const [priority, setPriority] = useState<Priority>(priorityLevel(initial?.priority ?? "Medium"));
  // Once the owner has set the priority, the resident cannot change it back.
  const priorityLocked = !!initial && !initial.canChangePriority;
  const storedTime = toLocalInput(initial?.preferredTime);
  const [preferredTime, setPreferredTime] = useState(storedTime);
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
      subtitle={editing ? t("Bạn chỉ có thể chỉnh sửa khi yêu cầu chưa được phân công.") : undefined}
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
          <Field label={t("Phòng gặp sự cố")} required hint={rooms.length === 1 ? undefined : t("Bạn đang ở nhiều phòng, hãy chọn đúng phòng có sự cố.")}>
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
        <Field label={t("Mức ưu tiên")} required hint={priorityLocked ? t("Chủ nhà đã chỉnh mức ưu tiên nên bạn không đổi được nữa.") : undefined}>
          <select className={inputClass} value={priority} disabled={priorityLocked} onChange={(e) => setPriority(e.target.value as Priority)}>
            {PRIORITIES.map((p) => <option key={p} value={p}>{PRIORITY_LABEL[p]}</option>)}
          </select>
        </Field>
      </div>
      <Field label={t("Tiêu đề sự cố")} required>
        <input className={inputClass} maxLength={200} value={title} onChange={(e) => setTitle(e.target.value)} placeholder={t("VD: Máy lạnh không mát")} />
      </Field>
      <Field label={t("Mô tả chi tiết")} required>
        <textarea rows={4} maxLength={2000} className={inputClass} value={description} onChange={(e) => setDescription(e.target.value)} placeholder={t("Mô tả biểu hiện, thời điểm xảy ra, vị trí trong phòng…")} />
      </Field>
      <PreferredTimeField urgent={priority === "Urgent"} stored={storedTime} value={preferredTime} onChange={setPreferredTime} />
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
    </Modal>
  );
}

// ------------------------------------------------------------------ FE-12 accept (UC-57)
const DURATION_CHOICES = [30, 60, 120, 180, 240];
/** Same step as the appointment slots, so the next free slot follows directly. */
const DURATION_STEP = 30;

/** "từ 08:00 đến 09:00 ngày 12/12/2026"; both dates when the work ends on another day. */
function workPeriod(start: Date, minutes: number): string {
  const end = new Date(start.getTime() + minutes * 60 * 1000);
  const time = (d: Date) => `${pad2(d.getHours())}:${pad2(d.getMinutes())}`;
  const day = (d: Date) => `${pad2(d.getDate())}/${pad2(d.getMonth() + 1)}/${d.getFullYear()}`;
  return day(start) === day(end)
    ? t("từ {0} đến {1} ngày {2}", time(start), time(end), day(start))
    : t("từ {0} ngày {1} đến {2} ngày {3}", time(start), day(start), time(end), day(end));
}

/**
 * The technician must say how long the work will take, then confirms the resulting time, so a typing mistake is seen before
 * the task is accepted (the length cannot be changed afterwards).
 */
export function AcceptTaskModal({ requestNo, scheduledAt, onClose, onSubmit }: {
  requestNo: string;
  scheduledAt: string | null;
  onClose: () => void;
  onSubmit: (durationMinutes: number) => Promise<void>;
}) {
  /** Minutes; 0 until the technician chooses, so nobody accepts a length they did not look at. */
  const [total, setTotal] = useState(0);
  const [confirming, setConfirming] = useState(false);
  const { busy, error, setError, run } = useSubmit();
  const start = parseApiDate(scheduledAt);

  const next = () => {
    if (total === 0) return setError(t("Vui lòng chọn thời gian làm dự kiến."));
    setError(null);
    setConfirming(true);
  };
  const confirm = () => void run(async () => {
    try {
      await onSubmit(total);
    } catch (e) {
      setConfirming(false);   // back to the length, where the error can be corrected
      throw e;
    }
  });

  return (
    <Modal
      title={confirming ? t("Xác nhận nhận việc") : t("Nhận việc")}
      subtitle={requestNo}
      onClose={onClose}
      footer={confirming ? (
        <>
          <Button variant="secondary" disabled={busy} onClick={() => setConfirming(false)}>{t("Sửa lại")}</Button>
          <Button busy={busy} onClick={confirm}>{t("Xác nhận nhận việc")}</Button>
        </>
      ) : (
        <>
          <Button variant="secondary" onClick={onClose}>{t("Đóng")}</Button>
          <Button onClick={next}>{t("Tiếp tục")}</Button>
        </>
      )}
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      {confirming ? (
        <div className="rounded-2xl border border-brand-200 bg-brand-50 p-4 text-sm text-slate-900">
          <p>
            {start
              ? t("Bạn sẽ làm việc này {0}.", workPeriod(start, total))
              : t("Bạn dự kiến làm việc này trong {0}. Chủ nhà chưa đặt lịch hẹn, bạn hãy liên hệ cư dân để thống nhất giờ đến.", formatDuration(total))}
          </p>
          <p className="mt-2 text-xs text-slate-600">{t("Sau khi nhận việc, bạn không sửa được thời gian này.")}</p>
        </div>
      ) : (
        <>
          <p className="text-xs text-slate-600">
            {start ? t("Lịch hẹn bắt đầu {0}.", workStart(start)) : t("Chủ nhà chưa đặt lịch hẹn.")}
          </p>
          <fieldset>
            <legend className="text-xs font-bold text-slate-900">{t("Bạn cần bao lâu để làm việc này?")} <span className="text-rose-600">*</span></legend>
            <div className="mt-2 flex flex-wrap gap-1.5">
              {DURATION_CHOICES.map((value) => (
                <button key={value} type="button" aria-pressed={total === value} onClick={() => setTotal(value)}
                  className={`rounded-lg border px-3 py-1.5 text-[11px] font-bold transition-colors ${
                    total === value ? "border-brand-600 bg-brand-600 text-white" : "border-slate-200 text-slate-700 hover:border-brand-600"}`}>
                  {formatDuration(value)}
                </button>
              ))}
            </div>
            <div className="mt-3 flex items-center gap-3">
              <Button variant="secondary" disabled={total <= WORK_RULES.minMinutes} onClick={() => setTotal(total - DURATION_STEP)}><span aria-hidden>−</span><span className="sr-only">{t("Bớt 30 phút")}</span></Button>
              <span aria-live="polite" className="min-w-[8rem] text-center text-sm font-bold tabular-nums text-slate-900">{total === 0 ? "—" : formatDuration(total)}</span>
              <Button variant="secondary" disabled={total >= WORK_RULES.maxMinutes} onClick={() => setTotal(total + DURATION_STEP)}><span aria-hidden>+</span><span className="sr-only">{t("Thêm 30 phút")}</span></Button>
            </div>
          </fieldset>
        </>
      )}
    </Modal>
  );
}

const workStart = (d: Date) => `${pad2(d.getHours())}:${pad2(d.getMinutes())} ${pad2(d.getDate())}/${pad2(d.getMonth() + 1)}/${d.getFullYear()}`;

// ------------------------------------------------------------------ FE-12 quote (price agreed before the repair)
export function QuoteModal({ requestNo, previous, onClose, onSubmit }: {
  requestNo: string;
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

  const submit = () => {
    if (!(material >= 0) || !(labor >= 0) || !(total > 0)) {
      setError(t("Nhập ít nhất một khoản tiền lớn hơn 0 (vật tư hoặc công)."));
      return;
    }
    if (!note.trim()) {
      setError(t("Vui lòng nhập ghi chú."));
      return;
    }
    void run(() => onSubmit({ materialCost: material, laborCost: labor, note: note.trim() }));
  };

  return (
    <Modal
      wide
      title={t("Gửi báo giá cho chủ nhà")}
      subtitle={requestNo}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
          <Button busy={busy} onClick={submit}>{t("Gửi báo giá")}</Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <Field label={t("Tiền vật tư (đ)")}>
          <input type="number" min={0} step={1000} className={inputClass} value={materialCost} onChange={(e) => setMaterialCost(e.target.value)} placeholder="0" />
        </Field>
        <Field label={t("Tiền công (đ)")}>
          <input type="number" min={0} step={1000} className={inputClass} value={laborCost} onChange={(e) => setLaborCost(e.target.value)} placeholder="0" />
        </Field>
      </div>
      <Field label={t("Ghi chú")} required>
        <textarea rows={3} maxLength={500} className={inputClass} value={note} onChange={(e) => setNote(e.target.value)} placeholder={t("VD: Thay ổ cắm đôi và 5m dây điện 2.5mm")} />
      </Field>
      <div className="rounded-2xl border border-slate-200 p-3 text-xs">
        {t("Tổng báo giá:")} <b>{formatMoney(Number.isFinite(total) ? total : 0)}</b>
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
      subtitle={requestNo}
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
  const [failureCode, setFailureCode] = useState<FailureCode | "">("");
  const [failureReason, setFailureReason] = useState("");
  const [images, setImages] = useState<File[]>([]);
  const { busy, error, setError, run } = useSubmit();

  const failed = outcome === "Failed";
  const reason = FAILURE_REASONS.find((r) => r.code === failureCode);

  const submit = () => {
    if (outcome === "Success" && images.length === 0) {
      setError(t("Vui lòng đính kèm ít nhất một ảnh sau khi sửa xong."));
      return;
    }
    if (failed && !reason) {
      setError(t("Vui lòng chọn lý do không sửa được."));
      return;
    }
    if (failed && reason?.detail && !failureReason.trim()) {
      setError(t("Vui lòng nhập ghi chú cho lý do “{0}”.", reason.label));
      return;
    }
    if (!failed && !result.trim()) {
      setError(t("Vui lòng nhập kết quả xử lý."));
      return;
    }
    void run(() =>
      onSubmit(
        {
          outcome,
          result: failed ? "" : result.trim(),
          failureCode: failed && failureCode ? failureCode : undefined,
          failureReason: failed && reason?.detail ? failureReason.trim() : undefined,
        },
        images,
      ),
    );
  };

  return (
    <Modal
      wide
      title={failed ? t("Báo không sửa được") : t("Hoàn thành công việc")}
      subtitle={requestNo}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
          <Button variant={outcome === "Failed" ? "danger" : "primary"} busy={busy} onClick={submit}>{failed ? t("Gửi báo cáo") : t("Xác nhận hoàn thành")}</Button>
        </>
      }
    >
      <ErrorBanner message={error} onClose={() => setError(null)} />
      {!failedOnly && <div className="grid grid-cols-2 gap-2">
        {(["Success", "Failed"] as const).map((value) => (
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
      </div>}
      {failed && (
        <>
          <div>
            <span className="text-xs font-bold text-slate-900">{t("Lý do không sửa được")} <span className="text-rose-500">*</span></span>
            <div className="mt-1 grid grid-cols-1 gap-2 sm:grid-cols-2" role="radiogroup" aria-label={t("Lý do không sửa được")}>
              {FAILURE_REASONS.map((r) => (
                <label key={r.code} className={`flex cursor-pointer items-center gap-2 rounded-xl border p-2.5 text-xs font-semibold ${
                  failureCode === r.code ? "border-rose-300 bg-rose-50 text-rose-700" : "border-slate-300 text-slate-700 hover:bg-slate-50"}`}>
                  <input type="radio" name="failureCode" checked={failureCode === r.code} onChange={() => setFailureCode(r.code)} className="accent-rose-600" />
                  {r.label}
                </label>
              ))}
            </div>
          </div>
          {reason?.detail && (
            <Field label={t("Ghi chú")} required>
              <textarea rows={2} maxLength={400} className={inputClass} value={failureReason} onChange={(e) => setFailureReason(e.target.value)} placeholder={reason.example} />
            </Field>
          )}
        </>
      )}
      {!failed && <Field label={t("Kết quả xử lý")} required>
        <textarea rows={3} maxLength={500} className={inputClass} value={result} onChange={(e) => setResult(e.target.value)}
          placeholder={t("VD: Đã thay ron mới, hết rò rỉ")} />
      </Field>}
      <div>
        <span className="text-xs font-bold text-slate-900">{failed ? t("Ảnh hiện trạng") : t("Ảnh nghiệm thu và hoá đơn vật tư")}</span>
        <div className="mt-2"><ImagePicker files={images} onChange={setImages} /></div>
      </div>
    </Modal>
  );
}
