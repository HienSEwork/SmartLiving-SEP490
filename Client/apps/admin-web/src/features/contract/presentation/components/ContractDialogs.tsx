import { useEffect, useState, type FormEvent, type ReactNode } from "react";
import { CalendarClock, CircleCheck, FileSignature, RefreshCw, X, XCircle } from "lucide-react";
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
  type RentalContractItem,
} from "../../domain/entities/contract";

export const field =
  "mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100";

export const formatDate = (iso: string) => new Date(iso.length === 10 ? `${iso}T00:00:00` : iso).toLocaleDateString("vi-VN");
const todayIso = () => new Date().toLocaleDateString("sv-SE"); // yyyy-mm-dd in local time
const addYear = (iso: string) => {
  const d = new Date(`${iso}T00:00:00`);
  d.setFullYear(d.getFullYear() + 1);
  d.setDate(d.getDate() - 1);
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
        <span className="text-xs font-medium text-amber-700">Còn {left} ngày</span>
      )}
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
          <button type="button" onClick={onClose} aria-label="Đóng" className="rounded-lg p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600">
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
        Huỷ
      </button>
      <button
        type="submit"
        disabled={busy}
        className={`rounded-lg px-4 py-2 text-sm font-semibold text-white disabled:opacity-50 ${tone === "danger" ? "bg-rose-600 hover:bg-rose-700" : "bg-blue-600 hover:bg-blue-700"}`}
      >
        {busy ? "Đang lưu…" : label}
      </button>
    </div>
  );
}

function ErrorText({ message }: { message?: string }) {
  return message ? <p role="alert" className="mt-4 rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-700">{message}</p> : null;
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

  async function submit(e: FormEvent) {
    e.preventDefault();
    const created = await run((token) =>
      contractApi.create(token, { roomId, residentId, startDate, endDate, monthlyRent, depositAmount, paymentDueDay, terms: terms.trim() || undefined }),
    );
    if (created) onCreated(created);
  }

  return (
    <Dialog title="Lập hợp đồng thuê" icon={<FileSignature className="h-5 w-5 text-blue-600" />} onClose={onClose} wide>
      <form onSubmit={submit} className="space-y-4 text-sm">
        {loadError && <ErrorText message={loadError} />}
        <div className="grid gap-4 sm:grid-cols-2">
          <label className="block font-medium text-slate-700">
            Phòng
            <select required value={roomId} onChange={(e) => pickRoom(e.target.value)} className={field}>
              <option value="">Chọn phòng</option>
              {rooms.map((r) => <option key={r.id} value={r.id}>{r.miniHouseName} · {r.roomCode}</option>)}
            </select>
          </label>
          <label className="block font-medium text-slate-700">
            Người đứng tên hợp đồng
            <select required value={residentId} onChange={(e) => setResidentId(e.target.value)} className={field}>
              <option value="">Chọn cư dân</option>
              {residents.map((r) => <option key={r.id} value={r.id}>{r.fullName}{r.phone ? ` · ${r.phone}` : ""}</option>)}
            </select>
          </label>
          <label className="block font-medium text-slate-700">
            Ngày bắt đầu
            <input required type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} className={field} />
          </label>
          <label className="block font-medium text-slate-700">
            Ngày kết thúc
            <input required type="date" value={endDate} min={startDate} onChange={(e) => setEndDate(e.target.value)} className={field} />
          </label>
          <label className="block font-medium text-slate-700">
            Tiền thuê mỗi tháng (đ)
            <input required type="number" min={1} step={50_000} value={monthlyRent || ""} onChange={(e) => setMonthlyRent(Number(e.target.value))} className={field} />
          </label>
          <label className="block font-medium text-slate-700">
            Tiền cọc (đ)
            <input required type="number" min={0} step={50_000} value={depositAmount} onChange={(e) => setDepositAmount(Number(e.target.value))} className={field} />
          </label>
          <label className="block font-medium text-slate-700">
            Ngày đóng tiền hằng tháng
            <input required type="number" min={1} max={28} value={paymentDueDay} onChange={(e) => setPaymentDueDay(Number(e.target.value))} className={field} />
          </label>
        </div>
        <label className="block font-medium text-slate-700">
          Điều khoản thêm
          <textarea rows={3} value={terms} maxLength={4000} onChange={(e) => setTerms(e.target.value)} placeholder="Ví dụ: không nuôi thú cưng, giờ đóng cổng 23h" className={field} />
        </label>
        <p className="text-xs text-slate-500">Hợp đồng được lưu ở trạng thái nháp. Kích hoạt sau khi nhận tiền cọc.</p>
        <ErrorText message={error} />
        <FormActions busy={busy} label="Lưu hợp đồng nháp" onCancel={onClose} />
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
    <Dialog title={`Nhận cọc và kích hoạt ${contract.contractNo}`} icon={<CircleCheck className="h-5 w-5 text-emerald-600" />} onClose={onClose}>
      <form onSubmit={submit} className="space-y-4 text-sm">
        <label className="block font-medium text-slate-700">
          Số tiền cọc đã nhận (đ)
          <input required type="number" min={0} step={50_000} value={depositAmount} onChange={(e) => setDepositAmount(Number(e.target.value))} className={field} />
        </label>
        <div className="grid gap-4 sm:grid-cols-2">
          <label className="block font-medium text-slate-700">
            Ngày nhận cọc
            <input required type="date" value={depositReceivedOn} max={todayIso()} onChange={(e) => setReceivedOn(e.target.value)} className={field} />
          </label>
          <label className="block font-medium text-slate-700">
            Hình thức
            <select value={paymentMethod} onChange={(e) => setMethod(e.target.value as DepositMethod)} className={field}>
              <option value="BankTransfer">Chuyển khoản</option>
              <option value="Cash">Tiền mặt</option>
            </select>
          </label>
        </div>
        <label className="block font-medium text-slate-700">
          Ghi chú
          <input value={note} maxLength={300} onChange={(e) => setNote(e.target.value)} className={field} />
        </label>
        <p className="text-xs text-slate-500">Sau khi kích hoạt, cư dân có thể làm thủ tục nhận phòng.</p>
        <ErrorText message={error} />
        <FormActions busy={busy} label="Kích hoạt hợp đồng" onCancel={onClose} />
      </form>
    </Dialog>
  );
}

