import { useEffect, useMemo, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../../../auth";
import { createBusinessProfileApi } from "../../data/businessProfileApi";
import { BusinessProfileError, type BusinessProfile, type BusinessProfileInput, type ProviderNotice } from "../../domain/businessProfile";
import { providerPoint } from "../../domain/providerLocation";
import { BusinessLocationPicker } from "../widgets/BusinessLocationPicker";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { DetailList, WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { formatDate } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

const labels = { Draft: t("Bản nháp"), Pending: t("Chờ duyệt"), Approved: t("Đã duyệt"), Rejected: t("Bị từ chối"), Inactive: t("Tạm ngưng"), Suspended: t("Bị đình chỉ") };
const STATUS_STYLE = { Draft: "bg-slate-100 text-slate-700", Pending: "bg-amber-50 text-amber-700", Approved: "bg-emerald-50 text-emerald-700",
  Rejected: "bg-rose-50 text-rose-700", Inactive: "bg-slate-100 text-slate-600", Suspended: "bg-rose-100 text-rose-800" };
const card = "min-w-0 rounded-2xl border border-slate-200 bg-white p-4 sm:p-6";
const primary = "rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50";
const secondary = "rounded-lg border border-slate-300 bg-white px-4 py-2.5 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50";
const danger = "rounded-lg border border-rose-200 bg-white px-4 py-2.5 text-sm font-semibold text-rose-700 hover:bg-rose-50 disabled:opacity-50";
const inputClass = "mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100 disabled:bg-slate-100";

function StatusBadge({ status }: { status: BusinessProfile["status"] }) {
  return <span className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ${STATUS_STYLE[status]}`}>{labels[status]}</span>;
}

const empty = { businessName: "", phone: "", address: "", latitude: "", longitude: "", description: "", operatingHours: "" };

export function BusinessProfilePage() {
  const { status, user, authFetch } = useAuth();
  const api = useMemo(() => createBusinessProfileApi(authFetch), [authFetch]);
  const [profile, setProfile] = useState<BusinessProfile | null>(null);
  const [form, setForm] = useState(empty);
  // Needed only to create the profile: a one-time code from an owner or an administrator.
  const [invitationCode, setInvitationCode] = useState("");
  const [loading, setLoading] = useState(true);
  const [loadFailed, setLoadFailed] = useState(false);
  const [reload, setReload] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [field, setField] = useState<string>();
  const [message, setMessage] = useState("");
  const [editing, setEditing] = useState(false);
  const [notices, setNotices] = useState<ProviderNotice[]>([]);
  const [noticeError, setNoticeError] = useState("");

  function adopt(value: BusinessProfile | null) {
    setEditing(false);
    setProfile(value);
    setForm(value ? { businessName: value.businessName, phone: value.phone, address: value.address,
      latitude: value.latitude?.toString() ?? "", longitude: value.longitude?.toString() ?? "", description: value.description ?? "", operatingHours: value.operatingHours ?? "" } : empty);
  }

  useEffect(() => {
    if (status !== "authenticated" || user?.role !== "PROVIDER") return;
    const controller = new AbortController();
    setLoading(true); setLoadFailed(false); setError("");
    setNoticeError("");
    api.notices(controller.signal).then(value => { if (!controller.signal.aborted) setNotices(value); })
      .catch(() => { if (!controller.signal.aborted) setNoticeError(t("Chưa tải được thông báo. Bạn có thể bấm Làm mới trạng thái để thử lại.")); });
    api.mine(controller.signal).then(value => { if (!controller.signal.aborted) adopt(value); })
      .catch(e => { if (!controller.signal.aborted) { setError(e instanceof Error ? e.message : t("Không thể tải hồ sơ.")); setLoadFailed(true); } })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [api, status, user?.id, user?.role, reload]);

  const editable = !profile || profile.status === "Draft" || profile.status === "Rejected" || profile.status === "Approved" || profile.status === "Inactive";
  const dirty = profile !== null && (form.businessName !== profile.businessName || form.phone !== profile.phone
    || form.address !== profile.address || form.description !== (profile.description ?? "") || form.operatingHours !== (profile.operatingHours ?? "")
    || form.latitude !== (profile.latitude?.toString() ?? "") || form.longitude !== (profile.longitude?.toString() ?? ""));

  async function execute(work: () => Promise<BusinessProfile>, success: string) {
    if (busy) return;
    setBusy(true); setError(""); setField(undefined); setMessage("");
    try { adopt(await work()); setMessage(success); setReload(value => value + 1); }
    catch (e) {
      setError(e instanceof Error ? e.message : t("Không thể lưu hồ sơ."));
      if (e instanceof BusinessProfileError) setField(e.field);
    } finally { setBusy(false); }
  }

  function save(event: FormEvent) {
    event.preventDefault();
    if (profile?.status === "Approved" && !providerPoint(form)) {
      setError(t("Vui lòng chọn lại vị trí doanh nghiệp trên bản đồ trước khi lưu hồ sơ đã duyệt.")); setField("address"); return;
    }
    const input: BusinessProfileInput = { ...form, latitude: form.latitude.trim() === "" ? null : Number(form.latitude),
      longitude: form.longitude.trim() === "" ? null : Number(form.longitude), description: form.description.trim() || null,
      operatingHours: form.operatingHours.trim() || null };
    if ((input.latitude !== null && !Number.isFinite(input.latitude)) || (input.longitude !== null && !Number.isFinite(input.longitude))) {
      setError(t("Tọa độ phải là số hợp lệ.")); return;
    }
    if (!profile && !invitationCode.trim()) { setError(t("Vui lòng nhập mã mời do chủ trọ hoặc quản trị viên cung cấp.")); setField("invitationCode"); return; }
    void execute(() => profile ? api.update(input) : api.create(input, invitationCode.trim()), profile ? t("Đã cập nhật hồ sơ.") : t("Đã tạo hồ sơ nháp."));
  }

  // The portal guards the route; admins review every station, a station manages its own profile.
  if (user?.role === "ADMIN") return <ProviderAdministration />;
  if (status !== "authenticated" || user?.role !== "PROVIDER") return null;

  return <div className="space-y-6">
    <WorkspaceHeading title={t("Hồ sơ trạm dịch vụ")} description={t("Quản lý thông tin cơ sở, vị trí và trạng thái xét duyệt của trạm.")} actions={
      profile && editable && !editing && <button type="button" disabled={busy || loading} onClick={() => {
        setEditing(true); setMessage(""); setError("");
      }} className={primary}>{t("Chỉnh sửa hồ sơ")}</button>
    } />
    {error && <div role="alert" className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">{error}</div>}
    {message && <p role="status" className="rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">{message}</p>}
    {loading ? <div className="space-y-3">{[1, 2].map(i => <div key={i} className="h-28 animate-pulse rounded-2xl bg-slate-100" />)}</div>
      : loadFailed ? <button type="button" onClick={() => setReload(value => value + 1)} className={secondary}>{t("Thử tải lại")}</button> : <>
      <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1.75fr)_minmax(0,1fr)]">
      <div className="min-w-0 space-y-4">
      {profile && !editing && <section className={card}>
        <p className="mb-2 text-xs font-bold uppercase tracking-wider text-blue-700">{t("Trạm dịch vụ")}</p>
        <h2 className="mb-3 break-words text-2xl font-bold text-slate-900 sm:text-3xl">{profile.businessName}</h2>
        <StatusBadge status={profile.status} />
        <h3 className="mt-6 border-t border-slate-200 pt-5 text-lg font-semibold text-slate-900">{t("Thông tin cơ sở")}</h3>
        <DetailList rows={[[t("Tài khoản quản lý"), user.displayName], [t("Điện thoại"), profile.phone], [t("Địa chỉ"), profile.address],
          [t("Giờ hoạt động"), profile.operatingHours || t("Chưa bổ sung")], [t("Được giới thiệu bởi"), profile.invitedByName || t("Chưa có thông tin")]]} />
        {profile.description && <p className="whitespace-pre-wrap break-words text-sm text-slate-600">{profile.description}</p>}
        <div className="mt-5"><BusinessLocationPicker value={form} onChange={() => {}} search={api.addresses} readOnly /></div>
      </section>}
      {(!profile || editing) && <section className={card} aria-busy={busy}><form onSubmit={save}>
        <h2 className="mb-4 text-base font-semibold text-slate-900">{profile ? t("Chỉnh sửa hồ sơ") : t("Tạo hồ sơ trạm dịch vụ")}</h2>
        <fieldset disabled={busy || !editable} className="grid gap-4 sm:grid-cols-2">
          {!profile && <label className="block text-sm font-medium text-slate-700 sm:col-span-2" htmlFor="invitationCode">{t("Mã mời *")}
            <input id="invitationCode" name="invitationCode" required maxLength={20} autoComplete="off" value={invitationCode}
              aria-invalid={field?.toLowerCase() === "invitationcode"} placeholder={t("Ví dụ K7QH4MPZ")}
              onChange={event => { setInvitationCode(event.target.value.toUpperCase()); setField(undefined); setError(""); }}
              className={`${inputClass} font-mono tracking-widest`} />
            <span className="mt-1 block text-xs font-normal text-slate-500">{t("Trạm mới cần được chủ trọ có nhà trọ đã xác minh hoặc quản trị viên giới thiệu. Xin mã mời từ họ; mỗi mã chỉ dùng một lần và hết hạn sau 14 ngày.")}</span>
          </label>}
          {([
            ["businessName", t("Tên trạm dịch vụ"), 150, true], ["phone", t("Số điện thoại"), 20, true],
          ] as const).map(([key, label, maxLength, required]) => <label key={key} className="block text-sm font-medium text-slate-700" htmlFor={key}>
            {label}{required ? " *" : ""}<input id={key} name={key} value={form[key]} required={required} maxLength={maxLength}
              type={key === "phone" ? "tel" : "text"}
              aria-invalid={field?.toLowerCase() === key.toLowerCase()}
              onChange={event => setForm(value => ({ ...value, [key]: event.target.value }))}
              className={inputClass} /></label>)}
          <div className="sm:col-span-2"><BusinessLocationPicker value={form} disabled={busy || !editable} invalid={!!field && ["address", "latitude", "longitude"].includes(field.toLowerCase())} search={api.addresses}
            onChange={value => { setForm(current => ({ ...current, ...value })); setField(undefined); setError(""); }} /></div>
          <label className="block text-sm font-medium text-slate-700 sm:col-span-2" htmlFor="operatingHours">{t("Giờ hoạt động (ví dụ 08:00–20:00)")}
            <input id="operatingHours" maxLength={100} value={form.operatingHours} onChange={event => setForm(value => ({ ...value, operatingHours: event.target.value }))} className={inputClass} />
          </label>
          <label className="block text-sm font-medium text-slate-700 sm:col-span-2" htmlFor="description">{t("Mô tả")}<textarea id="description" maxLength={2000} rows={4} value={form.description} onChange={event => setForm(value => ({ ...value, description: event.target.value }))} className={inputClass} /></label>
          <div className="flex gap-3 sm:col-span-2">
            {editable && <button type="submit" className={primary}>{busy ? t("Đang xử lý…") : profile ? t("Lưu thay đổi") : t("Tạo hồ sơ nháp")}</button>}
            {profile && <button type="button" disabled={busy} onClick={() => { adopt(profile); setError(""); setField(undefined); }} className={secondary}>{t("Hủy")}</button>}
          </div>
        </fieldset>
      </form></section>}
      </div>
      <div className="min-w-0 space-y-4">
      <section className={card}>
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h2 className="text-base font-semibold text-slate-900">{t("Lịch sử xét duyệt")}</h2>
          <button type="button" disabled={busy} onClick={() => {
            if (!dirty || window.confirm(t("Tải lại sẽ bỏ các thay đổi chưa lưu. Tiếp tục?"))) setReload(value => value + 1);
          }} className="min-h-10 text-sm font-semibold text-blue-700 hover:underline disabled:opacity-50">{t("Làm mới")}</button>
        </div>
        {noticeError && <p role="status" className="mt-2 text-sm text-amber-700">{noticeError}</p>}
        {notices.length > 0 ? <ol className="ml-1.5 mt-4 border-l border-slate-200">{notices.slice(0, 10).map(notice =>
          <li key={notice.id} className="relative space-y-1 pb-5 pl-5 last:pb-0">
            <span aria-hidden="true" className="absolute -left-1.5 top-1 h-3 w-3 rounded-full border-2 border-white bg-blue-600" />
            <time dateTime={notice.createdAt} className="text-xs text-slate-500">{formatDate(notice.createdAt)}</time>
            <p className="text-sm font-semibold text-slate-900">{notice.title}</p><p className="text-sm text-slate-600">{notice.content}</p>
          </li>)}</ol> : !noticeError && <p className="mt-2 text-sm text-slate-500">{t("Chưa có thông báo xét duyệt.")}</p>}
      </section>
      <section className={`${card} space-y-4`} aria-busy={busy}>
        <h2 className="text-base font-semibold text-slate-900">{t("Trạng thái hồ sơ")}</h2>
        {profile ? <StatusBadge status={profile.status} /> : <p className="text-sm text-slate-600">{t("Chưa có hồ sơ. Tạo bản nháp rồi gửi quản trị viên xét duyệt.")}</p>}
        {profile?.status === "Approved" && <p className="text-sm text-slate-600">{t("Cư dân có thể tìm thấy trạm. Khi bạn sửa thông tin cơ sở, hồ sơ sẽ được xét duyệt lại.")}</p>}
        {profile?.status === "Draft" && <p className="text-sm text-slate-600">{t("Gửi bản nháp để quản trị viên xét duyệt trước khi công khai với cư dân.")}</p>}
        {profile?.rejectReason && <p className="text-sm text-rose-700">{t("Lý do từ chối:")} {profile.rejectReason}</p>}
        {profile?.status === "Suspended" && <p className="text-sm text-rose-700">{t("Trạm đã bị quản trị viên đình chỉ")}{profile.suspendReason ? `: ${profile.suspendReason}` : "."} {t("Hồ sơ và dịch vụ tạm ẩn với cư dân. Liên hệ quản trị viên để được xem xét mở lại.")}</p>}
        {profile?.status === "Inactive" && <p className="text-sm text-slate-700">{t("Hồ sơ và dịch vụ đang tạm ẩn với cư dân. Bạn có thể mở lại trạm. Nếu sửa thông tin, hồ sơ cần được xét duyệt lại.")}</p>}
        {profile?.status === "Pending" && <p className="text-sm text-amber-700">{t("Đang chờ quản trị viên xét duyệt, chưa thể sửa trong thời gian này.")}</p>}
        {profile && <div className="flex flex-wrap gap-3">
          {(profile.status === "Draft" || profile.status === "Rejected") && <>
            <button type="button" disabled={busy || dirty || !providerPoint(form)} onClick={() => void execute(api.submit, t("Đã gửi hồ sơ để xét duyệt."))} className={primary}>{t("Gửi duyệt")}</button>
            {!providerPoint(form) && <p className="w-full text-sm text-amber-700">{t("Chọn vị trí trên bản đồ trong phần chỉnh sửa và lưu hồ sơ trước khi gửi duyệt.")}</p>}
          </>}
          {profile.status === "Approved" && <button type="button" disabled={busy} onClick={() => {
            if (window.confirm(t("Tạm ngưng trạm dịch vụ? Trạm và dịch vụ sẽ tạm ẩn với cư dân; bạn có thể mở lại bất cứ lúc nào.")))
              void execute(api.deactivate, t("Đã tạm ngưng trạm dịch vụ."));
          }} className={danger}>{t("Tạm ngưng hoạt động")}</button>}
          {profile.status === "Inactive" && <button type="button" disabled={busy || dirty} onClick={() => void execute(api.resume, t("Trạm đã hoạt động trở lại."))} className={primary}>{t("Mở lại trạm")}</button>}
          <Link to="/local-services" className={secondary}>{t("Quản lý dịch vụ")}</Link>
          {dirty && <p className="w-full text-sm text-amber-700">{t("Vui lòng lưu thay đổi trước khi gửi duyệt.")}</p>}
        </div>}
      </section>
      </div></div>
    </>}
  </div>;
}

function ProviderAdministration() {
  const { authFetch } = useAuth();
  const api = useMemo(() => createBusinessProfileApi(authFetch), [authFetch]);
  const [profiles, setProfiles] = useState<BusinessProfile[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [busy, setBusy] = useState<string>();
  const [reload, setReload] = useState(0);
  const [query, setQuery] = useState("");
  const [statusFilter, setStatusFilter] = useState("all");
  const [selectedId, setSelectedId] = useState<string>();
  const [reviewTarget, setReviewTarget] = useState<BusinessProfile | null>(null);
  const [reason, setReason] = useState("");
  useEffect(() => {
    const controller = new AbortController();
    setLoading(true); setError("");
    api.management(controller.signal).then(value => { if (!controller.signal.aborted) setProfiles(value); })
      .catch(e => { if (!controller.signal.aborted) setError(e instanceof Error ? e.message : t("Không thể tải hồ sơ.")); })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [api, reload]);
  async function deactivate(profile: BusinessProfile) {
    if (busy) return;
    const reason = window.prompt(t("Lý do đình chỉ trạm {0} (bắt buộc, tối đa 300 ký tự). Lý do sẽ được gửi cho trạm.", profile.businessName))?.trim();
    if (reason === undefined) return;
    if (!reason || reason.length > 300) { setError(t("Nhập lý do đình chỉ, tối đa 300 ký tự.")); return; }
    setBusy(profile.id); setError(""); setMessage("");
    try {
      const updated = await api.suspend(profile.id, reason);
      setProfiles(value => value.map(item => item.id === updated.id ? updated : item));
      setMessage(t("Đã đình chỉ trạm {0}.", updated.businessName));
    } catch (e) { setError(e instanceof Error ? e.message : t("Không thể đình chỉ hồ sơ.")); }
    finally { setBusy(undefined); }
  }
  async function reinstate(profile: BusinessProfile) {
    if (busy || !window.confirm(t("Gỡ đình chỉ trạm {0}? Hồ sơ chuyển về bản nháp; trạm phải gửi duyệt lại trước khi hiển thị với cư dân.", profile.businessName))) return;
    setBusy(profile.id); setError(""); setMessage("");
    try {
      const updated = await api.reinstate(profile.id);
      setProfiles(value => value.map(item => item.id === updated.id ? updated : item));
      setMessage(t("Đã gỡ đình chỉ trạm {0}. Trạm cần gửi duyệt lại.", updated.businessName));
    } catch (e) { setError(e instanceof Error ? e.message : t("Không thể gỡ đình chỉ hồ sơ.")); }
    finally { setBusy(undefined); }
  }
  async function review(profile: BusinessProfile, approved: boolean) {
    if (busy) return;
    if (!approved && (!reason.trim() || reason.trim().length > 300)) { setError(t("Nhập lý do từ chối, tối đa 300 ký tự.")); return; }
    if (approved && !window.confirm(t("Duyệt hồ sơ {0}? Hồ sơ đủ điều kiện sẽ được công khai.", profile.businessName))) return;
    setBusy(profile.id); setError(""); setMessage("");
    try {
      const updated = await api.review(profile.id, approved, approved ? null : reason.trim());
      setProfiles(value => value.map(item => item.id === updated.id ? updated : item));
      setMessage(approved ? t("Đã duyệt {0}.", updated.businessName) : t("Đã từ chối {0}.", updated.businessName));
      setReviewTarget(null); setReason("");
    } catch (e) { setError(e instanceof Error ? e.message : t("Không thể xét duyệt hồ sơ.")); }
    finally { setBusy(undefined); }
  }
  const visible = profiles.filter(profile => (statusFilter === "all" || profile.status === statusFilter)
    && `${profile.businessName} ${profile.phone} ${profile.address}`.toLocaleLowerCase().includes(query.trim().toLocaleLowerCase()));
  const profilePage = usePagination(visible, 10);
  const profile = profilePage.items.find(item => item.id === selectedId) ?? profilePage.items[0];
  // Signs of a spam or copied registration, shown to the administrator before a decision.
  const normalizePhone = (phone: string) => { const digits = phone.replace(/\D/g, ""); return digits.startsWith("84") && digits.length >= 11 ? "0" + digits.slice(2) : digits; };
  const metersBetween = (a: BusinessProfile, b: BusinessProfile) => {
    if (a.latitude === null || a.longitude === null || b.latitude === null || b.longitude === null) return Infinity;
    const rad = Math.PI / 180, dLat = (b.latitude - a.latitude) * rad, dLon = (b.longitude - a.longitude) * rad;
    const h = Math.sin(dLat / 2) ** 2 + Math.cos(a.latitude * rad) * Math.cos(b.latitude * rad) * Math.sin(dLon / 2) ** 2;
    return 6371000 * 2 * Math.atan2(Math.sqrt(Math.min(1, h)), Math.sqrt(Math.max(0, 1 - h)));
  };
  const warnings = (profile: BusinessProfile) => profiles.filter(other => other.id !== profile.id && other.status !== "Suspended").flatMap(other => [
    ...(normalizePhone(other.phone) === normalizePhone(profile.phone) ? [t("Trùng số điện thoại với trạm \"{0}\" ({1}).", other.businessName, labels[other.status as keyof typeof labels] ?? other.status)] : []),
    ...(metersBetween(profile, other) < 30 ? [t("Ghim cách trạm \"{0}\" chưa tới 30 m.", other.businessName)] : []),
  ]);
  const selectedWarnings = profile?.status === "Pending" ? warnings(profile) : [];
  return <div className="space-y-6">
    <WorkspaceHeading title={t("Trạm dịch vụ")} description={t("Xét duyệt hồ sơ trạm dịch vụ và theo dõi trạng thái hoạt động của các cơ sở.")} />
    <div className="flex flex-wrap gap-2" aria-label={t("Danh sách trạm theo trạng thái")}>
      {([["all", t("Danh sách trạm"), profiles.length], ["Pending", t("Hồ sơ chờ duyệt"), profiles.filter(item => item.status === "Pending").length]] as const).map(([value, label, count]) => (
        <button key={value} type="button" aria-pressed={statusFilter === value} onClick={() => setStatusFilter(value)}
          className={`min-h-11 rounded-lg px-3.5 text-sm font-semibold ${statusFilter === value ? "bg-blue-100 text-blue-800" : "text-slate-600 hover:bg-slate-100"}`}>
          {label} <span className="ml-1 text-xs">{count}</span>
        </button>
      ))}
    </div>
    {error && <div role="alert" className="flex items-center justify-between rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">{error}<button type="button" disabled={!!busy} onClick={() => setReload(value => value + 1)} className="font-semibold hover:underline">{t("Thử lại")}</button></div>}
    {message && <p role="status" className="rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">{message}</p>}
    <div className="flex flex-col gap-3 sm:flex-row sm:items-center">
      <label className="flex-1"><span className="sr-only">{t("Tìm trạm dịch vụ")}</span><input value={query} onChange={event => setQuery(event.target.value)} placeholder={t("Tên trạm, số điện thoại hoặc địa chỉ")} className={`${inputClass} mt-0`} /></label>
      <select value={statusFilter} onChange={event => setStatusFilter(event.target.value)} aria-label={t("Lọc theo trạng thái")} className={`${inputClass} mt-0 sm:w-52`}><option value="all">{t("Mọi trạng thái")}</option>{Object.entries(labels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}</select>
      <button type="button" disabled={!!busy} onClick={() => setReload(value => value + 1)} className={secondary}>{t("Làm mới")}</button>
    </div>
    {loading ? <div className="space-y-3">{[1, 2, 3].map(i => <div key={i} className="h-28 animate-pulse rounded-2xl bg-slate-100" />)}</div>
      : visible.length === 0 ? <div className="rounded-2xl border border-slate-200 bg-white px-6 py-14 text-center text-sm text-slate-500">{t("Không có trạm dịch vụ phù hợp.")}</div> :
      <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1.75fr)_minmax(0,1fr)]">
        <section className="min-w-0 rounded-2xl border border-slate-200 bg-white" aria-labelledby="station-list-title">
          <h2 id="station-list-title" className="px-4 py-4 text-lg font-bold text-slate-900 sm:px-5">{t("Danh sách trạm")}</h2>
          <div aria-hidden="true" className="hidden grid-cols-[1.45fr_1.15fr_1fr_1fr] gap-3 border-t border-slate-200 bg-slate-50 px-5 py-2.5 text-xs font-semibold text-slate-500 md:grid">
            <span>{t("Tên trạm")}</span><span>{t("Địa chỉ")}</span><span>{t("Ngày tạo")}</span><span>{t("Trạng thái")}</span>
          </div>
          <div role="group" aria-labelledby="station-list-title" className="border-t border-slate-200">
            {profilePage.items.map(item => <button type="button" key={item.id} aria-pressed={profile.id === item.id}
              aria-controls="station-detail" onClick={() => {
                setSelectedId(item.id); setReviewTarget(null); setReason("");
                if (window.matchMedia("(max-width: 1279px)").matches) {
                  document.getElementById("station-detail")?.focus();
                }
              }} className={`flex w-full flex-wrap items-center justify-between gap-2 border-b border-slate-200 px-4 py-3.5 text-left sm:px-5 md:grid md:grid-cols-[1.45fr_1.15fr_1fr_1fr] md:gap-3 ${profile.id === item.id ? "bg-blue-50" : "bg-white hover:bg-slate-50"}`}>
              <span className="min-w-0 basis-36 grow"><span className="block break-words text-sm font-semibold text-slate-900">{item.businessName}</span>
                <span className="mt-1 block break-words text-xs text-slate-500 md:hidden">{item.address}</span></span>
              <span className="hidden break-words text-xs text-slate-600 md:block">{item.address}</span>
              <time dateTime={item.createdAt} className="hidden text-xs text-slate-600 md:block">{formatDate(item.createdAt)}</time>
              <span><StatusBadge status={item.status} /></span>
            </button>)}
          </div>
          <div className="px-4 sm:px-5"><Pagination state={profilePage} unit={t("trạm")} /></div>
        </section>
        <article id="station-detail" tabIndex={-1} aria-labelledby="station-name" className={card}>
        <p className="mb-2 text-xs font-bold uppercase tracking-wider text-blue-700">{t("Hồ sơ trạm dịch vụ")}</p>
        <h2 id="station-name" className="mb-3 break-words text-xl font-bold text-slate-900">{profile.businessName}</h2><StatusBadge status={profile.status} />
        <dl className="mt-3 grid gap-3 text-sm sm:grid-cols-2">
          <div><dt className="text-xs font-medium text-slate-500">{t("Điện thoại")}</dt><dd className="text-slate-900">{profile.phone}</dd></div>
          <div><dt className="text-xs font-medium text-slate-500">{t("Địa chỉ")}</dt><dd className="text-slate-900">{profile.address}</dd></div>
          <div><dt className="text-xs font-medium text-slate-500">{t("Giờ hoạt động")}</dt><dd className="text-slate-900">{profile.operatingHours || t("Chưa bổ sung")}</dd></div>
          <div><dt className="text-xs font-medium text-slate-500">{t("Tọa độ")}</dt><dd className="text-slate-900">{profile.latitude !== null ? <a href={`https://www.google.com/maps?q=${profile.latitude},${profile.longitude}`} target="_blank" rel="noreferrer" className="font-semibold text-blue-700 hover:underline">{profile.latitude}, {profile.longitude} {t("· Xem trên bản đồ")}</a> : t("Chưa bổ sung")}</dd></div>
          <div className="sm:col-span-2"><dt className="text-xs font-medium text-slate-500">{t("Mô tả")}</dt><dd className="text-slate-900">{profile.description || t("Chưa bổ sung")}</dd></div>
          {profile.rejectReason && <div className="sm:col-span-2"><dt className="text-xs font-medium text-slate-500">{t("Lý do từ chối")}</dt><dd className="text-rose-700">{profile.rejectReason}</dd></div>}
          {profile.status === "Suspended" && profile.suspendReason && <div className="sm:col-span-2"><dt className="text-xs font-medium text-slate-500">{t("Lý do đình chỉ")}</dt><dd className="text-rose-700">{profile.suspendReason}</dd></div>}
          <div><dt className="text-xs font-medium text-slate-500">{t("Được giới thiệu bởi")}</dt><dd className="text-slate-900">{profile.invitedByName ?? (profile.invitedBy ? t("Tài khoản đã xóa") : t("Trạm tạo trước khi có mã mời"))}</dd></div>
        </dl>
        {selectedWarnings.length > 0 && <ul role="alert" className="mt-3 list-disc space-y-1 rounded-xl border border-amber-200 bg-amber-50 py-3 pl-8 pr-4 text-sm text-amber-800">
          {selectedWarnings.map(text => <li key={text}>{text}</li>)}</ul>}
        {profile.status === "Pending" && <p className="mt-3 text-xs text-slate-500">{t("Trước khi duyệt: mở bản đồ để kiểm tra ghim có đúng mặt tiền cửa hàng tại địa chỉ đã khai, và gọi thử số điện thoại.")}</p>}
        <div className="mt-4 flex flex-wrap gap-3">
          {profile.status === "Pending" && <>
            <button type="button" disabled={!!busy} onClick={() => void review(profile, true)} className={primary}>{t("Duyệt hồ sơ")}</button>
            <button type="button" disabled={!!busy} onClick={() => { setReviewTarget(profile); setReason(""); setError(""); }} className={secondary}>{t("Từ chối")}</button>
          </>}
          {profile.status !== "Suspended" && <button type="button" disabled={!!busy} onClick={() => void deactivate(profile)} className={danger}>{busy === profile.id ? t("Đang xử lý…") : t("Đình chỉ")}</button>}
          {profile.status === "Suspended" && <button type="button" disabled={!!busy} onClick={() => void reinstate(profile)} className={secondary}>{busy === profile.id ? t("Đang xử lý…") : t("Gỡ đình chỉ")}</button>}
        </div>
        {reviewTarget?.id === profile.id && <form onSubmit={event => { event.preventDefault(); void review(profile, false); }} className="mt-4 rounded-xl border border-amber-200 bg-amber-50 p-4">
          <label className="block text-sm font-medium text-slate-700">{t("Lý do từ chối")}<textarea required maxLength={300} rows={3} value={reason} onChange={event => setReason(event.target.value)} disabled={!!busy} className={inputClass} /></label>
          <div className="mt-3 flex gap-3"><button type="submit" disabled={!!busy} className={danger}>{t("Xác nhận từ chối")}</button>
            <button type="button" disabled={!!busy} onClick={() => setReviewTarget(null)} className={secondary}>{t("Hủy")}</button></div>
        </form>}
      </article></div>}
  </div>;
}
