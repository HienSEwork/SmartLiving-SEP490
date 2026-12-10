import { useCallback, useEffect, useMemo, useState } from "react";
import { useSearchParams } from "react-router-dom";
import {
  MSG01,
  categoryLabel,
  describeError,
  type HistoryItem,
  type ReportableRoom,
  type RequestDetail,
  type RequestStatus,
  type RequestSummary,
} from "../../domain/entities/maintenance";
import { ReasonModal, RequestFormModal } from "../components/modals";
import { RequestDetailDrawer, type PendingCost } from "../components/RequestDetailDrawer";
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
  PriorityBadge,
  ProgressBadge,
  StatusBadge,
  Tabs,
  Toast,
  formatDateTime,
  formatMoney,
  useMaintenanceApi,
} from "../components/ui";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { t } from "../../../../shared/i18n/language";

type Tab = "confirm" | "pending" | "progress" | "charges" | "history" | "room";
type CardTab = "confirm" | "pending" | "progress" | "charges";
const IN_PROGRESS: RequestStatus[] = ["Assigned", "Accepted", "InProgress"];
const FINISHED: RequestStatus[] = ["Completed", "Closed", "Rejected", "Cancelled"];

const EMPTY_TAB: Record<CardTab, { title: string; hint: string }> = {
  confirm: { title: t("Không có chi phí nào cần bạn xác nhận"), hint: t("Khi chủ nhà đề nghị bạn chịu một phần chi phí sửa chữa, yêu cầu sẽ ở đây để bạn đồng ý hoặc không đồng ý.") },
  pending: { title: t("Không có yêu cầu nào chờ phân công"), hint: t("Bấm “Báo sự cố mới” khi trong phòng có thiết bị hư hỏng.") },
  progress: { title: t("Không có yêu cầu nào đang xử lý"), hint: t("Yêu cầu đã có kỹ thuật viên phụ trách sẽ ở đây.") },
  charges: { title: t("Bạn không có khoản chi phí nào cần trả"), hint: t("Khi chủ nhà đánh giá bạn chịu một phần chi phí sửa chữa, khoản đó sẽ ở đây đến khi được cộng vào khoản thu tháng của bạn hoặc chủ nhà xác nhận đã thu.") },
};

