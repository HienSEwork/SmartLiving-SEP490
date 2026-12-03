import { WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { useCallback, useEffect, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { AlertTriangle, Camera, CheckCircle2, ClipboardList, Sparkles, Trash2, TrendingUp, Wrench, X } from "lucide-react";
import { AnomalyAlertsPanel } from "../components/AnomalyAlertsPanel";
import { ConfirmDialog } from "../components/ConfirmDialog";
import { useAuth } from "../../../auth";
import { aiApi, AiApiError } from "../../data/datasources/aiApi";
import {
  adviceText,
  AI_RULES,
  CLEAN_UP_OPTIONS,
  cleanUpTargets,
  confidenceText,
  isKnown,
  observationOf,
  stepsOf,
  EQUIPMENT,
  escalateDraft,
  faultText,
  MSG01,
  monthOf,
  monthsOf,
  periodText,
  validateDiagnose,
  validateEscalate,
  type Diagnosis,
  type DiagnoseErrors,
  type DiagnoseInput,
  type EscalateInput,
} from "../../domain/entities/ai";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { codeLabel, formatDateTime } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";
import { hasAllowedContent } from "../../../../shared/lib/fileType";

const STATUS: Record<string, string> = { Pending: t("Chờ xử lý"), Assigned: t("Đã phân công"), Accepted: t("Thợ đã nhận"), InProgress: t("Đang sửa") };

type Notice = { kind: "success" | "error"; text: string; link?: { to: string; label: string } };

type Tab = "diagnosis" | "anomalies";

const TABS: { id: Tab; label: string; icon: typeof Sparkles }[] = [
  { id: "diagnosis", label: t("Chẩn đoán sự cố"), icon: Sparkles },
  { id: "anomalies", label: t("Cảnh báo tiêu thụ"), icon: TrendingUp },
];

const card = "rounded-2xl border border-slate-200 bg-white p-5";
const field = "w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-600 focus:outline-none focus:ring-1 focus:ring-blue-600";
const errorText = (e: unknown) => (e instanceof Error ? e.message : t("Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau."));
const when = (value: string) => formatDateTime(value);

export function AiDiagnosisPage() {
  const { authFetch, user } = useAuth();
  const isOwner = user?.role === "OWNER";
  const [items, setItems] = useState<Diagnosis[] | null>(null);
  const [rooms, setRooms] = useState<Record<string, string>>({});
  const [loadError, setLoadError] = useState<string | null>(null);
  const [current, setCurrent] = useState<Diagnosis | null>(null);
  const [note, setNote] = useState("");
  const [escalating, setEscalating] = useState<Diagnosis | null>(null);
  const [notice, setNotice] = useState<Notice | null>(null);
  const [removing, setRemoving] = useState<Diagnosis | "old" | null>(null);
  const [days, setDays] = useState<number>(CLEAN_UP_OPTIONS[0].days);
  const [busy, setBusy] = useState(false);
  const [params, setParams] = useSearchParams();
  const tab: Tab = params.get("tab") === "anomalies" ? "anomalies" : "diagnosis";
  const setTab = (next: Tab) => setParams(next === "anomalies" ? { tab: next } : {}, { replace: true });

  const load = useCallback(async () => {
    setLoadError(null);
    try {
      setItems(await aiApi.list(authFetch));
      if (isOwner) setRooms(await aiApi.roomCodes(authFetch).catch(() => ({})));
    } catch (e) {
      setLoadError(errorText(e));
    }
  }, [authFetch, isOwner]);

  useEffect(() => {
    void load();
  }, [load]);

  const open = async (d: Diagnosis) => {
    try {
      setCurrent(await aiApi.get(authFetch, d.id));
      setNote("");
    } catch (e) {
      setNotice({ kind: "error", text: errorText(e) });
      if (e instanceof AiApiError && e.status === 404) {
        setCurrent(null);
        void load();
      }
    }
  };

  const update = (d: Diagnosis) => {
    setCurrent(d);
    setItems((list) => [d, ...(list ?? []).filter((x) => x.id !== d.id)]);
  };

  const remove = async () => {
    if (!removing) return;
    setBusy(true);
    try {
      if (removing === "old") {
        const targets = cleanUpTargets(items ?? [], days);
        const { deletedCount } = await aiApi.cleanUp(authFetch, days);
        setNotice({ kind: "success", text: deletedCount > 0 ? t("Đã xoá {0} chẩn đoán cũ.", deletedCount) : t("Không có chẩn đoán nào cần dọn.") });
        if (current && targets.some((d) => d.id === current.id)) setCurrent(null);
        void load();
      } else {
        const { message } = await aiApi.remove(authFetch, removing.id);
        setNotice({ kind: "success", text: message ?? t("Đã xoá chẩn đoán.") });
        setItems((list) => (list ?? []).filter((x) => x.id !== removing.id));
        if (current?.id === removing.id) setCurrent(null);
      }
    } catch (e) {
      setNotice({ kind: "error", text: errorText(e) });
      if (e instanceof AiApiError && (e.status === 404 || e.status === 409)) void load();
    } finally {
      setBusy(false);
      setRemoving(null);
    }
  };

  return (
    <div className="space-y-6">
      <WorkspaceHeading title={t("Trợ lý AI")} description={isOwner
        ? t("Tra cứu chẩn đoán thiết bị và cảnh báo tiêu thụ điện nước của từng phòng.")
        : t("Gửi ảnh sự cố để tham khảo gợi ý xử lý ban đầu.")} />

      <div role="tablist" aria-label={t("Trợ lý AI")} className="flex gap-1 overflow-x-auto rounded-2xl border border-slate-200 bg-white p-1.5">
        {TABS.map(({ id, label, icon: Icon }) => (
          <button key={id} type="button" role="tab" aria-selected={tab === id} onClick={() => setTab(id)}
            className={`flex shrink-0 items-center gap-2 rounded-xl px-4 py-2 text-sm font-semibold transition ${tab === id ? "bg-blue-600 text-white" : "text-slate-600 hover:bg-slate-50"}`}>
            <Icon className="h-4 w-4" aria-hidden="true" /> {label}
          </button>
        ))}
      </div>

      {tab === "anomalies" ? <AnomalyAlertsPanel isOwner={isOwner} /> : (
      <>
      <p className="flex items-start gap-2 rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900">
        <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
        {t("Kết quả AI chỉ để tham khảo, không thay thế việc kiểm tra của kỹ thuật viên. Không tự tháo thiết bị hoặc chạm vào dây điện khi chưa ngắt nguồn. Ảnh được gửi tới dịch vụ AI Gemini của Google để phân tích; không chụp người hoặc giấy tờ cá nhân.")}
      </p>

      {notice && (
        <div role="status" className={`flex items-start justify-between gap-3 rounded-xl border px-4 py-3 text-sm ${notice.kind === "success" ? "border-emerald-200 bg-emerald-50 text-emerald-800" : "border-rose-200 bg-rose-50 text-rose-700"}`}>
          <span>
            {notice.text}
            {notice.link && <> <Link to={notice.link.to} className="font-semibold underline">{notice.link.label}</Link></>}
          </span>
          <button type="button" onClick={() => setNotice(null)} aria-label={t("Đóng")} className="shrink-0"><X className="h-4 w-4" /></button>
        </div>
      )}

      {!isOwner && (
        <div className="grid gap-6 lg:grid-cols-5">
          <DiagnoseForm
            className="lg:col-span-3"
            onDone={(d, text, message, chosen) => {
              update(d);
              setNote(text);
              const other = chosen && d.equipmentType && chosen !== d.equipmentType
                ? t(" Bạn chọn \"{0}\" nhưng ảnh là \"{1}\", kết quả theo thiết bị trong ảnh.", chosen, d.equipmentType) : "";
              setNotice({ kind: d.fallback ? "error" : "success", text: (message ?? t("Đã chẩn đoán xong.")) + other });
            }}
            onError={(text) => setNotice({ kind: "error", text })}
          />
          <div className="lg:col-span-2">
            {current ? (
              <Result d={current} onEscalate={() => setEscalating(current)} />
            ) : (
              <div className="flex h-full min-h-48 flex-col justify-center rounded-2xl border border-sky-200 bg-sky-50 p-6 text-sm text-slate-600">
                <Sparkles className="mb-2 h-6 w-6 text-blue-600" aria-hidden="true" />
                <h2 className="mb-2 text-lg font-semibold text-slate-900">{t("Gợi ý tham khảo")}</h2>
                {t("Sau khi bạn gửi ảnh thiết bị, kết quả chẩn đoán và hướng dẫn xử lý sẽ xuất hiện ở đây.")}
              </div>
            )}
          </div>
        </div>
      )}

      {isOwner && current && <Result d={current} room={rooms[current.roomId]} onClose={() => setCurrent(null)} />}

      <History items={items} rooms={rooms} showRoom={isOwner} error={loadError} onRetry={() => void load()} onOpen={(d) => void open(d)} selectedId={current?.id}
        onDelete={isOwner ? undefined : setRemoving} onCleanUp={isOwner ? undefined : () => setRemoving("old")} />

      {removing === "old" && (
        <ConfirmDialog title={t("Dọn chẩn đoán cũ")} confirmLabel={t("Xoá")} tone="danger" busy={busy} onConfirm={() => void remove()} onClose={() => setRemoving(null)}>
          <label className="block">
            <span className="mb-1 block font-medium text-slate-700">{t("Xoá các chẩn đoán")}</span>
            <select value={days} onChange={(e) => setDays(Number(e.target.value))} disabled={busy} className={field}>
              {CLEAN_UP_OPTIONS.map((o) => <option key={o.days} value={o.days}>{o.label}</option>)}
            </select>
          </label>
          <p>{t("Sẽ xoá")} <b>{cleanUpTargets(items ?? [], days).length}</b> {t("chẩn đoán. Chẩn đoán đã gửi kèm yêu cầu sửa chữa được giữ lại. Thao tác này không thể hoàn tác.")}</p>
        </ConfirmDialog>
      )}

      {removing && removing !== "old" && (
        <ConfirmDialog title={t("Xoá chẩn đoán?")} confirmLabel={t("Xoá")} tone="danger" busy={busy} onConfirm={() => void remove()} onClose={() => setRemoving(null)}>
          <p>{t("Chẩn đoán")} <b>{faultText(removing)}</b> {t("lúc")} {when(removing.createdAt)} {t("sẽ bị xoá khỏi lịch sử. Thao tác này không thể hoàn tác.")}</p>
        </ConfirmDialog>
      )}

      {escalating && (
        <EscalateDialog
          d={escalating}
          note={note}
          onClose={() => setEscalating(null)}
          onDone={(requestNo) => {
            setEscalating(null);
            void open(escalating);
            setNotice({ kind: "success", text: t("Đã tạo yêu cầu sửa chữa {0}, kèm kết quả chẩn đoán.", requestNo), link: { to: "/my-maintenance", label: t("Xem yêu cầu") } });
          }}
        />
      )}
      </>
      )}
    </div>
  );
}

function DiagnoseForm({ className, onDone, onError }: {
  className: string;
  onDone: (d: Diagnosis, note: string, message: string | null, chosen: string) => void;
  onError: (text: string) => void;
}) {
  const { authFetch } = useAuth();
  const empty: DiagnoseInput = { equipment: "", description: "", image: null };
  const [form, setForm] = useState<DiagnoseInput>(empty);
  const [errors, setErrors] = useState<DiagnoseErrors>({});
  const [busy, setBusy] = useState(false);
  const [fileKey, setFileKey] = useState(0);
  const preview = useMemo(() => (form.image ? URL.createObjectURL(form.image) : null), [form.image]);

  useEffect(() => () => {
    if (preview) URL.revokeObjectURL(preview);
  }, [preview]);

  const edit = <K extends keyof DiagnoseInput>(key: K, value: DiagnoseInput[K]) => {
    setForm((f) => ({ ...f, [key]: value }));
    setErrors((e) => ({ ...e, [key]: undefined }));
  };

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    const found = validateDiagnose(form);
    if (!found.image && form.image && !(await hasAllowedContent(form.image, AI_RULES.imageTypes))) {
      found.image = t("Tệp không đúng định dạng ảnh (có thể đã bị đổi đuôi). Vui lòng chọn ảnh JPG, PNG hoặc WebP.");
    }
    setErrors(found);
    if (Object.keys(found).length > 0) return;
    setBusy(true);
    try {
      const { data, message } = await aiApi.diagnose(authFetch, form);
      onDone(data, form.description, message, form.equipment);
      setForm(empty);
      setFileKey((k) => k + 1);
    } catch (e) {
      if (e instanceof AiApiError && (e.field === "image" || e.field === "description" || e.field === "equipmentType")) {
        setErrors({ [e.field === "equipmentType" ? "equipment" : e.field]: e.message });
      } else onError(errorText(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <form onSubmit={submit} noValidate className={`${card} space-y-4 ${className}`}>
      <h2 className="flex items-center gap-2 font-semibold text-slate-900"><Camera className="h-4 w-4 text-blue-600" aria-hidden="true" /> {t("Gửi ảnh thiết bị")}</h2>
      <label className="block text-sm">
        <span className="mb-1 block font-semibold text-slate-700">{t("Thiết bị (không bắt buộc)")}</span>
        <select value={form.equipment} onChange={(e) => edit("equipment", e.target.value)} className={field}>
          <option value="">{t("Tự nhận diện từ ảnh")}</option>
          {EQUIPMENT.map((x) => <option key={x.value} value={x.value}>{x.value}</option>)}
        </select>
        <span className="mt-1 block text-xs text-slate-400">{t("AI nhận diện thiết bị từ ảnh; nếu khác với loại bạn chọn, kết quả theo ảnh.")}</span>
      </label>
      <div className="text-sm">
        <span className="mb-1 block font-semibold text-slate-700">{t("Ảnh thiết bị *")}</span>
        <input key={fileKey} type="file" accept={AI_RULES.imageTypes.join(",")} onChange={(e) => edit("image", e.target.files?.[0] ?? null)}
          className="w-full text-xs text-slate-500 file:mr-2 file:rounded-lg file:border-0 file:bg-blue-50 file:px-3 file:py-1.5 file:text-xs file:font-bold file:text-blue-700" />
        {preview && <img src={preview} alt={t("Ảnh thiết bị đã chọn")} className="mt-2 max-h-48 w-full rounded-lg border border-slate-200 object-contain" />}
        <p className="mt-1 text-xs text-slate-400">{t("JPG, PNG hoặc WebP, tối đa 5 MB. Chụp rõ chỗ hỏng, đèn báo hoặc mã lỗi.")}</p>
        {errors.image && <p className="mt-1 text-xs font-semibold text-rose-600">{errors.image}</p>}
      </div>
      <label className="block text-sm">
        <span className="mb-1 block font-semibold text-slate-700">{t("Mô tả (không bắt buộc)")}</span>
        <textarea rows={3} maxLength={AI_RULES.maxDescription} value={form.description} onChange={(e) => edit("description", e.target.value)}
          placeholder={t("Ví dụ: Bật máy lạnh 10 phút vẫn không ra hơi lạnh, đèn Timer nhấp nháy.")} className={field} />
        <span className="mt-1 block text-right text-xs text-slate-400">{form.description.length}/{AI_RULES.maxDescription}</span>
        {errors.description && <p className="text-xs font-semibold text-rose-600">{errors.description}</p>}
      </label>
      <button type="submit" disabled={busy} className="inline-flex w-full items-center justify-center gap-2 rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-60">
        <Sparkles className="h-4 w-4" aria-hidden="true" /> {busy ? t("AI đang phân tích…") : t("Chẩn đoán")}
      </button>
    </form>
  );
}

function Result({ d, room, onEscalate, onClose }: { d: Diagnosis; room?: string; onEscalate?: () => void; onClose?: () => void }) {
  return (
    <section className="space-y-4 rounded-2xl border border-sky-200 bg-sky-50 p-5" aria-label={t("Kết quả chẩn đoán")}>
      <div className="flex items-start justify-between gap-3">
        <div>
          <p className="text-xs font-semibold uppercase text-slate-500">{d.equipmentType ? codeLabel(d.equipmentType) : t("Thiết bị")}{room ? t(" · Phòng {0}", room) : ""} · {when(d.createdAt)}</p>
          <h2 className="mt-1 text-lg font-bold text-slate-900">{faultText(d)}</h2>
          {isKnown(d) && <p className="text-sm text-slate-500">{t("Độ tin cậy")} {confidenceText(d)}</p>}
        </div>
        {onClose && <button type="button" onClick={onClose} aria-label={t("Đóng")} className="rounded-lg p-1 text-slate-400 hover:bg-slate-100"><X className="h-4 w-4" /></button>}
      </div>

      {observationOf(d) && (
        <div className="rounded-lg border border-blue-100 bg-blue-50 p-3 text-sm text-blue-900">
          <p className="text-xs font-semibold uppercase text-blue-700">{t("AI quan sát được trong ảnh")}</p>
          <p className="mt-1">{observationOf(d)}</p>
        </div>
      )}

      {adviceText(d) && <p className="rounded-lg bg-amber-50 p-3 text-sm text-amber-900">{adviceText(d)}</p>}

      <div>
        <h3 className="mb-2 text-sm font-semibold text-slate-900">{t("Hướng dẫn xử lý")}</h3>
        {stepsOf(d).length === 0 ? (
          <p className="text-sm text-slate-500">{MSG01}</p>
        ) : (
          <ol className="space-y-2">
            {stepsOf(d).map((s, i) => (
              <li key={i} className="flex gap-3 text-sm text-slate-700">
                <span className="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-blue-50 text-xs font-bold text-blue-700">{i + 1}</span>
                <span className="pt-0.5">{s}</span>
              </li>
            ))}
          </ol>
        )}
      </div>

      {d.requestId ? (
        <p className="flex items-center gap-2 rounded-lg bg-emerald-50 p-3 text-sm text-emerald-800">
          <CheckCircle2 className="h-4 w-4 shrink-0" aria-hidden="true" /> {t("Đã tạo yêu cầu sửa chữa từ chẩn đoán này.")}
          {onEscalate && <Link to="/my-maintenance" className="font-semibold underline">{t("Xem yêu cầu")}</Link>}
        </p>
      ) : onEscalate && (
        <button type="button" onClick={onEscalate} className={`inline-flex items-center gap-2 rounded-lg px-4 py-2 text-sm font-semibold ${d.needsTechnician ? "bg-blue-600 text-white hover:bg-blue-700" : "border border-slate-300 text-slate-700 hover:bg-slate-50"}`}>
          <Wrench className="h-4 w-4" aria-hidden="true" /> {t("Tạo yêu cầu sửa chữa")}
        </button>
      )}
    </section>
  );
}

function History({ items, rooms, showRoom, error, onRetry, onOpen, selectedId, onDelete, onCleanUp }: {
  items: Diagnosis[] | null;
  rooms: Record<string, string>;
  showRoom: boolean;
  error: string | null;
  onRetry: () => void;
  onOpen: (d: Diagnosis) => void;
  selectedId?: string;
  onDelete?: (d: Diagnosis) => void;
  onCleanUp?: () => void;
}) {
  const [month, setMonth] = useState("");
  const months = useMemo(() => monthsOf(items ?? []), [items]);
  useEffect(() => {
    if (month && !months.includes(month)) setMonth("");
  }, [month, months]);
  const shown = useMemo(() => (items ?? []).filter((d) => !month || monthOf(d.createdAt) === month), [items, month]);
  const page = usePagination(shown, 10);
  const canClean = !!onCleanUp && (items ?? []).some((d) => !d.requestId);
  return (
    <section className={card}>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="flex items-center gap-2 font-semibold text-slate-900"><ClipboardList className="h-4 w-4 text-blue-600" aria-hidden="true" /> {showRoom ? t("Lịch sử chẩn đoán") : t("Các lần chẩn đoán của tôi")}</h2>
        <div className="flex flex-wrap items-center gap-2">
          {months.length > 0 && (
            <select value={month} onChange={(e) => setMonth(e.target.value)} aria-label={t("Lọc theo tháng")}
              className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm text-slate-700 focus:border-blue-600 focus:outline-none focus:ring-1 focus:ring-blue-600">
              <option value="">{t("Tất cả tháng")}</option>
              {months.map((m) => <option key={m} value={m}>{t("Tháng")} {periodText(m)}</option>)}
            </select>
          )}
          {canClean && (
            <button type="button" onClick={onCleanUp}
              className="flex items-center gap-1.5 rounded-lg border border-slate-300 px-3 py-1.5 text-sm font-semibold text-slate-700 hover:border-rose-300 hover:bg-rose-50 hover:text-rose-700">
              <Trash2 className="h-4 w-4" aria-hidden="true" /> {t("Dọn chẩn đoán cũ")}
            </button>
          )}
        </div>
      </div>
      {error ? (
        <div role="alert" className="mt-3 flex items-center justify-between rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
          <button type="button" onClick={onRetry} className="font-semibold hover:underline">{t("Thử lại")}</button>
        </div>
      ) : items === null ? (
        <div className="mt-3 space-y-2">{[1, 2, 3].map((i) => <div key={i} className="h-12 animate-pulse rounded-lg bg-slate-100" />)}</div>
      ) : shown.length === 0 ? (
        <p className="mt-3 text-sm text-slate-500">{MSG01}</p>
      ) : (
        <>
          <ul className="mt-3 divide-y divide-slate-100">
            {page.items.map((d) => (
              <li key={d.id} className={`flex items-center gap-1 hover:bg-slate-50 ${d.id === selectedId ? "bg-blue-50/60" : ""}`}>
                <button type="button" onClick={() => onOpen(d)}
                  className="flex min-w-0 flex-1 items-center justify-between gap-3 px-2 py-3 text-left text-sm">
                  <span className="min-w-0">
                    <span className="block font-semibold text-slate-900">{faultText(d)}</span>
                    <span className="block text-xs text-slate-500">
                      {d.equipmentType ? codeLabel(d.equipmentType) : t("Thiết bị")}{showRoom ? t(" · Phòng {0}", rooms[d.roomId] ?? "—") : ""} · {when(d.createdAt)}
                    </span>
                  </span>
                  <span className={`shrink-0 rounded-full px-2.5 py-0.5 text-xs font-semibold ${d.requestId ? "bg-emerald-50 text-emerald-700" : d.needsTechnician ? "bg-amber-50 text-amber-700" : "bg-slate-100 text-slate-600"}`}>
                    {d.requestId ? t("Đã tạo yêu cầu") : d.needsTechnician ? t("Nên gọi thợ") : t("Tự xử lý được")}
                  </span>
                </button>
                {onDelete && (
                  d.requestId ? <span className="w-9 shrink-0" aria-hidden="true" /> : (
                    <button type="button" onClick={() => onDelete(d)} aria-label={t("Xoá chẩn đoán")} title={t("Xoá chẩn đoán")}
                      className="shrink-0 rounded-lg p-2 text-slate-400 hover:bg-rose-50 hover:text-rose-600">
                      <Trash2 className="h-4 w-4" aria-hidden="true" />
                    </button>
                  )
                )}
              </li>
            ))}
          </ul>
          <Pagination state={page} unit={t("lần chẩn đoán")} className="mt-3" />
        </>
      )}
    </section>
  );
}

function EscalateDialog({ d, note, onClose, onDone }: { d: Diagnosis; note: string; onClose: () => void; onDone: (requestNo: string) => void }) {
  const { authFetch } = useAuth();
  const [form, setForm] = useState<EscalateInput>(() => escalateDraft(d, note));
  const [errors, setErrors] = useState<Partial<Record<keyof EscalateInput, string>>>({});
  const [busy, setBusy] = useState(false);
  const [failure, setFailure] = useState<string | null>(null);
  const [open, setOpen] = useState<{ id: string; requestNo: string; title: string; status: string }[]>([]);

  const [image, setImage] = useState<File | null>(null);
  const preview = useMemo(() => (image ? URL.createObjectURL(image) : null), [image]);

  useEffect(() => {
    aiApi.openRequests(authFetch, d).then(setOpen).catch(() => setOpen([]));
    void aiApi.image(authFetch, d.id).then(setImage);
  }, [authFetch, d]);

  useEffect(() => () => {
    if (preview) URL.revokeObjectURL(preview);
  }, [preview]);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && !busy && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [busy, onClose]);

  const submit = async () => {
    const found = validateEscalate(form);
    setErrors(found);
    if (Object.keys(found).length > 0) return;
    setBusy(true);
    setFailure(null);
    try {
      onDone((await aiApi.escalate(authFetch, d, form, image)).requestNo);
    } catch (e) {
      setFailure(errorText(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="fixed inset-0 z-[60] flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-sm" onMouseDown={() => !busy && onClose()}>
      <div role="dialog" aria-modal="true" aria-label={t("Tạo yêu cầu sửa chữa")} className="w-full max-w-lg rounded-2xl bg-white p-6 shadow-2xl" onMouseDown={(e) => e.stopPropagation()}>
        <div className="flex items-start justify-between gap-4">
          <div>
            <h2 className="text-lg font-bold text-slate-900">{t("Tạo yêu cầu sửa chữa")}</h2>
            <p className="mt-1 text-sm text-slate-500">{t("Kết quả chẩn đoán được gửi kèm để kỹ thuật viên nắm trước tình trạng.")}</p>
          </div>
          <button type="button" onClick={onClose} disabled={busy} aria-label={t("Đóng")} className="rounded-lg p-1 text-slate-400 hover:bg-slate-100"><X className="h-4 w-4" /></button>
        </div>
        <div className="mt-4 space-y-3">
          {open.length > 0 && (
            <div role="alert" className="rounded-lg border border-amber-300 bg-amber-50 p-3 text-sm text-amber-900">
              <p className="font-semibold">{t("Phòng đã có yêu cầu đang xử lý cho loại thiết bị này:")}</p>
              <ul className="mt-1 list-disc pl-5">
                {open.map((r) => <li key={r.id}>{r.requestNo} – {r.title} ({STATUS[r.status] ?? r.status})</li>)}
              </ul>
              <p className="mt-1">{t("Kiểm tra lại để tránh báo trùng.")} <Link to="/my-maintenance" className="font-semibold underline">{t("Xem yêu cầu")}</Link></p>
            </div>
          )}
          <label className="block text-sm">
            <span className="mb-1 block font-semibold text-slate-700">{t("Tiêu đề *")}</span>
            <input value={form.title} maxLength={AI_RULES.maxTitle} onChange={(e) => setForm((f) => ({ ...f, title: e.target.value }))} className={field} />
            {errors.title && <p className="mt-1 text-xs font-semibold text-rose-600">{errors.title}</p>}
          </label>
          <label className="block text-sm">
            <span className="mb-1 block font-semibold text-slate-700">{t("Mô tả *")}</span>
            <textarea rows={7} maxLength={AI_RULES.maxRequestDescription} value={form.description} onChange={(e) => setForm((f) => ({ ...f, description: e.target.value }))} className={field} />
            {errors.description && <p className="mt-1 text-xs font-semibold text-rose-600">{errors.description}</p>}
          </label>
          {preview && (
            <div className="flex items-center gap-3 rounded-lg border border-slate-200 bg-slate-50 p-2 text-sm text-slate-600">
              <img src={preview} alt={t("Ảnh thiết bị đã chẩn đoán")} className="h-16 w-16 shrink-0 rounded-md object-cover" />
              {t("Ảnh thiết bị đã chẩn đoán sẽ được đính kèm vào yêu cầu.")}
            </div>
          )}
          {failure && <p role="alert" className="rounded-lg bg-rose-50 p-3 text-sm text-rose-700">{failure}</p>}
        </div>
        <div className="mt-6 flex justify-end gap-2">
          <button type="button" onClick={onClose} disabled={busy} className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50">{t("Huỷ")}</button>
          <button type="button" onClick={() => void submit()} disabled={busy} className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50">
            {busy ? t("Đang gửi…") : open.length > 0 ? t("Vẫn gửi yêu cầu mới") : t("Gửi yêu cầu")}
          </button>
        </div>
      </div>
    </div>
  );
}
