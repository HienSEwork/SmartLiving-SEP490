import { useEffect, useState, type ReactNode } from "react";
import { describeError, type MyBusyTime } from "../../domain/entities/maintenance";
import { Button, ErrorBanner, Field, Loading, Modal, inputClass, parseApiDate, useMaintenanceApi } from "./ui";
import { t } from "../../../../shared/i18n/language";

const DAY_MS = 24 * 60 * 60 * 1000;
const pad = (n: number) => String(n).padStart(2, "0");
const dayInput = (date: Date) => `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
const dayText = (date: Date) => `${pad(date.getDate())}/${pad(date.getMonth() + 1)}/${date.getFullYear()}`;
const timeText = (date: Date) => `${pad(date.getHours())}:${pad(date.getMinutes())}`;

/** Same 30-minute step as the appointment slots, from 06:00 to midnight. */
const HALF_HOURS = Array.from({ length: 37 }, (_, i) => `${pad(6 + Math.floor(i / 2))}:${i % 2 ? "30" : "00"}`);

/** "15/12/2026, 13:00–17:00"; whole days are shown without hours ("15/12/2026 – 17/12/2026"). */
function rangeText(row: MyBusyTime): string {
  const start = parseApiDate(row.start);
  const end = parseApiDate(row.end);
  if (!start || !end) return "—";
  if (timeText(start) === "00:00" && timeText(end) === "00:00") {
    const last = new Date(end.getTime() - 1);
    const days = dayText(start) === dayText(last) ? dayText(start) : `${dayText(start)} – ${dayText(last)}`;
    return `${days} · ${t("Cả ngày")}`;
  }
  if (timeText(end) === "00:00" && end.getTime() - start.getTime() < DAY_MS) return `${dayText(start)}, ${timeText(start)}–24:00`;
  return dayText(start) === dayText(end)
    ? `${dayText(start)}, ${timeText(start)}–${timeText(end)}`
    : `${timeText(start)} ${dayText(start)} – ${timeText(end)} ${dayText(end)}`;
}

/**
 * The technician's own busy times (a few hours or whole days). They block new appointments with every owner; the owner only
 * sees the time as busy, never the note. The card also shows who gives them work (owners) and their availability (status).
 */
export function MyBusyTimes({ reloadKey, onChanged, owners, status }: {
  reloadKey: number; onChanged: (message: string) => void; owners: ReactNode; status: ReactNode;
}) {
  const api = useMaintenanceApi();
  const [rows, setRows] = useState<MyBusyTime[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [removing, setRemoving] = useState<string | null>(null);

  useEffect(() => {
    let current = true;
    api.myBusyTimes().then((list) => current && setRows(list)).catch((e) => {
      if (!current) return;
      setRows([]);
      setError(describeError(e));
    });
    return () => {
      current = false;
    };
  }, [api, reloadKey]);

  const remove = async (id: string) => {
    setRemoving(id);
    setError(null);
    try {
      await api.removeBusyTime(id);
      onChanged(t("Đã xoá lịch bận."));
    } catch (e) {
      setError(describeError(e));
    } finally {
      setRemoving(null);
    }
  };

  return (
    <section className="record-card" aria-label={t("Lịch làm việc của tôi")}>
      <div className="record-card-heading flex-wrap">
        <h2>{t("Lịch làm việc của tôi")}</h2>
        <div className="flex flex-wrap items-center gap-2">
          {status}
          <Button size="sm" onClick={() => setAdding(true)}>+ {t("Thêm lịch bận")}</Button>
        </div>
      </div>
      <div className="space-y-2 border-t border-slate-200 px-[18px] py-3 text-xs">
        <h3 className="font-semibold text-slate-500">{t("Nhận việc từ")}</h3>
        {owners}
      </div>
      <div className="space-y-2 border-t border-slate-200 px-[18px] py-3 text-xs">
        <h3 className="font-semibold text-slate-500">{t("Lịch bận")}</h3>
        <ErrorBanner message={error} onClose={() => setError(null)} />
        {rows === null ? <Loading /> : rows.length === 0 ? (
          <p className="text-slate-500">{t("Chưa có lịch bận.")}</p>
        ) : (
          <ul className="divide-y divide-slate-200">
            {rows.map((row) => (
              <li key={row.id} className="flex flex-wrap items-center justify-between gap-3 py-2">
                <div>
                  <b className="text-slate-900">{rangeText(row)}</b>
                  {row.note && <div className="text-[11px] text-slate-500">{row.note}</div>}
                </div>
                <Button size="sm" variant="secondary" busy={removing === row.id} disabled={removing !== null} onClick={() => void remove(row.id)}>
                  {t("Xoá")}
                </Button>
              </li>
            ))}
          </ul>
        )}
      </div>
      {adding && (
        <BusyTimeModal
          onClose={() => setAdding(false)}
          onSubmit={async (start, end, note) => {
            await api.addBusyTime(start, end, note);
            setAdding(false);
            onChanged(t("Đã thêm lịch bận."));
          }}
        />
      )}
    </section>
  );
}

function BusyTimeModal({ onClose, onSubmit }: { onClose: () => void; onSubmit: (start: Date, end: Date, note: string) => Promise<void> }) {
  const today = dayInput(new Date());
  const [allDay, setAllDay] = useState(false);
  const [fromDay, setFromDay] = useState(today);
  const [toDay, setToDay] = useState(today);
  const [fromTime, setFromTime] = useState("");
  const [toTime, setToTime] = useState("");
  const [note, setNote] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Same limits as the server, checked here so the message says exactly what to change.
  const submit = async () => {
    if (!fromDay || (allDay ? !toDay : !fromTime || !toTime)) return setError(t("Vui lòng chọn đủ ngày và giờ bận."));
    const start = new Date(`${fromDay}T${allDay ? "00:00" : fromTime}`);
    const end = new Date(`${allDay ? toDay : fromDay}T${allDay ? "00:00" : toTime}`);
    if (allDay) end.setDate(end.getDate() + 1);
    if (end <= start) return setError(allDay ? t("Ngày kết thúc phải từ ngày bắt đầu trở đi.") : t("Giờ kết thúc phải sau giờ bắt đầu."));
    if (end.getTime() <= Date.now()) return setError(t("Khoảng thời gian này đã qua. Vui lòng chọn thời gian sắp tới."));
    const length = end.getTime() - start.getTime();
    if (length < 30 * 60 * 1000 || length > 31 * DAY_MS) return setError(t("Mỗi lịch bận dài từ 30 phút đến 31 ngày."));
    if (start.getTime() > Date.now() + 180 * DAY_MS) return setError(t("Chỉ khai lịch bận trong vòng 180 ngày tới."));
    setBusy(true);
    setError(null);
    try {
      await onSubmit(start, end, note.trim());
    } catch (e) {
      setError(describeError(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal title={t("Thêm lịch bận")} subtitle={t("Chủ nhà sẽ không hẹn được bạn trong thời gian này.")} onClose={onClose} footer={<>
      <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
      <Button busy={busy} onClick={() => void submit()}>{t("Lưu")}</Button>
    </>}>
      <ErrorBanner message={error} onClose={() => setError(null)} />
      <label className="flex cursor-pointer items-center gap-2 text-xs font-bold text-slate-900">
        <input type="checkbox" checked={allDay} onChange={(e) => setAllDay(e.target.checked)} className="accent-brand-600" />
        {t("Cả ngày")}
      </label>
      {allDay ? (
        <div className="grid grid-cols-2 gap-3">
          <Field label={t("Từ ngày")} required>
            <input type="date" className={inputClass} min={today} value={fromDay}
              onChange={(e) => { setFromDay(e.target.value); if (e.target.value > toDay) setToDay(e.target.value); }} />
          </Field>
          <Field label={t("Đến ngày")} required>
            <input type="date" className={inputClass} min={fromDay || today} value={toDay} onChange={(e) => setToDay(e.target.value)} />
          </Field>
        </div>
      ) : (
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
          <Field label={t("Ngày")} required>
            <input type="date" className={inputClass} min={today} value={fromDay} onChange={(e) => setFromDay(e.target.value)} />
          </Field>
          <Field label={t("Từ giờ")} required>
            <select className={inputClass} value={fromTime} onChange={(e) => { setFromTime(e.target.value); if (toTime && toTime <= e.target.value) setToTime(""); }}>
              <option value="">--:--</option>
              {HALF_HOURS.slice(0, -1).map((time) => <option key={time} value={time}>{time}</option>)}
            </select>
          </Field>
          <Field label={t("Đến giờ")} required>
            <select className={inputClass} value={toTime} onChange={(e) => setToTime(e.target.value)}>
              <option value="">--:--</option>
              {HALF_HOURS.slice(1).filter((time) => time > fromTime).map((time) => <option key={time} value={time}>{time}</option>)}
            </select>
          </Field>
        </div>
      )}
      <Field label={t("Ghi chú")}>
        <input className={inputClass} maxLength={200} value={note} onChange={(e) => setNote(e.target.value)} placeholder={t("VD: Đi khám bệnh")} />
      </Field>
    </Modal>
  );
}