/** Resident screens of FE-10 (UC-45 … UC-49), "My Maintenance History" (UC-63) and the history of the occupied room (UC-62). */
export function ResidentMaintenancePage() {
  const api = useMaintenanceApi();
  const [tab, setTab] = useState<Tab>("pending");
  const [requests, setRequests] = useState<RequestSummary[] | null>(null);
  const [history, setHistory] = useState<HistoryItem[] | null>(null);
  // Finished records only: open requests are followed in their own tabs.
  const finished = useMemo(() => (history ?? []).filter((h) => FINISHED.includes(h.status)), [history]);
  const historyPage = usePagination(finished, 15);
  const [error, setError] = useState<string | null>(null);
  const [toast, setToast] = useState<string | null>(null);

  const [creating, setCreating] = useState(false);
  const [detailId, setDetailId] = useState<string | null>(null);
  // `?request=<id>` (e.g. from a notification link) opens that request's detail directly.
  const [searchParams, setSearchParams] = useSearchParams();
  const linkedRequest = searchParams.get("request");
  useEffect(() => {
    if (linkedRequest) setDetailId(linkedRequest);
  }, [linkedRequest]);
  const closeDetail = () => {
    setDetailId(null);
    if (linkedRequest) setSearchParams({}, { replace: true });
  };
  const [reloadKey, setReloadKey] = useState(0);
  const [editTarget, setEditTarget] = useState<RequestDetail | null>(null);
  const [cancelTarget, setCancelTarget] = useState<RequestDetail | null>(null);
  // BR-38: the resident's answer to the cost they are asked to pay (before or after the repair).
  const [disagreeTarget, setDisagreeTarget] = useState<{ cost: PendingCost; detail: RequestDetail } | null>(null);
  const [answering, setAnswering] = useState(false);
  const answer = async (cost: PendingCost, detail: RequestDetail, agree: boolean, note?: string) => {
    if (cost.quote) await api.answerQuoteShare(cost.quote.id, agree, cost.residentShare, note);
    else await api.answerAssessment(detail.id, agree, cost.residentShare, note);
  };

  const load = useCallback(() => {
    api.listRequests().then(setRequests).catch((e) => {
      setRequests([]);
      setError(describeError(e));
    });
    api.myHistory().then(setHistory).catch(() => setHistory([]));
  }, [api]);
  useEffect(load, [load]);

  const done = (message: string) => {
    setToast(message);
    load();
    setReloadKey((k) => k + 1);
  };

  const counts = useMemo(() => {
    const list = requests ?? [];
    return {
      pending: list.filter((r) => r.status === "Pending").length,
      progress: list.filter((r) => IN_PROGRESS.includes(r.status)).length,
      done: list.filter((r) => r.status === "Completed" || r.status === "Closed").length,
    };
  }, [requests]);

  // Each tab is what the resident can still do or follow: edit / cancel, watch the repair, pay their share.
  const queues = useMemo(() => {
    const list = requests ?? [];
    return {
      // BR-38: costs the resident has to agree to (before the repair) or confirm (after it).
      confirm: list.filter((r) => r.costConsent === "WaitingResident"),
      pending: list.filter((r) => r.status === "Pending"),
      progress: list.filter((r) => IN_PROGRESS.includes(r.status)),
      charges: list.filter((r) => r.residentShareDue != null),
    };
  }, [requests]);
  const isCardTab = tab === "confirm" || tab === "pending" || tab === "progress" || tab === "charges";
  const visible = isCardTab ? queues[tab] : [];
  // Open on the costs to confirm when there are any, so the resident does not miss them.
  const [autoTab, setAutoTab] = useState(false);
  useEffect(() => {
    if (!autoTab && requests) {
      setAutoTab(true);
      if (queues.confirm.length > 0) setTab("confirm");
    }
  }, [autoTab, requests, queues.confirm.length]);
  const requestPage = usePagination(visible, 10);
  const ownRequestIds = useMemo(() => new Set((requests ?? []).map((r) => r.id)), [requests]);
  const confirmIds = useMemo(() => new Set(queues.confirm.map((r) => r.id)), [queues.confirm]);
  // A share closed without the resident's agreement (BR-38) is listed but is not a debt: kept out of the total.
  const owed = queues.charges.filter((r) => r.costConsent !== "Unagreed").reduce((sum, r) => sum + (r.residentShareDue ?? 0), 0);
  const unagreed = queues.charges.filter((r) => r.costConsent === "Unagreed").reduce((sum, r) => sum + (r.residentShareDue ?? 0), 0);

  return (
    <div className="space-y-6">
      <PageBanner
        eyebrow={t("Cư dân")}
        title={t("Yêu cầu sửa chữa của tôi")}
        description={t("Báo sự cố trong phòng bạn đang ở, đính kèm hình ảnh, theo dõi tiến độ xử lý và xem lại lịch sử sửa chữa.")}
        actions={
          <Button onClick={() => setCreating(true)}>
            <Icon path={ICONS.plus} className="h-4 w-4" /> {t("Báo sự cố mới")}
          </Button>
        }
      />

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
        <KpiCard label={t("Đang chờ phân công")} value={counts.pending} hint={t("Bạn vẫn có thể sửa hoặc huỷ")} tone="blue" icon={ICONS.inbox} />
        <KpiCard label={t("Đang được xử lý")} value={counts.progress} hint={t("Đã có kỹ thuật viên phụ trách")} tone="amber" icon={ICONS.wrench} />
        <KpiCard label={t("Đã hoàn thành")} value={counts.done} hint={t("Đã sửa xong hoặc đã đóng hồ sơ")} tone="emerald" icon={ICONS.check} />
      </div>

      <ErrorBanner message={error} onClose={() => setError(null)} />

      <Card className="flex flex-col gap-3 p-4 lg:flex-row lg:items-center lg:justify-between">
        <Tabs<Tab>
          value={tab}
          onChange={setTab}
          items={[
            ...(queues.confirm.length > 0 || tab === "confirm"
              ? [{ value: "confirm" as Tab, label: t("Cần bạn xác nhận"), count: queues.confirm.length }]
              : []),
            { value: "pending", label: t("Chờ phân công"), count: requests ? queues.pending.length : undefined },
            { value: "progress", label: t("Đang xử lý"), count: requests ? queues.progress.length : undefined },
            { value: "charges", label: t("Chi phí cần trả"), count: requests ? queues.charges.length : undefined },
            { value: "history", label: t("Lịch sử sửa chữa"), count: history ? finished.length : undefined },
            { value: "room", label: t("Lịch sử phòng") },
          ]}
        />
        {tab === "charges" && queues.charges.length > 0 && (
          <span className="text-xs text-slate-500">
            {t("Tổng cần trả chủ nhà:")} <b className="text-amber-700">{formatMoney(owed)}</b>
            {unagreed > 0 && <> • {t("Chưa thống nhất:")} <b>{formatMoney(unagreed)}</b></>}
          </span>
        )}
      </Card>

      {isCardTab ? (
        requests === null ? (
          <Card><Loading /></Card>
        ) : visible.length === 0 ? (
          <Card><EmptyState title={EMPTY_TAB[tab].title} hint={EMPTY_TAB[tab].hint} /></Card>
        ) : (
          <>
          <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
            {requestPage.items.map((r) => (
              <button
                key={r.id}
                type="button"
                onClick={() => setDetailId(r.id)}
                className="rounded-3xl border border-slate-200 bg-white p-5 text-left shadow-sm transition-all hover:shadow-card-hover"
              >
                <div className="flex items-start justify-between gap-3">
                  <div>
                    <div className="font-mono text-[11px] font-bold text-slate-500">{r.requestNo} {t("• Phòng")} {r.roomCode}</div>
                    <div className="mt-1 line-clamp-2 text-sm font-bold text-slate-900" title={r.title}>{r.title}</div>
                    {r.costConsent === "WaitingResident" && (
                      <div className="mt-1 inline-flex rounded-full bg-amber-100 px-2 py-0.5 text-[10px] font-bold text-amber-800">{t("Cần bạn xác nhận chi phí")}</div>
                    )}
                    <div className="mt-0.5 text-[11px] text-slate-500">{categoryLabel(r.category)}</div>
                  </div>
                  <div className="flex flex-col items-end gap-1">
                    <StatusBadge status={r.status} />
                    {r.residentShareDue != null && (r.costConsent === "Unagreed" ? (
                      <span className="text-right text-[10px] font-bold text-slate-500" title={t("Bạn chưa đồng ý khoản này nên nó không tự cộng vào tiền tháng. Hãy trao đổi trực tiếp với chủ nhà.")}>
                        {t("Chưa thống nhất")} {formatMoney(r.residentShareDue)}
                        <span className="block font-normal">{t("Không tự cộng vào tiền tháng")}</span>
                      </span>
                    ) : (
                      <span className="text-[10px] font-bold text-amber-700">{t("Cần trả")} {formatMoney(r.residentShareDue)}</span>
                    ))}
                  </div>
                </div>
                <div className="mt-4 flex flex-wrap items-center justify-between gap-2 border-t border-slate-100 pt-3 text-[11px] text-slate-500">
                  <span className="flex items-center gap-2"><PriorityBadge priority={r.priority} /> {t("Gửi lúc")} {formatDateTime(r.createdAt)}</span>
                  <span>{r.technicianName ? <>{t("Kỹ thuật viên:")} <b className="text-slate-900">{r.technicianName}</b></> : t("Chưa có kỹ thuật viên")}</span>
                </div>
              </button>
            ))}
          </div>
          <Pagination state={requestPage} unit={t("yêu cầu")} />
          </>
        )
      ) : tab === "room" ? (
        <RoomHistoryTab ownRequestIds={ownRequestIds} onOpen={setDetailId} />
      ) : (
        <Card className="overflow-hidden">
          {history === null ? (
            <Loading />
          ) : finished.length === 0 ? (
            <EmptyState title={t("Chưa có lịch sử sửa chữa")} hint={t("Yêu cầu đã hoàn thành, đã đóng hoặc đã huỷ sẽ ở đây.")} />
          ) : (
            <>
            <table className="w-full text-left text-xs">
              <thead className="border-b border-slate-200 bg-slate-50 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                <tr>
                  <th className="px-4 py-3">{t("Mã")}</th>
                  <th className="px-4 py-3">{t("Sự cố")}</th>
                  <th className="px-4 py-3">{t("Kỹ thuật viên")}</th>
                  <th className="px-4 py-3">{t("Kết quả")}</th>
                  <th className="px-4 py-3">{t("Trạng thái")}</th>
                  <th className="px-4 py-3 text-right">{t("Thao tác")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200">
                {historyPage.items.map((h) => (
                  <tr key={h.id} className="cursor-pointer hover:bg-slate-50/60" onClick={() => setDetailId(h.id)}>
                    <td className="whitespace-nowrap px-4 py-3 font-mono font-bold">{h.requestNo}</td>
                    <td className="px-4 py-3"><b className="line-clamp-2" title={h.title}>{h.title}</b><div className="text-[11px] text-slate-500">{t("Phòng")} {h.roomCode}</div></td>
                    <td className="px-4 py-3">{h.technicianName ?? "—"}</td>
                    <td className="px-4 py-3">{h.taskProgress ? <ProgressBadge progress={h.taskProgress} /> : "—"}{h.result && <div className="mt-1 text-[11px] text-slate-500">{h.result}</div>}</td>
                    <td className="px-4 py-3">
                      <StatusBadge status={h.status} />
                      {confirmIds.has(h.id) && <div className="mt-1 text-[10px] font-bold text-amber-500">{t("Cần bạn xác nhận chi phí")}</div>}
                    </td>
                    <td className="px-4 py-3 text-right" onClick={(e) => e.stopPropagation()}><Button size="sm" variant="secondary" onClick={() => setDetailId(h.id)}>{t("Chi tiết")}</Button></td>
                  </tr>
                ))}
              </tbody>
            </table>
            <Pagination state={historyPage} unit={t("hồ sơ bảo trì")} />
            </>
          )}
        </Card>
      )}

      {detailId && (
        <RequestDetailDrawer
          load={() => api.getRequest(detailId)}
          reloadKey={reloadKey}
          onClose={closeDetail}
          actions={(d) =>
            d.canEdit || d.canCancel ? (
              <>
                {d.canEdit && <Button size="sm" variant="secondary" onClick={() => setEditTarget(d)}>{t("Sửa yêu cầu")}</Button>}
                {d.canCancel && <Button size="sm" variant="danger" onClick={() => setCancelTarget(d)}>{t("Huỷ yêu cầu")}</Button>}
              </>
            ) : (
              <span className="text-[11px] italic text-slate-500">{t("Yêu cầu đã được tiếp nhận xử lý nên không thể chỉnh sửa hoặc huỷ.")}</span>
            )
          }
          costActions={(cost, d) => cost.state === "WaitingResident" ? (
            <>
              <Button
                size="sm"
                busy={answering}
                onClick={async () => {
                  setAnswering(true);
                  try {
                    await answer(cost, d, true);
                    done(cost.stage === "Quote"
                      ? t("Bạn đã đồng ý chi phí. Kỹ thuật viên sẽ bắt đầu sửa.")
                      : t("Bạn đã xác nhận chi phí. Hồ sơ đã đóng."));
                  } catch (e) {
                    setError(describeError(e));
                  } finally {
                    setAnswering(false);
                  }
                }}
              >
                {cost.stage === "Quote" ? t("Đồng ý trả {0}", formatMoney(cost.residentShare)) : t("Xác nhận trả {0}", formatMoney(cost.residentShare))}
              </Button>
              <Button size="sm" variant="danger" onClick={() => setDisagreeTarget({ cost, detail: d })}>{t("Không đồng ý")}</Button>
            </>
          ) : (
            <span className="text-[11px] italic text-slate-600">{t("Bạn đã gửi ý kiến. Đang chờ chủ nhà phản hồi.")}</span>
          )}
        />
      )}

      {disagreeTarget && (
        <ReasonModal
          danger
          required
          title={t("Không đồng ý chi phí")}
          subtitle={t("{0} • phần bạn được đề nghị chịu: {1}", disagreeTarget.detail.requestNo, formatMoney(disagreeTarget.cost.residentShare))}
          label={t("Lý do (chủ nhà sẽ thấy)")}
          confirmText={t("Gửi ý kiến")}
          onClose={() => setDisagreeTarget(null)}
          onSubmit={async (reason) => {
            await answer(disagreeTarget.cost, disagreeTarget.detail, false, reason);
            setDisagreeTarget(null);
            done(t("Đã gửi ý kiến cho chủ nhà."));
          }}
        />
      )}

      {creating && (
        <RequestFormModal
          onClose={() => setCreating(false)}
          onSubmit={async (input, images) => {
            const created = await api.createRequest(input, images);
            setCreating(false);
            done(t("Đã gửi yêu cầu {0}. Chủ nhà đã được thông báo.", created.requestNo));
            setDetailId(created.id);
          }}
        />
      )}
      {editTarget && (
        <RequestFormModal
          initial={editTarget}
          onClose={() => setEditTarget(null)}
          onSubmit={async (input, images) => {
            await api.updateRequest(editTarget.id, input, images);
            setEditTarget(null);
            done(t("Đã cập nhật {0}.", editTarget.requestNo));
          }}
        />
      )}
      {cancelTarget && (
        <ReasonModal
          danger
          title={t("Huỷ yêu cầu sửa chữa")}
          subtitle={`${cancelTarget.requestNo} • ${cancelTarget.title}`}
          label={t("Lý do huỷ (không bắt buộc)")}
          confirmText={t("Huỷ yêu cầu")}
          onClose={() => setCancelTarget(null)}
          onSubmit={async (reason) => {
            await api.cancelRequest(cancelTarget.id, reason);
            setCancelTarget(null);
            done(t("Đã huỷ {0}.", cancelTarget.requestNo));
          }}
        />
      )}
      <Toast message={toast} onDone={() => setToast(null)} />
    </div>
  );
}

/**
 * UC-62 for a resident: earlier issues of the room they currently occupy (also reported by previous occupants, without
 * their names), to see whether a problem keeps coming back. Records of other residents cannot be opened.
 */
function RoomHistoryTab({ ownRequestIds, onOpen }: { ownRequestIds: Set<string>; onOpen: (id: string) => void }) {
  const api = useMaintenanceApi();
  const [rooms, setRooms] = useState<ReportableRoom[] | null>(null);
  const [roomId, setRoomId] = useState("");
  const [items, setItems] = useState<HistoryItem[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api.reportableRooms()
      .then((list) => {
        setRooms(list);
        if (list.length > 0) setRoomId(list[0].roomId);
      })
      .catch((e) => {
        setRooms([]);
        setError(describeError(e));
      });
  }, [api]);

  useEffect(() => {
    if (!roomId) return;
    let cancelled = false;
    setItems(null);
    api.roomHistory(roomId)
      .then((list) => !cancelled && setItems(list))
      .catch((e) => {
        if (cancelled) return;
        setItems([]);
        setError(describeError(e));
      });
    return () => {
      cancelled = true;
    };
  }, [api, roomId]);

  return (
    <Card className="overflow-hidden">
      <ErrorBanner message={error} onClose={() => setError(null)} />
      {rooms !== null && rooms.length > 1 && (
        <div className="border-b border-slate-200 p-4">
          <select
            className="rounded-xl border border-slate-300 bg-white p-2 text-xs text-slate-900 focus:border-brand-600 focus:outline-none"
            value={roomId}
            onChange={(e) => setRoomId(e.target.value)}
          >
            {rooms.map((r) => <option key={r.roomId} value={r.roomId}>{t("Phòng")} {r.roomCode} • {r.miniHouseName}</option>)}
          </select>
        </div>
      )}
      {rooms === null || (roomId && items === null) ? (
        <Loading />
      ) : rooms.length === 0 ? (
        <EmptyState title={t("Bạn chưa có phòng đang ở")} hint={t("Lịch sử phòng chỉ xem được khi bạn đang ở phòng đó.")} />
      ) : items !== null && items.length === 0 ? (
        <EmptyState title={MSG01} hint={t("Phòng này chưa có sự cố nào được ghi nhận.")} />
      ) : (
        <table className="w-full text-left text-xs">
          <thead className="border-b border-slate-200 bg-slate-50 text-[11px] font-bold uppercase tracking-wider text-slate-500">
            <tr>
              <th className="px-4 py-3">{t("Ngày báo")}</th>
              <th className="px-4 py-3">{t("Sự cố")}</th>
              <th className="px-4 py-3">{t("Kết quả xử lý")}</th>
              <th className="px-4 py-3">{t("Trạng thái")}</th>
              <th className="px-4 py-3 text-right">{t("Thao tác")}</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-200">
            {(items ?? []).map((h) => (
              <tr key={h.id} className={ownRequestIds.has(h.id) ? "cursor-pointer hover:bg-slate-50/60" : undefined} onClick={ownRequestIds.has(h.id) ? () => onOpen(h.id) : undefined}>
                <td className="px-4 py-3 text-slate-500">{formatDateTime(h.createdAt)}</td>
                <td className="px-4 py-3"><b className="line-clamp-2" title={h.title}>{h.title}</b><div className="text-[11px] text-slate-500">{categoryLabel(h.category)}</div></td>
                <td className="px-4 py-3">
                  {h.taskProgress ? <ProgressBadge progress={h.taskProgress} /> : "—"}
                  {(h.result || h.failureReason) && (
                    <div className="mt-1 text-[11px] text-slate-500">{h.result}{h.failureReason && ` — ${h.failureReason}`}</div>
                  )}
                </td>
                <td className="px-4 py-3"><StatusBadge status={h.status} /></td>
                <td className="px-4 py-3 text-right" onClick={(e) => e.stopPropagation()}>
                  {ownRequestIds.has(h.id)
                    ? <Button size="sm" variant="secondary" onClick={() => onOpen(h.id)}>{t("Chi tiết")}</Button>
                    : <span className="text-[10px] italic text-slate-500">{t("Người thuê trước báo")}</span>}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </Card>
  );
}
