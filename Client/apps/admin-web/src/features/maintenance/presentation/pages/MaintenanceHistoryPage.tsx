import { useCallback, useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../../../auth";
import {
  CATEGORIES,
  MSG01,
  STATUS_LABEL,
  categoryLabel,
  describeError,
  type HistoryFilter,
  type HistoryItem,
  type RequestDetail,
  type RequestStatus,
  type TechnicianOption,
} from "../../domain/entities/maintenance";
import { AssessmentModal } from "../components/modals";
import { RequestDetailDrawer } from "../components/RequestDetailDrawer";
import { OwnerCostControls } from "../components/OwnerCostControls";
import {
  Button,
  Card,
  EmptyState,
  ErrorBanner,
  ICONS,
  Icon,
  KpiCard,
  Loading,
  PageBanner,
  ProgressBadge,
  StatusBadge,
  Tabs,
  Toast,
  formatDateTime,
  inputClass,
  useMaintenanceApi,
} from "../components/ui";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { DateInput } from "../../../../shared/ui/DateInput";
import { t } from "../../../../shared/i18n/language";

type Mode = "all" | "room";

/** FE-13 Maintenance History Management (UC-60 … UC-62, UC-64). */
export function MaintenanceHistoryPage() {
  const api = useMaintenanceApi();
  const { user } = useAuth();
  const isOwner = user?.role === "OWNER";

  const [mode, setMode] = useState<Mode>("all");
  const [filter, setFilter] = useState<HistoryFilter>({});
  const [roomId, setRoomId] = useState("");
  const [category, setCategory] = useState("");
  const [items, setItems] = useState<HistoryItem[] | null>(null);
  const historyPage = usePagination(items ?? [], 15);
  const [scope, setScope] = useState<HistoryItem[]>([]); // unfiltered records: options of the pickers
  const [technicians, setTechnicians] = useState<TechnicianOption[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [toast, setToast] = useState<string | null>(null);
  const [detailId, setDetailId] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);
  const [assessTarget, setAssessTarget] = useState<RequestDetail | null>(null);

  useEffect(() => {
    api.history().then(setScope).catch(() => setScope([]));
    api.technicians().then(setTechnicians).catch(() => setTechnicians([]));
  }, [api]);

  const load = useCallback(() => {
    setItems(null);
    setError(null);
    const request =
      mode === "room"
        ? roomId
          ? api.roomHistory(roomId, category || undefined)
          : Promise.resolve<HistoryItem[]>([])
        : api.history(filter);
    request.then(setItems).catch((e) => {
      setItems([]);
      setError(describeError(e));
    });
  }, [api, mode, filter, roomId, category]);

  useEffect(load, [load]);

  const houses = useMemo(() => unique(scope.map((i) => [i.miniHouseId, i.miniHouseName] as const)), [scope]);
  const rooms = useMemo(
    () => unique(scope.filter((i) => !filter.miniHouseId || i.miniHouseId === filter.miniHouseId).map((i) => [i.roomId, `${i.roomCode} • ${i.miniHouseName}`] as const)),
    [scope, filter.miniHouseId],
  );
  const allRooms = useMemo(() => unique(scope.map((i) => [i.roomId, `${i.roomCode} • ${i.miniHouseName}`] as const)), [scope]);

  const stats = useMemo(() => {
    const list = items ?? [];
    return {
      total: list.length,
      open: list.filter((i) => ["Pending", "Assigned", "Accepted", "InProgress"].includes(i.status)).length,
      done: list.filter((i) => i.status === "Completed" || i.status === "Closed").length,
      failed: list.filter((i) => i.taskProgress === "Failed").length,
    };
  }, [items]);

  const set = (patch: Partial<HistoryFilter>) => setFilter((f) => ({ ...f, ...patch }));

  return (
    <div className="space-y-6 lg:[&_header_p]:!max-w-none">
      <PageBanner
        eyebrow={t("Vận hành & kỹ thuật")}
        title={t("Lịch sử bảo trì")}
        description={t("Tra cứu hồ sơ, quá trình xử lý của từng yêu cầu sửa chữa, lịch sử theo phòng và thiết bị, đánh giá chi phí.")}
        actions={
          <Link to="/maintenance" className="inline-flex items-center gap-2 rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-xs font-bold text-slate-900 hover:bg-slate-50">
            <Icon path={ICONS.wrench} className="h-4 w-4 text-brand-700" /> {t("Điều phối bảo trì")}
          </Link>
        }
      />

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <KpiCard label={t("Số hồ sơ")} value={stats.total} hint={t("Theo bộ lọc hiện tại")} icon={ICONS.history} />
        <KpiCard label={t("Đang mở")} value={stats.open} hint={t("Chưa hoàn thành")} tone="amber" icon={ICONS.clock} />
        <KpiCard label={t("Hoàn thành hoặc đã đóng")} value={stats.done} hint={t("Đã có kết quả xử lý")} tone="emerald" icon={ICONS.check} />
        <KpiCard label={t("Sửa không thành công")} value={stats.failed} hint={t("Kỹ thuật viên không khắc phục được")} tone="rose" icon={ICONS.alert} />
      </div>

      <Card className="space-y-3 p-4">
        <Tabs<Mode>
          value={mode}
          onChange={setMode}
          items={[
            { value: "all", label: t("Lịch sử chung") },
            { value: "room", label: t("Theo phòng và thiết bị") },
          ]}
        />
        {mode === "all" ? (
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-3 lg:grid-cols-6">
            <label className="text-[11px] font-bold text-slate-500">{t("Nhà trọ")}
              <select className={inputClass} value={filter.miniHouseId ?? ""} onChange={(e) => set({ miniHouseId: e.target.value || undefined, roomId: undefined })}>
                <option value="">{t("Tất cả")}</option>
                {houses.map(([id, name]) => <option key={id} value={id}>{name}</option>)}
              </select>
            </label>
            <label className="text-[11px] font-bold text-slate-500">{t("Phòng")}
              <select className={inputClass} value={filter.roomId ?? ""} onChange={(e) => set({ roomId: e.target.value || undefined })}>
                <option value="">{t("Tất cả")}</option>
                {rooms.map(([id, name]) => <option key={id} value={id}>{name}</option>)}
              </select>
            </label>
            <label className="text-[11px] font-bold text-slate-500">{t("Kỹ thuật viên")}
              <select className={inputClass} value={filter.technicianId ?? ""} onChange={(e) => set({ technicianId: e.target.value || undefined })}>
                <option value="">{t("Tất cả")}</option>
                {technicians.map((row) => <option key={row.id} value={row.id}>{row.fullName}</option>)}
              </select>
            </label>
            <label className="text-[11px] font-bold text-slate-500">{t("Trạng thái")}
              <select className={inputClass} value={filter.status ?? ""} onChange={(e) => set({ status: e.target.value as RequestStatus | "" })}>
                <option value="">{t("Tất cả")}</option>
                {(Object.keys(STATUS_LABEL) as RequestStatus[]).map((s) => <option key={s} value={s}>{STATUS_LABEL[s]}</option>)}
              </select>
            </label>
            <label className="text-[11px] font-bold text-slate-500">{t("Tạo từ ngày")}
              <DateInput className={inputClass} textSize="text-xs" value={filter.from ?? ""} onChange={(v) => set({ from: v || undefined })} />
            </label>
            <label className="text-[11px] font-bold text-slate-500">{t("Đến ngày")}
              <DateInput className={inputClass} textSize="text-xs" value={filter.to ?? ""} onChange={(v) => set({ to: v || undefined })} />
            </label>
          </div>
        ) : (
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
            <label className="text-[11px] font-bold text-slate-500">{t("Phòng")}
              <select className={inputClass} value={roomId} onChange={(e) => setRoomId(e.target.value)}>
                <option value="">{t("— Chọn phòng —")}</option>
                {allRooms.map(([id, name]) => <option key={id} value={id}>{name}</option>)}
              </select>
            </label>
            <label className="text-[11px] font-bold text-slate-500">{t("Hạng mục thiết bị")}
              <select className={inputClass} value={category} onChange={(e) => setCategory(e.target.value)}>
                <option value="">{t("Tất cả thiết bị")}</option>
                {CATEGORIES.map((c) => <option key={c.value} value={c.value}>{c.label}</option>)}
              </select>
            </label>
            <div className="flex items-end">
              <Button variant="secondary" onClick={load}><Icon path={ICONS.refresh} className="h-3.5 w-3.5" /> {t("Tải lại")}</Button>
            </div>
          </div>
        )}
        {mode === "all" && (
          <div className="flex justify-end">
            <Button variant="ghost" size="sm" onClick={() => setFilter({})}>{t("Xoá bộ lọc")}</Button>
          </div>
        )}
      </Card>

      <ErrorBanner message={error} onClose={() => setError(null)} />

      <Card className="overflow-hidden">
        {items === null ? (
          <Loading />
        ) : items.length === 0 ? (
          <EmptyState
            title={mode === "room" && !roomId ? t("Chọn một phòng để xem lịch sử") : MSG01}
            hint={mode === "room" && !roomId ? t("Chỉ những phòng đã có hồ sơ bảo trì mới xuất hiện trong danh sách.") : t("Hãy thử thay đổi bộ lọc.")}
          />
        ) : (
          <>
          <div className="overflow-x-auto">
            <table className="w-full border-collapse text-left text-xs">
              <thead>
                <tr className="border-b border-slate-200 bg-slate-50 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                  <th className="px-4 py-3.5">{t("Mã hồ sơ")}</th>
                  <th className="px-4 py-3.5">{t("Phòng")}</th>
                  <th className="px-4 py-3.5">{t("Sự cố")}</th>
                  <th className="px-4 py-3.5">{t("Kỹ thuật viên")}</th>
                  <th className="px-4 py-3.5">{t("Kết quả")}</th>
                  <th className="px-4 py-3.5">{t("Trạng thái")}</th>
                  <th className="px-4 py-3.5">{t("Ngày tạo / hoàn thành")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200">
                {historyPage.items.map((i) => (
                  <tr key={i.id} className="cursor-pointer transition-colors hover:bg-slate-50/60" onClick={() => setDetailId(i.id)}>
                    <td className="whitespace-nowrap px-4 py-3 font-mono font-bold text-slate-900"><button type="button" className="text-left text-brand-700 hover:underline" onClick={event => { event.stopPropagation(); setDetailId(i.id); }}>{i.requestNo}</button></td>
                    <td className="px-4 py-3">
                      <div className="font-semibold text-brand-700">{t("Phòng")} {i.roomCode}</div>
                      <div className="text-[10px] text-slate-500">{i.miniHouseName}</div>
                    </td>
                    <td className="max-w-xs px-4 py-3">
                      <div className="line-clamp-2 font-bold text-slate-900" title={i.title}>{i.title}</div>
                      <div className="line-clamp-2 text-[11px] text-slate-500">{categoryLabel(i.category)} — {i.description}</div>
                    </td>
                    <td className="px-4 py-3">{i.technicianName ?? <span className="italic text-slate-500">—</span>}</td>
                    <td className="max-w-[220px] px-4 py-3">
                      {i.taskProgress && <ProgressBadge progress={i.taskProgress} />}
                      {i.result && <div className="mt-1 line-clamp-2 text-[11px] text-slate-500">{i.result}</div>}
                      {i.failureReason && <div className="text-[11px] text-rose-700">{t("Lý do:")} {i.failureReason}</div>}
                    </td>
                    <td className="px-4 py-3"><StatusBadge status={i.status} /></td>
                    <td className="px-4 py-3 text-[11px] text-slate-500">
                      <div>{formatDateTime(i.createdAt)}</div>
                      <div>{formatDateTime(i.completedAt)}</div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination state={historyPage} unit={t("hồ sơ bảo trì")} />
          </>
        )}
      </Card>

      {detailId && (
        <RequestDetailDrawer
          load={() => api.historyRecord(detailId)}
          reloadKey={reloadKey}
          onClose={() => setDetailId(null)}
          actions={(d) =>
            isOwner && d.status === "Completed" && !d.assessment ? (
              <Button size="sm" onClick={() => setAssessTarget(d)}>{t("Đánh giá chi phí")}</Button>
            ) : undefined
          }
          viewer={isOwner ? "Owner" : undefined}
          costActions={isOwner ? (cost, d) => (
            <OwnerCostControls cost={cost} detail={d} onDone={(message) => { setToast(message); load(); setReloadKey((k) => k + 1); }} />
          ) : undefined}
        />
      )}
      {assessTarget && (
        <AssessmentModal
          detail={assessTarget}
          onClose={() => setAssessTarget(null)}
          onSubmit={async (input) => {
            const result = await api.assess(assessTarget.id, input);
            setAssessTarget(null);
            setToast(result.status === "Closed"
              ? t("Đã đánh giá chi phí và đóng hồ sơ {0}.", assessTarget.requestNo)
              : t("Đã gửi chi phí {0} cho cư dân xác nhận.", assessTarget.requestNo));
            setReloadKey((k) => k + 1);
            load();
          }}
        />
      )}
      <Toast message={toast} onDone={() => setToast(null)} />
    </div>
  );
}

function unique(pairs: (readonly [string, string])[]): [string, string][] {
  return [...new Map(pairs).entries()].sort((a, b) => a[1].localeCompare(b[1], "vi"));
}
