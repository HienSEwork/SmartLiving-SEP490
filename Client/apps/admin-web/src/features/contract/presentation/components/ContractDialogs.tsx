import { ErrorToast } from "../../../../shared/ui/Toaster";
import { useEffect, useState, type FormEvent, type ReactNode } from "react";
import { CalendarClock, CircleCheck, FileSignature, RefreshCw, UserRoundCheck, X, XCircle } from "lucide-react";
import { useAuth } from "../../../auth";
import { formatVnd } from "../../../minihouse";
import { contractApi } from "../../data/datasources/contractApi";
import {
  CONTRACT_STATUS_LABEL,
  daysLeft,
  HISTORY_ACTION_LABEL,
  type ContractHistoryItem,
  type ContractResidentOption,
  type ContractRoomOption,
  type ContractStatus,
  type DepositMethod,
  type HolderChange,
  type RentalContractItem,
} from "../../domain/entities/contract";
import { formatDate, formatDateTime, formatMoney, todayInVietnam } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";
import { fetchOccupancies } from "../../../occupancy/data/datasources/occupancyApi";

export const field =
  "mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100";

export { formatDate };
const todayIso = todayInVietnam;
const addYear = (iso: string) => {
  const d = new Date(`${iso}T00:00:00`);
  d.setFullYear(d.getFullYear() + 1);
  d.setDate(d.getDate() - 1);
  return d.toLocaleDateString("sv-SE");
};

const nextDay = (iso: string) => {
  const d = new Date(`${iso}T00:00:00`);
  d.setDate(d.getDate() + 1);
  return d.toLocaleDateString("sv-SE");
};

const STATUS_TONE: Record<ContractStatus, string> = {
  DRAFT: "bg-slate-100 text-slate-700 ring-slate-200",
  ACTIVE: "bg-emerald-50 text-emerald-700 ring-emerald-200",
  RENEWED: "bg-blue-50 text-blue-700 ring-blue-200",
  TERMINATED: "bg-rose-50 text-rose-700 ring-rose-200",
  EXPIRED: "bg-amber-50 text-amber-700 ring-amber-200",
};

