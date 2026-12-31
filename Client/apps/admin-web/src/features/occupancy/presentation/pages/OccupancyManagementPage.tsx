import { useCallback, useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import type { Departure, OccupancyRecord, RoomOption } from "../../domain/entities/occupancy";
import {
  cancelOccupancy,
  checkInOccupancy,
  checkOutOccupancy,
  fetchDeparture,
  fetchOccupancies,
  fetchRoomOptions,
  setRepresentative,
  transferOccupancy,
  updateTemporaryResidence,
} from "../../data/datasources/occupancyApi";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { useAuth } from "../../../auth";
import { useToastMessage, ErrorToast } from "../../../../shared/ui/Toaster";
import { t } from "../../../../shared/i18n/language";
import { todayInVietnam } from "../../../../shared/lib/format";
import { formatVnd } from "../../../minihouse";

type Tab = "ASSIGNED" | "ACTIVE" | "ENDED";
type Dialog =
  | { kind: "checkin"; record: OccupancyRecord }
  | { kind: "checkout"; record: OccupancyRecord }
  | { kind: "transfer"; record: OccupancyRecord }
  | { kind: "representative"; record: OccupancyRecord }
  | { kind: "cancel"; record: OccupancyRecord }
  | { kind: "detail"; record: OccupancyRecord };

const today = todayInVietnam;
/** dd/MM/yyyy (CR11). */
const formatDate = (iso?: string) => {
  if (!iso) return "—";
  const [y, m, d] = iso.slice(0, 10).split("-");
  return d && m && y ? `${d}/${m}/${y}` : iso;
};

const STATUS_LABEL: Record<OccupancyRecord["status"], { text: string; tone: string; dot: string }> = {
  ASSIGNED: { text: t("Chờ nhận phòng"), tone: "bg-amber-50 text-amber-700", dot: "bg-amber-500" },
  ACTIVE: { text: t("Đang lưu trú"), tone: "bg-emerald-50 text-emerald-700", dot: "bg-emerald-500" },
  COMPLETED: { text: t("Đã trả phòng"), tone: "bg-purple-50 text-purple-700", dot: "bg-purple-500" },
  TRANSFERRED: { text: t("Đã chuyển phòng"), tone: "bg-sky-50 text-sky-700", dot: "bg-sky-500" },
};

const input =
  "mt-1 w-full rounded-xl border border-slate-300 p-2.5 text-xs text-slate-900 focus:border-brand-500 focus:outline-none";
const ghostButton =
  "rounded-xl border border-slate-300 px-4 py-2.5 text-xs font-bold text-slate-900 hover:bg-slate-50 disabled:opacity-50";
const rowButton =
  "rounded-lg border border-slate-300 bg-white px-2.5 py-1.5 text-[11px] font-bold text-slate-900 transition-all hover:bg-slate-50";

const SESSION_EXPIRED = t("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");

export function OccupancyManagementPage() {
  const { getAccessToken } = useAuth();
  /** Fresh access token for each call (refreshed by useAuth when it has expired). */
  const token = useCallback(async () => {
    const value = await getAccessToken();
    if (!value) throw new Error(SESSION_EXPIRED);
    return value;
  }, [getAccessToken]);
  const [occupancies, setOccupancies] = useState<OccupancyRecord[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  useToastMessage(notice, () => setNotice(null));
  const [activeTab, setActiveTab] = useState<Tab>("ACTIVE");
  const [searchQuery, setSearchQuery] = useState("");
  const [houseFilter, setHouseFilter] = useState("");

  const [dialog, setDialog] = useState<Dialog | null>(null);
  const [busy, setBusy] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  // Form fields shared by the dialogs.
  const [date, setDate] = useState(today());
  const [note, setNote] = useState("");
  const [rooms, setRooms] = useState<RoomOption[]>([]);
  const [newRoomId, setNewRoomId] = useState("");
  /** What to settle before this person leaves: who takes over, the contract they hold, what they owe. */
  const [departure, setDeparture] = useState<{ stayId: string; check: Departure } | null>(null);
  const [successorId, setSuccessorId] = useState("");

  const load = useCallback(async () => {
    setLoading(true);
    try {
      setOccupancies(await fetchOccupancies(await token()));
      setLoadError(null);
    } catch (err) {
      setLoadError((err as Error).message);
    } finally {
      setLoading(false);
    }
  }, [token]);

  useEffect(() => {
    void load();
  }, [load]);

  const byTab = useMemo(
    () => ({
      ASSIGNED: occupancies.filter((o) => o.status === "ASSIGNED"),
      ACTIVE: occupancies.filter((o) => o.status === "ACTIVE"),
      ENDED: occupancies.filter((o) => o.status === "COMPLETED" || o.status === "TRANSFERRED"),
    }),
    [occupancies],
  );
  const houses = useMemo(
    () => Array.from(new Map(occupancies.map((o) => [o.miniHouseId, o.miniHouseName])).entries()),
    [occupancies],
  );

  const q = searchQuery.trim().toLowerCase();
  const displayedRecords = byTab[activeTab].filter(
    (o) =>
      (!houseFilter || o.miniHouseId === houseFilter) &&
      (!q ||
        o.residentName.toLowerCase().includes(q) ||
        o.roomCode.toLowerCase().includes(q) ||
        o.residentPhone.includes(q) ||
        (o.residentIdentityNo ?? "").includes(q)),
  );
  const recordPage = usePagination(displayedRecords, 20);

  // KPIs computed from real data.
  const occupiedRooms = new Set(byTab.ACTIVE.map((o) => o.roomId));
  const roomsWithRepresentative = new Set(byTab.ACTIVE.filter((o) => o.isRepresentative).map((o) => o.roomId));

  const open = async (next: Dialog) => {
    setDialog(next);
    setDialogError(null);
    // Someone still waiting keeps the planned day when they get another room.
    setDate(next.kind === "transfer" && next.record.status === "ASSIGNED" ? next.record.checkInDate.slice(0, 10) : today());
    // A note about leaving is its own text; the temporary-residence note is edited on check-in and in the details.
    setNote(next.kind === "checkin" || next.kind === "detail" ? next.record.tempResidenceNote ?? "" : "");
    setNewRoomId("");
    setDeparture(null);
    setSuccessorId("");
    if (next.kind === "checkout" || next.kind === "transfer") {
      const stayId = next.record.id;
      token()
        .then((value) => fetchDeparture(value, stayId))
        .then((check) => {
          setDeparture({ stayId, check });
          setSuccessorId(check.successors[0]?.occupancyId ?? "");
        })
        .catch((err: Error) => setDialogError(err.message));
    }
    if (next.kind === "transfer") {
      try {
        setRooms(await fetchRoomOptions(await token()));
      } catch (err) {
        setDialogError((err as Error).message);
      }
    }
  };

  const close = () => {
    if (!busy) setDialog(null);
  };

  /** Runs one action against the API, then reloads the list so the screen always shows what was saved. */
  const run = async (action: () => Promise<unknown>, success: string) => {
    setBusy(true);
    setDialogError(null);
    try {
      await action();
      setDialog(null);
      setNotice(success);
      await load();
    } catch (err) {
      setDialogError((err as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const submit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!dialog) return;
    const r = dialog.record;
    const handOverTo = departure?.stayId === r.id && departure.check.isRepresentative ? successorId || undefined : undefined;
    switch (dialog.kind) {
      case "checkin":
        return run(
          async () => checkInOccupancy(await token(), r.id, { checkInDate: date, tempResidenceNote: note.trim() || undefined }),
          t("Đã nhận phòng {0} cho {1}.", r.roomCode, r.residentName),
        );
      case "checkout":
        return run(
          async () => checkOutOccupancy(await token(), r.id, { checkOutDate: date, note: note.trim() || undefined, nextRepresentativeOccupancyId: handOverTo }),
          t("Đã trả phòng {0} cho {1}.", r.roomCode, r.residentName),
        );
      case "transfer":
        if (!newRoomId) {
          setDialogError(t("Vui lòng chọn phòng chuyển đến."));
          return;
        }
        return run(
          async () =>
            transferOccupancy(await token(), r.id, {
              newRoomId,
              transferDate: date,
              note: note.trim() || undefined,
              nextRepresentativeOccupancyId: handOverTo,
            }),
          t("Đã chuyển {0} sang phòng mới.", r.residentName),
        );
      case "representative":
        return run(async () => setRepresentative(await token(), r.id, true), t("{0} đã là người đại diện phòng {1}.", r.residentName, r.roomCode));
      case "detail":
        return run(async () => updateTemporaryResidence(await token(), r.id, note), t("Đã lưu thông tin tạm trú của {0}.", r.residentName));
      case "cancel":
        return run(async () => cancelOccupancy(await token(), r.id), t("Đã huỷ xếp phòng {0} cho {1}.", r.roomCode, r.residentName));
      default:
        return undefined;
    }
  };

  const tabButton = (tab: Tab, label: string) => (
    <button
      type="button"
      onClick={() => setActiveTab(tab)}
      className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
        activeTab === tab ? "bg-brand-600 text-white shadow-sm" : "border border-slate-300 bg-white text-slate-500 hover:bg-slate-50"
      }`}
    >
      {label} ({byTab[tab].length})
    </button>
  );

  const kpi = (title: string, value: string, sub: string, tone: string) => (
    <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <span className="text-xs font-medium text-slate-500">{title}</span>
      <div className={`mt-3 text-3xl font-extrabold ${tone}`}>{value}</div>
      <div className="mt-1 text-xs text-slate-500">{sub}</div>
    </div>
  );

  const record = dialog?.record;
  const leaving = departure && departure.stayId === record?.id ? departure.check : null;
  const isCurrent = record?.status === "ACTIVE" || record?.status === "ASSIGNED";
  // BR-23: someone living in a room represents it before someone still on the way.
  const newRoomRepresented = !!newRoomId && occupancies.some((o) => o.roomId === newRoomId
    && (o.status === "ACTIVE" ? o.isRepresentative || record?.status === "ASSIGNED" : o.status === "ASSIGNED" && o.isRepresentative && record?.status === "ASSIGNED"));
  // Only rooms someone can move into: in use, not under repair and not already full.
  const transferRooms = rooms.filter((room) => record && room.id !== record.roomId
    && room.status !== "Inactive" && room.status !== "Maintenance"
    && occupancies.filter((o) => o.roomId === room.id && (o.status === "ACTIVE" || o.status === "ASSIGNED")).length < room.capacity);

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="page-title">{t("Lưu trú")}</h1>
          <p className="mt-1 text-sm text-slate-500">
            {t("Cư dân đang ở từng phòng: nhận phòng, trả phòng, chuyển phòng và người đại diện.")}
          </p>
        </div>
        <div className="flex items-center gap-3">
          <Link
            to="/rooms"
            className="inline-flex items-center gap-2 rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-xs font-bold text-slate-900 transition-all hover:bg-slate-50"
          >
            {t("Danh sách phòng")}
          </Link>
          <Link
            to="/residents"
            className="inline-flex items-center gap-2 rounded-xl bg-brand-600 px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-brand-700"
          >
            {t("Xếp cư dân vào phòng")}
          </Link>
        </div>
      </div>

      {loadError && (
        <div role="alert" className="flex items-start justify-between gap-3 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-xs font-semibold text-rose-700">
          <span>{loadError}</span>
          <button type="button" onClick={() => void load()} className="text-rose-700 hover:underline">
            {t("Thử lại")}
          </button>
        </div>
      )}

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        {kpi(t("Chờ nhận phòng"), `${byTab.ASSIGNED.length}`, t("Đã xếp phòng, chưa nhận phòng"), "text-amber-700")}
        {kpi(t("Đang lưu trú"), t("{0} người", byTab.ACTIVE.length), t("{0} phòng có người ở", occupiedRooms.size), "text-slate-900")}
        {kpi(t("Đã trả / chuyển"), `${byTab.ENDED.length}`, t("Lịch sử lưu trú được giữ lại"), "text-purple-700")}
        {kpi(
          t("Phòng có đại diện"),
          `${roomsWithRepresentative.size}/${occupiedRooms.size}`,
          t("Mỗi phòng đang ở cần 1 người đại diện"),
          roomsWithRepresentative.size === occupiedRooms.size ? "text-emerald-700" : "text-amber-700",
        )}
      </div>

      <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm lg:flex-row lg:items-center lg:justify-between">
        <div className="flex flex-wrap items-center gap-2">
          {tabButton("ASSIGNED", t("Chờ nhận phòng"))}
          {tabButton("ACTIVE", t("Đang lưu trú"))}
          {tabButton("ENDED", t("Đã trả / chuyển"))}
        </div>
        <div className="flex flex-col gap-2 sm:flex-row">
          <select
            value={houseFilter}
            onChange={(e) => setHouseFilter(e.target.value)}
            aria-label={t("Lọc theo nhà trọ")}
            className="rounded-xl border border-slate-300 px-3 py-2 text-xs text-slate-900 focus:border-brand-500 focus:outline-none"
          >
            <option value="">{t("Tất cả nhà trọ")}</option>
            {houses.map(([id, name]) => (
              <option key={id} value={id}>
                {name}
              </option>
            ))}
          </select>
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder={t("Tìm theo phòng, tên, SĐT, CCCD...")}
            className="w-full rounded-xl border border-slate-300 px-3 py-2 text-xs text-slate-900 focus:border-brand-500 focus:outline-none sm:w-72"
          />
        </div>
      </div>

      <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
        {loading ? (
          <div className="p-8 text-center text-sm text-slate-500">{t("Đang tải dữ liệu lưu trú...")}</div>
        ) : displayedRecords.length === 0 ? (
          <div className="p-12 text-center">
            <p className="text-sm font-semibold text-slate-900">{t("Không có lượt lưu trú nào")}</p>
            <p className="mt-1 text-xs text-slate-500">
              {activeTab === "ASSIGNED"
                ? t("Cư dân mới thêm ở trang Cư dân sẽ hiện ở đây để nhận phòng.")
                : t("Chưa có dữ liệu cho mục này hoặc bộ lọc không khớp.")}
            </p>
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left text-xs">
                <thead>
                  <tr className="border-b border-slate-200 bg-slate-50 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                    <th className="px-4 py-3.5">{t("Phòng & Tòa nhà")}</th>
                    <th className="px-4 py-3.5">{t("Cư dân")}</th>
                    <th className="px-4 py-3.5">{t("Ngày nhận phòng")}</th>
                    {activeTab === "ENDED" && <th className="px-4 py-3.5">{t("Ngày trả / chuyển")}</th>}
                    <th className="px-4 py-3.5">{t("Trạng thái")}</th>
                    <th className="px-4 py-3.5 text-right">{t("Thao tác")}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-200">
                  {recordPage.items.map((r) => {
                    const label = STATUS_LABEL[r.status];
                    return (
                      <tr key={r.id} className="transition-colors hover:bg-slate-50/60">
                        <td className="px-4 py-3">
                          <div className="font-bold text-slate-900">{t("Phòng")} {r.roomCode}</div>
                          <div className="text-[11px] text-slate-500">{r.miniHouseName}</div>
                        </td>
                        <td className="px-4 py-3">
                          <div className="flex items-center gap-1.5 font-bold text-slate-900">
                            <span>{r.residentName}</span>
                            {r.isRepresentative && (
                              <span className="rounded bg-brand-50 px-1.5 py-0.5 text-[10px] font-bold text-brand-700">{t("Đại diện")}</span>
                            )}
                          </div>
                          <div className="text-[11px] text-slate-500">{r.residentPhone || "—"}</div>
                        </td>
                        <td className="px-4 py-3 font-semibold text-slate-900">{formatDate(r.checkInDate)}</td>
                        {activeTab === "ENDED" && (
                          <td className="px-4 py-3 font-semibold text-slate-900">{formatDate(r.checkOutDate)}</td>
                        )}
                        <td className="px-4 py-3">
                          <span className={`inline-flex items-center gap-1 rounded-full px-2.5 py-1 text-[11px] font-semibold ${label.tone}`}>
                            <span className={`h-1.5 w-1.5 rounded-full ${label.dot}`}></span>
                            {label.text}
                          </span>
                        </td>
                        <td className="px-4 py-3 text-right">
                          <div className="inline-flex flex-wrap justify-end gap-1.5">
                            <button type="button" className={rowButton} onClick={() => void open({ kind: "detail", record: r })}>
                              {t("Chi tiết")}
                            </button>
                            {r.status === "ASSIGNED" && (
                              <>
                                <button
                                  type="button"
                                  className="rounded-lg bg-brand-600 px-2.5 py-1.5 text-[11px] font-bold text-white hover:bg-brand-700"
                                  onClick={() => void open({ kind: "checkin", record: r })}
                                >
                                  {t("Nhận phòng")}
                                </button>
                                <button type="button" className={rowButton} onClick={() => void open({ kind: "transfer", record: r })}>
                                  {t("Đổi phòng")}
                                </button>
                                <button type="button" className={rowButton} onClick={() => void open({ kind: "cancel", record: r })}>
                                  {t("Huỷ xếp phòng")}
                                </button>
                              </>
                            )}
                            {r.status === "ACTIVE" && (
                              <>
                                {!r.isRepresentative && (
                                  <button type="button" className={rowButton} onClick={() => void open({ kind: "representative", record: r })}>
                                    {t("Đặt đại diện")}
                                  </button>
                                )}
                                <button type="button" className={rowButton} onClick={() => void open({ kind: "transfer", record: r })}>
                                  {t("Chuyển phòng")}
                                </button>
                                <button
                                  type="button"
                                  className="rounded-lg bg-rose-50 px-2.5 py-1.5 text-[11px] font-bold text-rose-700 hover:bg-rose-100"
                                  onClick={() => void open({ kind: "checkout", record: r })}
                                >
                                  {t("Trả phòng")}
                                </button>
                              </>
                            )}
                          </div>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
            <Pagination state={recordPage} unit={t("lượt lưu trú")} />
          </>
        )}
      </div>

      {dialog && record && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm" role="dialog" aria-modal="true">
          <div className="max-h-[90vh] w-full max-w-lg overflow-y-auto rounded-3xl border border-slate-200 bg-white p-6 shadow-2xl">
            <div className="flex items-start justify-between border-b border-slate-200 pb-4">
              <div>
                <h3 className="text-lg font-bold text-slate-900">
                  {
                    {
                      checkin: t("Nhận phòng"),
                      checkout: t("Trả phòng"),
                      transfer: record.status === "ASSIGNED" ? t("Đổi phòng") : t("Chuyển phòng"),
                      representative: t("Đặt người đại diện"),
                      cancel: t("Huỷ xếp phòng"),
                      detail: t("Chi tiết lưu trú"),
                    }[dialog.kind]
                  }
                </h3>
                <p className="text-xs text-slate-500">
                  {t("Phòng")} {record.roomCode} • {record.miniHouseName} • {record.residentName}
                </p>
              </div>
              <button type="button" onClick={close} aria-label={t("Đóng")} className="rounded-full p-1.5 text-slate-500 hover:bg-slate-50">
                ✕
              </button>
            </div>

            {dialog.kind === "detail" ? (
              <div className="mt-4 space-y-3 text-xs">
                <div className="grid grid-cols-2 gap-3">
                  {[
                    [t("Cư dân"), record.residentName],
                    [t("Số điện thoại"), record.residentPhone || "—"],
                    ["CCCD", record.residentIdentityNo || "—"],
                    [t("Trạng thái"), STATUS_LABEL[record.status].text],
                    [t("Ngày nhận phòng"), formatDate(record.checkInDate)],
                    [t("Ngày trả / chuyển"), formatDate(record.checkOutDate)],
                    [t("Người đại diện"), record.isRepresentative ? t("Có") : t("Không")],
                  ].map(([k, v]) => (
                    <div key={k} className="rounded-xl border border-slate-200 bg-slate-50 p-3">
                      <span className="text-[11px] font-bold uppercase text-slate-500">{k}</span>
                      <p className="mt-1 font-bold text-slate-900">{v}</p>
                    </div>
                  ))}
                </div>
                {isCurrent ? (
                  <form onSubmit={submit} className="space-y-3">
                    <label className="block text-xs font-bold text-slate-900">
                      {t("Thông tin đăng ký tạm trú")}
                      <textarea rows={2} maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} placeholder={t("VD: Đã đăng ký tại Công an phường ngày 05/12/2026")} className={input} />
                    </label>
                    <ErrorToast message={dialogError} />
                    <div className="flex justify-end gap-3">
                      <button type="button" onClick={close} disabled={busy} className={ghostButton}>{t("Đóng")}</button>
                      <button type="submit" disabled={busy || note.trim() === (record.tempResidenceNote ?? "")} className="rounded-xl bg-brand-600 px-5 py-2 text-xs font-bold text-white hover:bg-brand-700 disabled:opacity-60">
                        {busy ? t("Đang lưu...") : t("Lưu")}
                      </button>
                    </div>
                  </form>
                ) : (
                  <>
                    <div className="break-words rounded-xl bg-slate-50 p-3">
                      <span className="font-bold text-slate-900">{t("Ghi chú tạm trú:")} </span>
                      <span className="text-slate-500">{record.tempResidenceNote || "—"}</span>
                    </div>
                    <div className="flex justify-end">
                      <button type="button" onClick={close} className="rounded-xl bg-brand-600 px-5 py-2 text-xs font-bold text-white hover:bg-brand-700">
                        {t("Đóng")}
                      </button>
                    </div>
                  </>
                )}
              </div>
            ) : (
              <form onSubmit={submit} className="mt-4 space-y-4">
                {dialog.kind === "checkin" && (
                  <>
                    <p className="text-xs text-slate-500">{t("Phòng phải có hợp đồng thuê đang hiệu lực trước khi nhận phòng.")}</p>
                    <label className="block text-xs font-bold text-slate-900">
                      {t("Ngày nhận phòng *")}
                      <input type="date" required value={date} max={today()} onChange={(e) => setDate(e.target.value)} className={input} />
                    </label>
                    <label className="block text-xs font-bold text-slate-900">
                      {t("Ghi chú đăng ký tạm trú")}
                      <textarea rows={2} maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} className={input} />
                    </label>
                  </>
                )}
                {dialog.kind === "checkout" && (
                  <>
                    <label className="block text-xs font-bold text-slate-900">
                      {t("Ngày trả phòng *")}
                      <input type="date" required value={date} max={today()} min={record.checkInDate?.slice(0, 10)} onChange={(e) => setDate(e.target.value)} className={input} />
                    </label>
                    <label className="block text-xs font-bold text-slate-900">
                      {t("Ghi chú")}
                      <textarea rows={2} maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} className={input} />
                    </label>
                    <p className="rounded-xl bg-amber-50 p-3 text-[11px] text-amber-800">
                      {t("Chốt chỉ số điện, nước cuối kỳ của phòng tại trang")}{" "}
                      <Link to="/utility" className="font-bold underline">{t("Chỉ số điện nước")}</Link> {t("trước khi lập hoá đơn.")}
                    </p>
                  </>
                )}
                {dialog.kind === "transfer" && (
                  <>
                    <label className="block text-xs font-bold text-slate-900">
                      {t("Phòng chuyển đến *")}
                      <select required value={newRoomId} onChange={(e) => setNewRoomId(e.target.value)} className={input}>
                        <option value="">{t("— Chọn phòng —")}</option>
                        {transferRooms.map((room) => (
                          <option key={room.id} value={room.id}>
                            {room.miniHouseName} {t("– Phòng")} {room.roomCode} ({room.status === "Vacant" ? t("Trống") : room.status === "Occupied" ? t("Đang có người") : room.status}{t(", tối đa")} {room.capacity})
                          </option>
                        ))}
                      </select>
                    </label>
                    <label className="block text-xs font-bold text-slate-900">
                      {record.status === "ASSIGNED" ? t("Ngày dự kiến vào ở *") : t("Ngày chuyển *")}
                      <input type="date" required value={date} min={record.status === "ASSIGNED" ? undefined : record.checkInDate?.slice(0, 10)} max={record.status === "ASSIGNED" ? undefined : today()} onChange={(e) => setDate(e.target.value)} className={input} />
                    </label>
                    {newRoomId && (
                      <p className="text-[11px] text-slate-500">
                        {newRoomRepresented ? t("Phòng chuyển đến đã có người đại diện.") : t("{0} sẽ là người đại diện của phòng chuyển đến.", record.residentName)}
                      </p>
                    )}
                    <label className="block text-xs font-bold text-slate-900">
                      {t("Ghi chú")}
                      <textarea rows={2} maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} className={input} />
                    </label>
                    {record.status === "ACTIVE" && <p className="rounded-xl bg-amber-50 p-3 text-[11px] text-amber-800">
                      {t("Ghi chỉ số chốt phòng cũ và chỉ số đầu phòng mới tại trang")}{" "}
                      <Link to="/utility" className="font-bold underline">{t("Chỉ số điện nước")}</Link> {t("(mục chuyển phòng).")}
                    </p>}
                  </>
                )}
                {dialog.kind === "representative" && (
                  <p className="text-xs text-slate-900">
                    {t("Đặt")} <b>{record.residentName}</b> {t("làm người đại diện phòng")} {record.roomCode}{t("? Người đại diện hiện tại (nếu có) sẽ được thay thế.")}
                  </p>
                )}
                {dialog.kind === "cancel" && (
                  <p className="text-xs text-slate-900">
                    {t("Huỷ xếp phòng")} {record.roomCode} {t("cho")} <b>{record.residentName}</b>{t("? Cư dân sẽ chuyển sang ngưng hoạt động; có thể thêm lại sau.")}
                  </p>
                )}

                {leaving?.isRepresentative && (
                  leaving.successors.length > 0 ? (
                    <label className="block text-xs font-bold text-slate-900">
                      {t("Người đại diện mới của phòng {0} *", record.roomCode)}
                      <select required value={successorId} onChange={(e) => setSuccessorId(e.target.value)} className={input}>
                        {leaving.successors.map((s, i) => (
                          <option key={s.occupancyId} value={s.occupancyId}>
                            {s.residentName} ({t("từ {0}", formatDate(s.checkInDate))}{i === 0 ? ` · ${t("gợi ý")}` : ""})
                          </option>
                        ))}
                      </select>
                    </label>
                  ) : (
                    <p className="rounded-xl bg-slate-50 p-3 text-[11px] text-slate-600">{t("Không còn ai ở lại phòng {0}, phòng sẽ trống.", record.roomCode)}</p>
                  )
                )}
                {leaving && leaving.unpaidCount > 0 && (
                  <p role="alert" className="rounded-xl border border-rose-200 bg-rose-50 p-3 text-[11px] font-semibold text-rose-700">
                    {t("{0} còn nợ {1} khoản, tổng {2}. Khoản nợ vẫn đứng tên người này sau khi rời phòng.", record.residentName, leaving.unpaidCount, formatVnd(leaving.unpaidAmount))}{" "}
                    <Link to="/payments" className="underline">{t("Xem khoản thu")}</Link>
                  </p>
                )}
                {leaving && leaving.pendingRepairAmount > 0 && (
                  <p role="alert" className="rounded-xl border border-rose-200 bg-rose-50 p-3 text-[11px] font-semibold text-rose-700">
                    {t("{0} còn {1} chi phí sửa chữa chưa thu. Hãy thu trước khi họ rời phòng.", record.residentName, formatVnd(leaving.pendingRepairAmount))}{" "}
                    <Link to="/maintenance/history" className="underline">{t("Mở lịch sử bảo trì")}</Link>
                  </p>
                )}
                {leaving?.heldContract && leaving.heldContract.status === "Active" && (
                  <div role="alert" className="space-y-1 rounded-xl border border-amber-200 bg-amber-50 p-3 text-[11px] font-semibold text-amber-800">
                    <p>
                      {leaving.stayingCount > 0
                        ? t("{0} đang đứng tên hợp đồng {1}. Phòng còn {2} người ở lại: làm xong bước này, hãy mở hợp đồng và đổi người đứng tên để họ tiếp tục thuê.", record.residentName, leaving.heldContract.contractNo, leaving.stayingCount)
                        : t("{0} đang đứng tên hợp đồng {1} còn hiệu lực. Làm xong bước này, hãy mở hợp đồng để chấm dứt và quyết toán cọc.", record.residentName, leaving.heldContract.contractNo)}{" "}
                      <Link to={`/contracts?contract=${leaving.heldContract.id}`} className="underline">{t("Mở hợp đồng")}</Link>
                    </p>
                  </div>
                )}

                <ErrorToast message={dialogError} />

                <div className="flex justify-end gap-3 border-t border-slate-200 pt-3">
                  <button type="button" onClick={close} disabled={busy} className={ghostButton}>
                    {t("Huỷ")}
                  </button>
                  <button
                    type="submit"
                    disabled={busy}
                    className={`rounded-xl px-5 py-2.5 text-xs font-bold text-white shadow-sm disabled:opacity-60 ${
                      dialog.kind === "checkout" || dialog.kind === "cancel" ? "bg-rose-600 hover:bg-rose-700" : "bg-brand-600 hover:bg-brand-700"
                    }`}
                  >
                    {busy
                      ? t("Đang lưu...")
                      : { checkin: t("Xác nhận nhận phòng"), checkout: t("Xác nhận trả phòng"), transfer: t("Xác nhận chuyển phòng"), representative: t("Xác nhận"), cancel: t("Huỷ xếp phòng") }[dialog.kind]}
                  </button>
                </div>
              </form>
            )}
          </div>
        </div>
      )}
    </div>
  );
}