export function RenewDialog({ contract, onClose, onDone }: { contract: RentalContractItem; onClose: () => void; onDone: (c: RentalContractItem) => void }) {
  const { busy, error, run } = useSave();
  const [newEndDate, setNewEndDate] = useState(addYear(contract.endDate));
  const [monthlyRent, setMonthlyRent] = useState(contract.monthlyRent);
  const [depositAmount, setDepositAmount] = useState(contract.depositAmount);
  const [paymentDueDay, setDueDay] = useState(contract.paymentDueDay);

  async function submit(e: FormEvent) {
    e.preventDefault();
    const done = await run((token) => contractApi.renew(token, contract.id, { newEndDate, monthlyRent, depositAmount, paymentDueDay }));
    if (done) onDone(done);
  }

  return (
    <Dialog title={`Gia hạn ${contract.contractNo}`} icon={<RefreshCw className="h-5 w-5 text-blue-600" />} onClose={onClose}>
      <form onSubmit={submit} className="space-y-4 text-sm">
        <p className="text-slate-600">Hợp đồng mới bắt đầu ngay sau ngày {formatDate(contract.endDate)}, giữ nguyên điều khoản hiện tại.</p>
        <label className="block font-medium text-slate-700">
          Ngày kết thúc mới
          <input required type="date" value={newEndDate} min={contract.endDate} onChange={(e) => setNewEndDate(e.target.value)} className={field} />
        </label>
        <div className="grid gap-4 sm:grid-cols-2">
          <label className="block font-medium text-slate-700">
            Tiền thuê mỗi tháng (đ)
            <input required type="number" min={1} step={50_000} value={monthlyRent} onChange={(e) => setMonthlyRent(Number(e.target.value))} className={field} />
          </label>
          <label className="block font-medium text-slate-700">
            Tiền cọc (đ)
            <input required type="number" min={0} step={50_000} value={depositAmount} onChange={(e) => setDepositAmount(Number(e.target.value))} className={field} />
          </label>
        </div>
        <label className="block font-medium text-slate-700">
          Ngày đóng tiền hằng tháng
          <input required type="number" min={1} max={28} value={paymentDueDay} onChange={(e) => setDueDay(Number(e.target.value))} className={field} />
        </label>
        <ErrorText message={error} />
        <FormActions busy={busy} label="Gia hạn hợp đồng" onCancel={onClose} />
      </form>
    </Dialog>
  );
}