export function ContractStatusBadge({ contract }: { contract: RentalContractItem }) {
  const left = daysLeft(contract);
  const status: ContractStatus = contract.status === "ACTIVE" && left < 0 ? "EXPIRED" : contract.status;
  return (
    <span className="inline-flex flex-wrap items-center gap-1.5">
      <span className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ring-inset ${STATUS_TONE[status]}`}>
        {CONTRACT_STATUS_LABEL[status]}
      </span>
      {contract.status === "ACTIVE" && left >= 0 && left <= 30 && (
        <span className="text-xs font-medium text-amber-700">{t("Còn")} {left} {t("ngày")}</span>
      )}
      {contract.holderLeft && <span className="text-xs font-medium text-rose-700">{t("Người đứng tên đã rời đi")}</span>}
    </span>
  );
}

/** Modal shell: Escape, Cancel or a click outside closes it without saving. */
export function Dialog({ title, icon, children, onClose, wide = false }: {
  title: string;
  icon?: ReactNode;
  children: ReactNode;
  onClose: () => void;
  wide?: boolean;
}) {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-sm" onMouseDown={onClose}>
      <div
        role="dialog"
        aria-modal="true"
        aria-label={title}
        className={`max-h-[92vh] w-full overflow-y-auto rounded-2xl bg-white p-6 shadow-2xl ${wide ? "max-w-2xl" : "max-w-md"}`}
        onMouseDown={(e) => e.stopPropagation()}
      >
        <div className="flex items-start justify-between gap-4">
          <h2 className="flex items-center gap-2 text-lg font-bold text-slate-900">{icon}{title}</h2>
          <button type="button" onClick={onClose} aria-label={t("Đóng")} className="rounded-lg p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600">
            <X className="h-4 w-4" />
          </button>
        </div>
        <div className="mt-4">{children}</div>
      </div>
    </div>
  );
}

function FormActions({ busy, label, tone = "primary", onCancel }: { busy: boolean; label: string; tone?: "primary" | "danger"; onCancel: () => void }) {
  return (
    <div className="mt-6 flex justify-end gap-2">
      <button type="button" onClick={onCancel} disabled={busy} className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50">
        {t("Huỷ")}
      </button>
      <button
        type="submit"
        disabled={busy}
        className={`rounded-lg px-4 py-2 text-sm font-semibold text-white disabled:opacity-50 ${tone === "danger" ? "bg-rose-600 hover:bg-rose-700" : "bg-blue-600 hover:bg-blue-700"}`}
      >
        {busy ? t("Đang lưu…") : label}
      </button>
    </div>
  );
}

function ErrorText({ message }: { message?: string }) {
  return <ErrorToast message={message} />;
}

/** Runs a save with the owner's token and reports the API message on failure. */
function useSave() {
  const { getAccessToken } = useAuth();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string>();
  async function run<T>(work: (token: string) => Promise<T>): Promise<T | undefined> {
    setBusy(true);
    setError(undefined);
    try {
      const token = await getAccessToken();
      if (!token) return undefined;
      return await work(token);
    } catch (e) {
      setError((e as Error).message);
      return undefined;
    } finally {
      setBusy(false);
    }
  }
  return { busy, error, run, getAccessToken };
}

// ---------------------------------------------------------------- UC-102 create

export function CreateContractDialog({ onClose, onCreated }: { onClose: () => void; onCreated: (c: RentalContractItem) => void }) {
  const { busy, error, run, getAccessToken } = useSave();
  const [rooms, setRooms] = useState<ContractRoomOption[]>([]);
  const [residents, setResidents] = useState<ContractResidentOption[]>([]);
  const [loadError, setLoadError] = useState<string>();
  const [roomId, setRoomId] = useState("");
  const [residentId, setResidentId] = useState("");
  const [startDate, setStartDate] = useState(todayIso());
  const [endDate, setEndDate] = useState(addYear(todayIso()));
  const [monthlyRent, setMonthlyRent] = useState(0);
  const [depositAmount, setDepositAmount] = useState(0);
  const [paymentDueDay, setPaymentDueDay] = useState(5);
  const [terms, setTerms] = useState("");

  useEffect(() => {
    (async () => {
      try {
        const token = await getAccessToken();
        if (!token) return;
        const [r, p] = await Promise.all([contractApi.roomOptions(token), contractApi.residentOptions(token)]);
        setRooms(r);
        setResidents(p);
      } catch (e) {
        setLoadError((e as Error).message);
      }
    })();
  }, [getAccessToken]);

  function pickRoom(id: string) {
    setRoomId(id);
    const room = rooms.find((r) => r.id === id);
    if (room) {
      setMonthlyRent(room.monthlyPrice);
      setDepositAmount(room.monthlyPrice);
    }
  }

  // BR-19: a room with people is contracted to one of them; an empty room to whoever is about to move in.
  const living = residents.filter((r) => r.currentRoomId === roomId);
  const holders = living.length > 0 ? living : residents;
  const holderId = holders.some((r) => r.id === residentId) ? residentId : "";

  async function submit(e: FormEvent) {
    e.preventDefault();
    const created = await run((token) =>
      contractApi.create(token, { roomId, residentId: holderId, startDate, endDate, monthlyRent, depositAmount, paymentDueDay, terms: terms.trim() || undefined }),
    );
    if (created) onCreated(created);
  }

  return (
    <Dialog title={t("Lập hợp đồng thuê")} icon={<FileSignature className="h-5 w-5 text-blue-600" />} onClose={onClose} wide>
      <form onSubmit={submit} className="space-y-4 text-sm">
        {loadError && <ErrorText message={loadError} />}
        <div className="grid gap-4 sm:grid-cols-2">
          <label className="block font-medium text-slate-700">
            {t("Phòng")}
            <select required value={roomId} onChange={(e) => pickRoom(e.target.value)} className={field}>
              <option value="">{t("Chọn phòng")}</option>
              {rooms.map((r) => <option key={r.id} value={r.id}>{r.miniHouseName} · {r.roomCode}</option>)}
            </select>
          </label>
          <label className="block font-medium text-slate-700">
            {t("Người đứng tên hợp đồng")}
            <select required value={holderId} onChange={(e) => setResidentId(e.target.value)} className={field}>
              <option value="">{t("Chọn cư dân")}</option>
              {holders.map((r) => (
                <option key={r.id} value={r.id}>
                  {r.fullName}{r.phone ? ` · ${r.phone}` : ""}
                  {r.currentRoomCode && r.currentRoomId !== roomId ? ` · ${t("đang ở phòng {0}", r.currentRoomCode)}` : ""}
                </option>
              ))}
            </select>
            {roomId && (
              <span className="mt-1 block text-xs font-normal text-slate-500">
                {living.length > 0 ? t("Phòng đang có người ở: chỉ chọn được người ở phòng này.") : t("Phòng chưa có người ở: chọn người sẽ chuyển vào.")}
              </span>
            )}
          </label>
          <label className="block font-medium text-slate-700">
            {t("Ngày bắt đầu")}
            <input required type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} className={field} />
          </label>
          <label className="block font-medium text-slate-700">
            {t("Ngày kết thúc")}
            <input required type="date" value={endDate} min={startDate} onChange={(e) => setEndDate(e.target.value)} className={field} />
          </label>
          <label className="block font-medium text-slate-700">
            {t("Tiền thuê mỗi tháng (đ)")}
            <input required type="number" min={1000} step={1000} value={monthlyRent || ""} onChange={(e) => setMonthlyRent(Number(e.target.value))} className={field} />
          </label>
          <label className="block font-medium text-slate-700">
            {t("Tiền cọc (đ)")}
            <input required type="number" min={0} step={1000} value={depositAmount} onChange={(e) => setDepositAmount(Number(e.target.value))} className={field} />
          </label>
          <label className="block font-medium text-slate-700">
            {t("Ngày đóng tiền hằng tháng")}
            <input required type="number" min={1} max={28} value={paymentDueDay} onChange={(e) => setPaymentDueDay(Number(e.target.value))} className={field} />
          </label>
        </div>
        <label className="block font-medium text-slate-700">
          {t("Điều khoản thêm")}
          <textarea rows={3} value={terms} maxLength={4000} onChange={(e) => setTerms(e.target.value)} placeholder={t("Ví dụ: không nuôi thú cưng, giờ đóng cổng 23h")} className={field} />
        </label>
        <p className="text-xs text-slate-500">{t("Hợp đồng được lưu ở trạng thái nháp. Kích hoạt sau khi nhận tiền cọc.")}</p>
        <ErrorText message={error} />
        <FormActions busy={busy} label={t("Lưu hợp đồng nháp")} onCancel={onClose} />
      </form>
    </Dialog>
  );
}

// ---------------------------------------------------------------- UC-104 / UC-105 / UC-106

export function ActivateDialog({ contract, onClose, onDone }: { contract: RentalContractItem; onClose: () => void; onDone: (c: RentalContractItem) => void }) {
  const { busy, error, run } = useSave();
  const [depositAmount, setDepositAmount] = useState(contract.depositAmount);
  const [depositReceivedOn, setReceivedOn] = useState(todayIso());
  const [paymentMethod, setMethod] = useState<DepositMethod>("BankTransfer");
  const [note, setNote] = useState("");

  async function submit(e: FormEvent) {
    e.preventDefault();
    const done = await run((token) => contractApi.activate(token, contract.id, { depositAmount, depositReceivedOn, paymentMethod, note: note.trim() || undefined }));
    if (done) onDone(done);
  }

  return (
    <Dialog title={t("Nhận cọc và kích hoạt {0}", contract.contractNo)} icon={<CircleCheck className="h-5 w-5 text-emerald-600" />} onClose={onClose}>
      <form onSubmit={submit} className="space-y-4 text-sm">
        <label className="block font-medium text-slate-700">
          {t("Số tiền cọc đã nhận (đ)")}
          <input required type="number" min={0} step={1000} value={depositAmount} onChange={(e) => setDepositAmount(Number(e.target.value))} className={field} />
        </label>
        <div className="grid gap-4 sm:grid-cols-2">
          <label className="block font-medium text-slate-700">
            {t("Ngày nhận cọc")}
            <input required type="date" value={depositReceivedOn} max={todayIso()} onChange={(e) => setReceivedOn(e.target.value)} className={field} />
          </label>
          <label className="block font-medium text-slate-700">
            {t("Hình thức")}
            <select value={paymentMethod} onChange={(e) => setMethod(e.target.value as DepositMethod)} className={field}>
              <option value="BankTransfer">{t("Chuyển khoản")}</option>
              <option value="Cash">{t("Tiền mặt")}</option>
            </select>
          </label>
        </div>
        <label className="block font-medium text-slate-700">
          {t("Ghi chú")}
          <input value={note} maxLength={300} onChange={(e) => setNote(e.target.value)} className={field} />
        </label>
        <p className="text-xs text-slate-500">{t("Sau khi kích hoạt, cư dân có thể làm thủ tục nhận phòng.")}</p>
        <ErrorText message={error} />
        <FormActions busy={busy} label={t("Kích hoạt hợp đồng")} onCancel={onClose} />
      </form>
    </Dialog>
  );
}

export function RenewDialog({ contract, onClose, onDone }: { contract: RentalContractItem; onClose: () => void; onDone: (c: RentalContractItem) => void }) {
  const { busy, error, run } = useSave();
  // An expired contract may have ended long ago: the new term still has to reach past today.
  const renewFrom = contract.endDate > todayIso() ? contract.endDate : todayIso();
  const [newEndDate, setNewEndDate] = useState(addYear(renewFrom));
  const [monthlyRent, setMonthlyRent] = useState(contract.monthlyRent);
  const [depositAmount, setDepositAmount] = useState(contract.depositAmount);
  const [paymentDueDay, setDueDay] = useState(contract.paymentDueDay);

  async function submit(e: FormEvent) {
    e.preventDefault();
    const done = await run((token) => contractApi.renew(token, contract.id, { newEndDate, monthlyRent, depositAmount, paymentDueDay }));
    if (done) onDone(done);
  }

  return (
    <Dialog title={t("Gia hạn {0}", contract.contractNo)} icon={<RefreshCw className="h-5 w-5 text-blue-600" />} onClose={onClose}>
      <form onSubmit={submit} className="space-y-4 text-sm">
        <p className="text-slate-600">{t("Hợp đồng mới bắt đầu ngay sau ngày")} {formatDate(contract.endDate)}{t(", giữ nguyên điều khoản hiện tại.")}</p>
        <label className="block font-medium text-slate-700">
          {t("Ngày kết thúc mới")}
          <input required type="date" value={newEndDate} min={nextDay(renewFrom)} onChange={(e) => setNewEndDate(e.target.value)} className={field} />
        </label>
        <div className="grid gap-4 sm:grid-cols-2">
          <label className="block font-medium text-slate-700">
            {t("Tiền thuê mỗi tháng (đ)")}
            <input required type="number" min={1000} step={1000} value={monthlyRent} onChange={(e) => setMonthlyRent(Number(e.target.value))} className={field} />
          </label>
          <label className="block font-medium text-slate-700">
            {t("Tiền cọc (đ)")}
            <input required type="number" min={0} step={1000} value={depositAmount} onChange={(e) => setDepositAmount(Number(e.target.value))} className={field} />
          </label>
        </div>
        <label className="block font-medium text-slate-700">
          {t("Ngày đóng tiền hằng tháng")}
          <input required type="number" min={1} max={28} value={paymentDueDay} onChange={(e) => setDueDay(Number(e.target.value))} className={field} />
        </label>
        <ErrorText message={error} />
        <FormActions busy={busy} label={t("Gia hạn hợp đồng")} onCancel={onClose} />
      </form>
    </Dialog>
  );
}

export function TerminateDialog({ contract, onClose, onDone }: { contract: RentalContractItem; onClose: () => void; onDone: (c: RentalContractItem) => void }) {
  const { busy, error, run } = useSave();
  const [reason, setReason] = useState("");
  // Deposit settlement (Review 3): what is returned to the resident and what is kept, with the reason for keeping it.
  // A draft has none: it is received on activation.
  const deposit = contract.status === "DRAFT" ? 0 : contract.depositAmount ?? 0;
  const [refunded, setRefunded] = useState(deposit);
  const [deducted, setDeducted] = useState(0);
  const [settlementNote, setSettlementNote] = useState("");
  const overDeposit = refunded + deducted > deposit;
  // Ending the contract leaves the others in the room without one: say so before it is done.
  const { getAccessToken } = useAuth();
  const [others, setOthers] = useState<string[]>([]);
  useEffect(() => {
    let current = true;
    getAccessToken()
      .then((token) => (token ? fetchOccupancies(token) : []))
      .then((stays) => {
        if (!current) return;
        setOthers(stays
          .filter((s) => s.roomId === contract.roomId && s.residentId !== contract.residentId && (s.status === "ACTIVE" || s.status === "ASSIGNED"))
          .map((s) => s.residentName));
      })
      .catch(() => undefined); // the warning is extra help; the server still checks the holder
    return () => { current = false; };
  }, [getAccessToken, contract.roomId, contract.residentId]);

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (overDeposit) return;
    const settlement = deposit > 0
      ? { depositRefunded: refunded, depositDeducted: deducted, settlementNote: settlementNote.trim() || undefined }
      : undefined;
    const done = await run((token) => contractApi.terminate(token, contract.id, reason.trim(), settlement));
    if (done) onDone(done);
  }

  return (
    <Dialog title={t("Chấm dứt {0}?", contract.contractNo)} icon={<XCircle className="h-5 w-5 text-rose-600" />} onClose={onClose}>
      <form onSubmit={submit} className="space-y-4 text-sm">
        <p className="text-slate-600">
          {t("Hợp đồng sẽ không còn hiệu lực và không phát sinh hoá đơn mới. Nếu cư dân còn ở phòng, hãy làm thủ tục trả phòng trước.")}
        </p>
        {others.length > 0 && (
          <p role="alert" className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-amber-800">
            {contract.status === "ACTIVE"
              ? t("Phòng còn {0} người đang ở: {1}. Nếu họ tiếp tục thuê, hãy dùng Đổi người đứng tên thay vì chấm dứt.", others.length, others.join(", "))
              : t("Phòng còn {0} người đang ở: {1}. Chấm dứt xong họ không còn hợp đồng, hãy lập hợp đồng mới cho một người trong số họ.", others.length, others.join(", "))}
          </p>
        )}
        <label className="block font-medium text-slate-700">
          {t("Lý do chấm dứt")}
          <textarea required rows={3} value={reason} maxLength={300} onChange={(e) => setReason(e.target.value)} className={field} />
        </label>
        {deposit > 0 && (
          <fieldset className="space-y-3 rounded-xl border border-slate-200 p-3">
            <legend className="px-1 font-medium text-slate-700">{t("Quyết toán tiền cọc ({0})", formatMoney(deposit))}</legend>
            <div className="grid gap-3 sm:grid-cols-2">
              <label className="block font-medium text-slate-700">
                {t("Hoàn lại cư dân (đ)")}
                <input type="number" min={0} max={deposit} step={1000} value={refunded} onChange={(e) => setRefunded(Number(e.target.value))} className={field} />
              </label>
              <label className="block font-medium text-slate-700">
                {t("Khấu trừ (đ)")}
                <input type="number" min={0} max={deposit} step={1000} value={deducted}
                  onChange={(e) => { const value = Number(e.target.value); setDeducted(value); setRefunded(Math.max(0, deposit - value)); }} className={field} />
              </label>
            </div>
            {deducted > 0 && (
              <label className="block font-medium text-slate-700">
                {t("Lý do khấu trừ")}
                <input required type="text" maxLength={300} value={settlementNote} onChange={(e) => setSettlementNote(e.target.value)} className={field} />
              </label>
            )}
            {overDeposit && <p className="text-rose-700">{t("Tổng hoàn lại và khấu trừ không được vượt quá tiền cọc.")}</p>}
          </fieldset>
        )}
        <ErrorText message={error} />
        <FormActions busy={busy} label={t("Chấm dứt hợp đồng")} tone="danger" onCancel={onClose} />
      </form>
    </Dialog>
  );
}

/** The contract goes on under someone else of the room: the holder left suddenly, or hands it over. */
export function ChangeHolderDialog({ contract, onClose, onDone }: { contract: RentalContractItem; onClose: () => void; onDone: (c: RentalContractItem) => void }) {
  const { busy, error, run, getAccessToken } = useSave();
  const [plan, setPlan] = useState<HolderChange | null>(null);
  const [loadError, setLoadError] = useState<string>();
  const [residentId, setResidentId] = useState("");
  const [reason, setReason] = useState("");

  useEffect(() => {
    let current = true;
    getAccessToken()
      .then((token) => (token ? contractApi.previewHolderChange(token, contract.id) : null))
      .then((p) => {
        if (!current || !p) return;
        setPlan(p);
        setResidentId(p.candidates[0]?.residentId ?? "");
      })
      .catch((e: Error) => current && setLoadError(e.message));
    return () => { current = false; };
  }, [getAccessToken, contract.id]);

  async function submit(e: FormEvent) {
    e.preventDefault();
    const done = await run((token) => contractApi.changeHolder(token, contract.id, residentId, reason.trim()));
    if (done) onDone(done);
  }

  return (
    <Dialog title={t("Đổi người đứng tên {0}", contract.contractNo)} icon={<UserRoundCheck className="h-5 w-5 text-blue-600" />} onClose={onClose}>
      {loadError && <p role="alert" className="rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-700">{loadError}</p>}
      {!plan && !loadError && <div className="h-32 animate-pulse rounded-xl bg-slate-100" />}
      {plan && plan.candidates.length === 0 && (
        <p className="text-sm text-slate-600">{t("Không còn ai khác ở phòng {0}. Hãy chấm dứt hợp đồng này; khi có người thuê mới, lập hợp đồng mới.", contract.roomCode)}</p>
      )}
      {plan && plan.candidates.length > 0 && (
        <form onSubmit={submit} className="space-y-4 text-sm">
          <p className="text-slate-600">
            {plan.holderLeftOn
              ? t("{0} đã rời phòng ngày {1}.", plan.currentHolderName, formatDate(plan.holderLeftOn))
              : t("{0} đang đứng tên hợp đồng này.", plan.currentHolderName)}
          </p>
          <label className="block font-medium text-slate-700">
            {t("Người đứng tên mới")}
            <select required value={residentId} onChange={(e) => setResidentId(e.target.value)} className={field}>
              {plan.candidates.map((c) => (
                <option key={c.residentId} value={c.residentId}>
                  {c.fullName}{c.isRepresentative ? ` · ${t("Đại diện phòng")}` : ""}{c.isLiving ? "" : ` · ${t("Chờ nhận phòng")}`}
                </option>
              ))}
            </select>
          </label>
          <dl className="grid gap-3 rounded-xl border border-slate-200 p-3 sm:grid-cols-2">
            <Info label={t("Thời hạn hợp đồng mới")} value={`${formatDate(plan.startDate)} – ${formatDate(plan.endDate)}`} />
            <Info label={t("Giữ nguyên")} value={`${t("{0}/tháng", formatVnd(contract.monthlyRent))} · ${t("cọc {0}", formatVnd(contract.depositAmount))}`} />
          </dl>
          {/* Only when the billed month is what moved the start past the day the holder left (or today). */}
          {plan.billedUntil && plan.billedUntil > (plan.holderLeftOn ?? todayIso()) && (
            <p className="text-slate-600">{t("Đã lập khoản thu cho {0} đến hết ngày {1}, nên người mới không bị tính lại các ngày đó.", plan.currentHolderName, formatDate(plan.billedUntil))}</p>
          )}
          {plan.unpaidCount > 0 && (
            <p role="alert" className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-amber-800">
              {t("{0} còn nợ {1} khoản, tổng {2}. Khoản nợ vẫn thuộc {0}, không chuyển sang người mới.", plan.currentHolderName, plan.unpaidCount, formatVnd(plan.unpaidAmount))}
            </p>
          )}
          {plan.pendingRepairAmount > 0 && (
            <p role="alert" className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-amber-800">
              {t("{0} còn {1} chi phí sửa chữa chưa thu. Hãy thu khoản này ở Lịch sử bảo trì.", plan.currentHolderName, formatVnd(plan.pendingRepairAmount))}
            </p>
          )}
          <label className="block font-medium text-slate-700">
            {t("Lý do đổi")}
            <textarea required rows={2} maxLength={200} value={reason} onChange={(e) => setReason(e.target.value)} placeholder={t("Ví dụ: người đứng tên chuyển đi đột ngột, tiền cọc đã thoả thuận lại giữa hai bên")} className={field} />
          </label>
          <ErrorText message={error} />
          <FormActions busy={busy} label={t("Đổi người đứng tên")} onCancel={onClose} />
        </form>
      )}
    </Dialog>
  );
}

// ---------------------------------------------------------------- UC-103 detail and history

type Action = "activate" | "renew" | "terminate" | "holder";

export function ContractDetail({ contractId, onClose, onChanged }: {
  contractId: string;
  onClose: () => void;
  onChanged: (contract: RentalContractItem, message: string) => void;
}) {
  const { getAccessToken } = useAuth();
  const [contract, setContract] = useState<RentalContractItem | null>(null);
  const [history, setHistory] = useState<ContractHistoryItem[]>([]);
  const [error, setError] = useState<string>();
  const [action, setAction] = useState<Action | null>(null);

  useEffect(() => {
    let mounted = true;
    (async () => {
      try {
        const token = await getAccessToken();
        if (!token) return;
        const [c, h] = await Promise.all([contractApi.get(token, contractId), contractApi.history(token, contractId)]);
        if (mounted) {
          setContract(c);
          setHistory(h);
        }
      } catch (e) {
        if (mounted) setError((e as Error).message);
      }
    })();
    return () => {
      mounted = false;
    };
  }, [contractId, getAccessToken]);

  function done(updated: RentalContractItem, message: string) {
    setAction(null);
    onChanged(updated, message);
  }

  return (
    <Dialog title={contract ? t("Hợp đồng {0}", contract.contractNo) : t("Hợp đồng")} onClose={onClose} wide>
      {error && <ErrorText message={error} />}
      {!contract && !error && <div className="h-40 animate-pulse rounded-xl bg-slate-100" />}
      {contract && (
        <div className="space-y-6 text-sm">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <ContractStatusBadge contract={contract} />
            <div className="flex flex-wrap gap-2">
              {contract.status === "DRAFT" && (
                <button type="button" onClick={() => setAction("activate")} className="rounded-lg bg-blue-600 px-3 py-2 font-semibold text-white hover:bg-blue-700">
                  {t("Nhận cọc và kích hoạt")}
                </button>
              )}
              {(contract.status === "ACTIVE" || contract.status === "EXPIRED") && !contract.holderLeft && contract.startDate <= todayIso() && (
                <button type="button" onClick={() => setAction("renew")} className="rounded-lg bg-blue-600 px-3 py-2 font-semibold text-white hover:bg-blue-700">
                  {t("Gia hạn")}
                </button>
              )}
              {contract.status === "ACTIVE" && (
                <button type="button" onClick={() => setAction("holder")} className="rounded-lg border border-slate-300 px-3 py-2 font-semibold text-slate-700 hover:bg-slate-50">
                  {t("Đổi người đứng tên")}
                </button>
              )}
              {(contract.status === "DRAFT" || contract.status === "ACTIVE" || contract.status === "EXPIRED") && (
                <button type="button" onClick={() => setAction("terminate")} className="rounded-lg border border-rose-200 px-3 py-2 font-semibold text-rose-700 hover:bg-rose-50">
                  {t("Chấm dứt")}
                </button>
              )}
            </div>
          </div>

          {contract.holderLeft && (
            <p role="alert" className="rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-rose-700">
              {t("{0} không còn ở phòng {1}. Nếu còn người ở lại, hãy đổi người đứng tên để hợp đồng tiếp tục; nếu phòng trống, hãy chấm dứt hợp đồng.", contract.residentName, contract.roomCode)}
            </p>
          )}

          <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
            <Info label={t("Nhà trọ")} value={contract.miniHouseName} />
            <Info label={t("Phòng")} value={contract.roomCode} />
            <Info label={t("Người đứng tên")} value={`${contract.residentName}${contract.residentPhone ? ` · ${contract.residentPhone}` : ""}`} />
            <Info label={t("Thời hạn")} value={`${formatDate(contract.startDate)} – ${formatDate(contract.endDate)}`} />
            <Info label={t("Tiền thuê")} value={t("{0}/tháng", formatVnd(contract.monthlyRent))} />
            <Info label={t("Tiền cọc")} value={formatVnd(contract.depositAmount)} />
            <Info label={t("Ngày đóng tiền")} value={t("Ngày {0} hằng tháng", contract.paymentDueDay)} />
            {contract.terminationReason && <Info label={t("Lý do chấm dứt")} value={contract.terminationReason} />}
          </dl>
          {contract.terms && (
            <div>
              <p className="text-xs font-medium text-slate-500">{t("Điều khoản thêm")}</p>
              <p className="mt-1 whitespace-pre-line text-slate-700">{contract.terms}</p>
            </div>
          )}

          <div>
            <h3 className="flex items-center gap-2 font-semibold text-slate-900">
              <CalendarClock className="h-4 w-4 text-slate-400" aria-hidden="true" /> {t("Lịch sử")}
            </h3>
            <ol className="mt-3 space-y-3 border-l-2 border-slate-100 pl-4">
              {history.map((h, i) => (
                <li key={i}>
                  <p className="font-medium text-slate-800">{HISTORY_ACTION_LABEL[h.action] ?? h.action}</p>
                  <p className="text-xs text-slate-500">
                    {formatDateTime(h.createdAt)}
                    {h.actorName ? ` · ${h.actorName}` : ""}
                  </p>
                  {h.detail && <p className="mt-0.5 text-slate-600">{h.detail}</p>}
                </li>
              ))}
            </ol>
          </div>
        </div>
      )}

      {contract && action === "activate" && <ActivateDialog contract={contract} onClose={() => setAction(null)} onDone={(c) => done(c, t("Hợp đồng {0} đã có hiệu lực.", c.contractNo))} />}
      {contract && action === "renew" && <RenewDialog contract={contract} onClose={() => setAction(null)} onDone={(c) => done(c, t("Đã gia hạn bằng hợp đồng {0}.", c.contractNo))} />}
      {contract && action === "holder" && <ChangeHolderDialog contract={contract} onClose={() => setAction(null)} onDone={(c) => done(c, t("{0} đứng tên hợp đồng {1}.", c.residentName, c.contractNo))} />}
      {contract && action === "terminate" && <TerminateDialog contract={contract} onClose={() => setAction(null)} onDone={(c) => done(c, t("Đã chấm dứt hợp đồng {0}.", c.contractNo))} />}
    </Dialog>
  );
}

function Info({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <dt className="text-xs font-medium text-slate-500">{label}</dt>
      <dd className="mt-0.5 font-medium text-slate-900">{value || "—"}</dd>
    </div>
  );
}