export function TerminateDialog({ contract, onClose, onDone }: { contract: RentalContractItem; onClose: () => void; onDone: (c: RentalContractItem) => void }) {
  const { busy, error, run } = useSave();
  const [reason, setReason] = useState("");

  async function submit(e: FormEvent) {
    e.preventDefault();
    const done = await run((token) => contractApi.terminate(token, contract.id, reason.trim()));
    if (done) onDone(done);
  }

  return (
    <Dialog title={`Chấm dứt ${contract.contractNo}?`} icon={<XCircle className="h-5 w-5 text-rose-600" />} onClose={onClose}>
      <form onSubmit={submit} className="space-y-4 text-sm">
        <p className="text-slate-600">
          Hợp đồng sẽ không còn hiệu lực và không phát sinh hoá đơn mới. Nếu cư dân còn ở phòng, hãy làm thủ tục trả phòng trước.
        </p>
        <label className="block font-medium text-slate-700">
          Lý do chấm dứt
          <textarea required rows={3} value={reason} maxLength={300} onChange={(e) => setReason(e.target.value)} className={field} />
        </label>
        <ErrorText message={error} />
        <FormActions busy={busy} label="Chấm dứt hợp đồng" tone="danger" onCancel={onClose} />
      </form>
    </Dialog>
  );
}

// ---------------------------------------------------------------- UC-103 detail and history

type Action = "activate" | "renew" | "terminate";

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
    <Dialog title={contract ? `Hợp đồng ${contract.contractNo}` : "Hợp đồng"} onClose={onClose} wide>
      {error && <ErrorText message={error} />}
      {!contract && !error && <div className="h-40 animate-pulse rounded-xl bg-slate-100" />}
      {contract && (
        <div className="space-y-6 text-sm">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <ContractStatusBadge contract={contract} />
            <div className="flex flex-wrap gap-2">
              {contract.status === "DRAFT" && (
                <button type="button" onClick={() => setAction("activate")} className="rounded-lg bg-blue-600 px-3 py-2 font-semibold text-white hover:bg-blue-700">
                  Nhận cọc và kích hoạt
                </button>
              )}
              {contract.status === "ACTIVE" && (
                <button type="button" onClick={() => setAction("renew")} className="rounded-lg bg-blue-600 px-3 py-2 font-semibold text-white hover:bg-blue-700">
                  Gia hạn
                </button>
              )}
              {(contract.status === "DRAFT" || contract.status === "ACTIVE") && (
                <button type="button" onClick={() => setAction("terminate")} className="rounded-lg border border-rose-200 px-3 py-2 font-semibold text-rose-700 hover:bg-rose-50">
                  Chấm dứt
                </button>
              )}
            </div>
          </div>

          <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
            <Info label="Nhà trọ" value={contract.miniHouseName} />
            <Info label="Phòng" value={contract.roomCode} />
            <Info label="Người đứng tên" value={`${contract.residentName}${contract.residentPhone ? ` · ${contract.residentPhone}` : ""}`} />
            <Info label="Thời hạn" value={`${formatDate(contract.startDate)} – ${formatDate(contract.endDate)}`} />
            <Info label="Tiền thuê" value={`${formatVnd(contract.monthlyRent)}/tháng`} />
            <Info label="Tiền cọc" value={formatVnd(contract.depositAmount)} />
            <Info label="Ngày đóng tiền" value={`Ngày ${contract.paymentDueDay} hằng tháng`} />
            {contract.terminationReason && <Info label="Lý do chấm dứt" value={contract.terminationReason} />}
          </dl>
          {contract.terms && (
            <div>
              <p className="text-xs font-medium text-slate-500">Điều khoản thêm</p>
              <p className="mt-1 whitespace-pre-line text-slate-700">{contract.terms}</p>
            </div>
          )}

          <div>
            <h3 className="flex items-center gap-2 font-semibold text-slate-900">
              <CalendarClock className="h-4 w-4 text-slate-400" aria-hidden="true" /> Lịch sử
            </h3>
            <ol className="mt-3 space-y-3 border-l-2 border-slate-100 pl-4">
              {history.map((h, i) => (
                <li key={i}>
                  <p className="font-medium text-slate-800">{HISTORY_ACTION_LABEL[h.action] ?? h.action}</p>
                  <p className="text-xs text-slate-500">
                    {new Date(h.createdAt).toLocaleString("vi-VN", { dateStyle: "short", timeStyle: "short" })}
                    {h.actorName ? ` · ${h.actorName}` : ""}
                  </p>
                  {h.detail && <p className="mt-0.5 text-slate-600">{h.detail}</p>}
                </li>
              ))}
            </ol>
          </div>
        </div>
      )}

      {contract && action === "activate" && <ActivateDialog contract={contract} onClose={() => setAction(null)} onDone={(c) => done(c, `Hợp đồng ${c.contractNo} đã có hiệu lực.`)} />}
      {contract && action === "renew" && <RenewDialog contract={contract} onClose={() => setAction(null)} onDone={(c) => done(c, `Đã gia hạn bằng hợp đồng ${c.contractNo}.`)} />}
      {contract && action === "terminate" && <TerminateDialog contract={contract} onClose={() => setAction(null)} onDone={(c) => done(c, `Đã chấm dứt hợp đồng ${c.contractNo}.`)} />}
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
