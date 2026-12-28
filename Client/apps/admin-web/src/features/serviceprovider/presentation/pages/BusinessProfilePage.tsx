import { useEffect, useMemo, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../../../auth";
import { createBusinessProfileApi } from "../../data/businessProfileApi";
import { BusinessProfileError, type BusinessProfile, type BusinessProfileInput, type ProviderNotice } from "../../domain/businessProfile";
import { providerPoint } from "../../domain/providerLocation";
import { BusinessLocationPicker } from "../widgets/BusinessLocationPicker";
import { ProviderPhotoGallery } from "../widgets/ProviderPhotoGallery";
import { ProviderPhotoUploader } from "../widgets/ProviderPhotoUploader";
import { photosComplete, type ProviderPhoto } from "../../domain/businessProfile";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";

const labels = { Draft: "Bản nháp", Pending: "Chờ duyệt", Approved: "Đã duyệt", Rejected: "Bị từ chối", Inactive: "Tạm ngưng", Suspended: "Bị đình chỉ" };
const STATUS_STYLE = { Draft: "bg-slate-100 text-slate-700", Pending: "bg-amber-50 text-amber-700", Approved: "bg-emerald-50 text-emerald-700",
  Rejected: "bg-rose-50 text-rose-700", Inactive: "bg-slate-100 text-slate-600", Suspended: "bg-rose-100 text-rose-800" };
const card = "rounded-2xl border border-slate-200 bg-white p-5 sm:p-6";
const primary = "rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50";
const secondary = "rounded-lg border border-slate-300 bg-white px-4 py-2.5 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50";
const danger = "rounded-lg border border-rose-200 bg-white px-4 py-2.5 text-sm font-semibold text-rose-700 hover:bg-rose-50 disabled:opacity-50";
const inputClass = "mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100 disabled:bg-slate-100";

function StatusBadge({ status }: { status: BusinessProfile["status"] }) {
  return <span className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ${STATUS_STYLE[status]}`}>{labels[status]}</span>;
}

function PageHeader({ title, subtitle }: { title: string; subtitle: string }) {
  return <header><h1 className="page-title">{title}</h1><p className="mt-1 text-sm text-slate-500">{subtitle}</p></header>;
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
  const [photoComplete, setPhotoComplete] = useState(false);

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
      .catch(() => { if (!controller.signal.aborted) setNoticeError("Chưa tải được thông báo. Bạn có thể bấm Làm mới trạng thái để thử lại."); });
    api.mine(controller.signal).then(value => { if (!controller.signal.aborted) adopt(value); })
      .catch(e => { if (!controller.signal.aborted) { setError(e instanceof Error ? e.message : "Không thể tải hồ sơ."); setLoadFailed(true); } })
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
      setError(e instanceof Error ? e.message : "Không thể lưu hồ sơ.");
      if (e instanceof BusinessProfileError) setField(e.field);
    } finally { setBusy(false); }
  }

  function save(event: FormEvent) {
    event.preventDefault();
    if (profile?.status === "Approved" && !providerPoint(form)) {
      setError("Vui lòng chọn lại vị trí doanh nghiệp trên bản đồ trước khi lưu hồ sơ đã duyệt."); setField("address"); return;
    }
    const input: BusinessProfileInput = { ...form, latitude: form.latitude.trim() === "" ? null : Number(form.latitude),
      longitude: form.longitude.trim() === "" ? null : Number(form.longitude), description: form.description.trim() || null,
      operatingHours: form.operatingHours.trim() || null };
    if ((input.latitude !== null && !Number.isFinite(input.latitude)) || (input.longitude !== null && !Number.isFinite(input.longitude))) {
      setError("Tọa độ phải là số hợp lệ."); return;
    }
    if (!profile && !invitationCode.trim()) { setError("Vui lòng nhập mã mời do chủ trọ hoặc quản trị viên cung cấp."); setField("invitationCode"); return; }
    void execute(() => profile ? api.update(input) : api.create(input, invitationCode.trim()), profile ? "Đã cập nhật hồ sơ." : "Đã tạo hồ sơ nháp.");
  }

  // The portal guards the route; admins review every station, a station manages its own profile.
  if (user?.role === "ADMIN") return <ProviderAdministration />;
  if (status !== "authenticated" || user?.role !== "PROVIDER") return null;

  return <div className="mx-auto max-w-4xl space-y-6">
    <PageHeader title="Hồ sơ trạm dịch vụ" subtitle="Thông tin trạm hiển thị cho cư dân sau khi được duyệt." />
    {error && <div role="alert" className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">{error}</div>}
    {message && <p role="status" className="rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">{message}</p>}
    {loading ? <div className="space-y-3">{[1, 2].map(i => <div key={i} className="h-28 animate-pulse rounded-2xl bg-slate-100" />)}</div>
      : loadFailed ? <button type="button" onClick={() => setReload(value => value + 1)} className={secondary}>Thử tải lại</button> : <>
      <ol aria-label="Quy trình hồ sơ" className="grid grid-cols-3 gap-3 text-sm">
        {["Tạo hồ sơ nháp", "Gửi xét duyệt", "Công khai sau duyệt"].map((step, index) => <li key={step} className="flex items-center gap-2.5 rounded-xl border border-slate-200 bg-white p-3 text-slate-700">
          <span className="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-blue-50 text-xs font-bold text-blue-700">{index + 1}</span>{step}</li>)}
      </ol>
      <section className={card}>
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center gap-3"><h2 className="text-base font-semibold text-slate-900">Trạng thái hồ sơ</h2>{profile ? <StatusBadge status={profile.status} /> : <span className="text-sm text-slate-500">Chưa có hồ sơ</span>}</div>
          <button type="button" disabled={busy} onClick={() => {
            if (!dirty || window.confirm("Tải lại sẽ bỏ các thay đổi chưa lưu. Tiếp tục?")) setReload(value => value + 1);
          }} className="text-sm font-semibold text-blue-700 hover:underline disabled:opacity-50">Làm mới</button>
        </div>
        <p className="mt-2 text-sm text-slate-500">Hồ sơ nháp và chờ duyệt chưa hiển thị với cư dân. Sửa hồ sơ đã duyệt sẽ chuyển lại sang chờ duyệt.</p>
        {profile?.rejectReason && <p className="mt-2 text-sm text-rose-700">Lý do từ chối: {profile.rejectReason}</p>}
        {profile?.status === "Suspended" && <p className="mt-2 text-sm text-rose-700">Trạm đã bị quản trị viên đình chỉ{profile.suspendReason ? `: ${profile.suspendReason}` : "."} Hồ sơ và dịch vụ không hiển thị với cư dân. Hãy liên hệ quản trị viên để được xem xét mở lại.</p>}
        {profile?.status === "Inactive" && <p className="mt-2 text-sm text-slate-700">Trạm đang tạm ngưng: hồ sơ và dịch vụ tạm ẩn với cư dân. Bấm "Mở lại trạm" để hiển thị lại. Nếu sửa hồ sơ trong lúc tạm ngưng, hồ sơ sẽ phải xét duyệt lại.</p>}
        {profile?.status === "Pending" && <p className="mt-2 text-sm text-amber-700">Đang chờ quản trị viên xét duyệt, chưa thể sửa trong thời gian này.</p>}
      </section>
      {profile && !editing && <section className={card}>
        <div className="flex flex-wrap items-center justify-between gap-3"><h2 className="text-xl font-bold text-slate-900">{profile.businessName}</h2>
          {editable && <button type="button" disabled={busy} onClick={() => { setEditing(true); setMessage(""); setError(""); }} className={secondary}>Chỉnh sửa hồ sơ</button>}
        </div>
        <dl className="mt-5 grid gap-5 text-sm sm:grid-cols-2">
          {[["Điện thoại", profile.phone], ["Địa chỉ", profile.address], ["Giờ hoạt động", profile.operatingHours || "Chưa bổ sung"],
            ["Mô tả", profile.description || "Chưa bổ sung"]].map(([label, value]) => <div key={label}><dt className="text-xs font-medium text-slate-500">{label}</dt><dd className="mt-1 whitespace-pre-wrap text-slate-900">{value}</dd></div>)}
        </dl>
        <div className="mt-5"><BusinessLocationPicker value={form} onChange={() => {}} search={api.addresses} readOnly /></div>
      </section>}
      {profile && <ProviderPhotoUploader api={api} editable={editable} onComplete={setPhotoComplete} />}
      <section className={`${card} space-y-4`} aria-busy={busy}>
      {(!profile || editing) && <form onSubmit={save}>
        <h2 className="mb-4 text-base font-semibold text-slate-900">{profile ? "Chỉnh sửa hồ sơ" : "Tạo hồ sơ trạm dịch vụ"}</h2>
        <fieldset disabled={busy || !editable} className="grid gap-4 sm:grid-cols-2">
          {!profile && <label className="block text-sm font-medium text-slate-700 sm:col-span-2" htmlFor="invitationCode">Mã mời *
            <input id="invitationCode" name="invitationCode" required maxLength={20} autoComplete="off" value={invitationCode}
              aria-invalid={field?.toLowerCase() === "invitationcode"} placeholder="Ví dụ K7QH4MPZ"
              onChange={event => { setInvitationCode(event.target.value.toUpperCase()); setField(undefined); setError(""); }}
              className={`${inputClass} font-mono tracking-widest`} />
            <span className="mt-1 block text-xs font-normal text-slate-500">Trạm mới cần được chủ trọ có nhà trọ đã xác minh hoặc quản trị viên giới thiệu. Xin mã mời từ họ; mỗi mã chỉ dùng một lần và hết hạn sau 14 ngày.</span>
          </label>}
          {([
            ["businessName", "Tên trạm dịch vụ", 150, true], ["phone", "Số điện thoại", 20, true],
          ] as const).map(([key, label, maxLength, required]) => <label key={key} className="block text-sm font-medium text-slate-700" htmlFor={key}>
            {label}{required ? " *" : ""}<input id={key} name={key} value={form[key]} required={required} maxLength={maxLength}
              type={key === "phone" ? "tel" : "text"}
              aria-invalid={field?.toLowerCase() === key.toLowerCase()}
              onChange={event => setForm(value => ({ ...value, [key]: event.target.value }))}
              className={inputClass} /></label>)}
          <div className="sm:col-span-2"><BusinessLocationPicker value={form} disabled={busy || !editable} invalid={!!field && ["address", "latitude", "longitude"].includes(field.toLowerCase())} search={api.addresses}
            onChange={value => { setForm(current => ({ ...current, ...value })); setField(undefined); setError(""); }} /></div>
          <label className="block text-sm font-medium text-slate-700 sm:col-span-2" htmlFor="operatingHours">Giờ hoạt động (ví dụ 08:00–20:00)
            <input id="operatingHours" maxLength={100} value={form.operatingHours} onChange={event => setForm(value => ({ ...value, operatingHours: event.target.value }))} className={inputClass} />
          </label>
          <label className="block text-sm font-medium text-slate-700 sm:col-span-2" htmlFor="description">Mô tả<textarea id="description" maxLength={2000} rows={4} value={form.description} onChange={event => setForm(value => ({ ...value, description: event.target.value }))} className={inputClass} /></label>
          <div className="flex gap-3 sm:col-span-2">
            {editable && <button type="submit" className={primary}>{busy ? "Đang xử lý…" : profile ? "Lưu thay đổi" : "Tạo hồ sơ nháp"}</button>}
            {profile && <button type="button" disabled={busy} onClick={() => { adopt(profile); setError(""); setField(undefined); }} className={secondary}>Hủy</button>}
          </div>
        </fieldset>
      </form>}
        {profile && <div className="flex flex-wrap gap-3">
          {(profile.status === "Draft" || profile.status === "Rejected") && <>
            <button type="button" disabled={busy || dirty || !providerPoint(form) || !photoComplete} onClick={() => void execute(api.submit, "Đã gửi hồ sơ để xét duyệt.")} className={primary}>Gửi duyệt</button>
            {!photoComplete && <p className="w-full text-sm text-amber-700">Hãy tải đủ ảnh cửa hàng (1 ảnh mặt tiền và 2 ảnh cận cảnh) trước khi gửi duyệt.</p>}
            {!providerPoint(form) && <p className="w-full text-sm text-amber-700">Chọn vị trí trên bản đồ trong phần chỉnh sửa và lưu hồ sơ trước khi gửi duyệt.</p>}
          </>}
          {profile.status === "Approved" && <button type="button" disabled={busy} onClick={() => {
            if (window.confirm("Tạm ngưng trạm dịch vụ? Trạm và dịch vụ sẽ tạm ẩn với cư dân; bạn có thể mở lại bất cứ lúc nào."))
              void execute(api.deactivate, "Đã tạm ngưng trạm dịch vụ.");
          }} className={danger}>Tạm ngưng hoạt động</button>}
          {profile.status === "Inactive" && <button type="button" disabled={busy || dirty} onClick={() => void execute(api.resume, "Trạm đã hoạt động trở lại.")} className={primary}>Mở lại trạm</button>}
          <Link to="/local-services" className={secondary}>Quản lý dịch vụ</Link>
          {dirty && <p className="w-full text-sm text-amber-700">Vui lòng lưu thay đổi trước khi gửi duyệt.</p>}
        </div>}
      </section>
      <section className={card}><h2 className="text-base font-semibold text-slate-900">Thông báo hồ sơ</h2>
        {noticeError && <p role="status" className="mt-2 text-sm text-amber-700">{noticeError}</p>}
        {notices.length === 0 ? <p className="mt-2 text-sm text-slate-500">Chưa có thông báo hồ sơ.</p> :
          <ul className="mt-3 divide-y divide-slate-100">{notices.slice(0, 10).map(notice => <li key={notice.id} className="py-3"><p className="text-sm font-semibold text-slate-900">{notice.title}</p><p className="text-sm text-slate-600">{notice.content}</p></li>)}</ul>}
      </section>
    </>}
  </div>;
}

/** Photos of a station for the administrator, who compares them with the address and map before approving. */
function AdminPhotos({ api, profile }: { api: ReturnType<typeof createBusinessProfileApi>; profile: BusinessProfile }) {
  const [photos, setPhotos] = useState<ProviderPhoto[] | null>(null);
  useEffect(() => {
    const controller = new AbortController(); setPhotos(null);
    api.photosOf(profile.id, controller.signal).then(value => { if (!controller.signal.aborted) setPhotos(value); }).catch(() => { if (!controller.signal.aborted) setPhotos([]); });
    return () => controller.abort();
  }, [api, profile.id, profile.updatedAt]);
  if (photos === null) return <p className="mt-3 text-xs text-slate-500">Đang tải ảnh cửa hàng…</p>;
  return <div className="mt-3"><p className="text-xs font-medium text-slate-500">Ảnh cửa hàng</p>
    {photos.length === 0 ? <p className="mt-1 text-sm text-amber-700">Chưa có ảnh nào. Hồ sơ tạo trước khi có yêu cầu ảnh, hãy yêu cầu trạm bổ sung.</p>
      : <div className="mt-2"><ProviderPhotoGallery photos={photos} loadUrl={(id, signal) => api.photoUrl(id, signal)} />
        {!photosComplete(photos) && <p className="mt-2 text-sm text-amber-700">Chưa đủ ảnh: cần ít nhất 1 ảnh mặt tiền và 2 ảnh cận cảnh.</p>}</div>}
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
  const [reviewTarget, setReviewTarget] = useState<BusinessProfile | null>(null);
  const [reason, setReason] = useState("");
  useEffect(() => {
    const controller = new AbortController();
    setLoading(true); setError("");
    api.management(controller.signal).then(value => { if (!controller.signal.aborted) setProfiles(value); })
      .catch(e => { if (!controller.signal.aborted) setError(e instanceof Error ? e.message : "Không thể tải hồ sơ."); })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [api, reload]);
  async function deactivate(profile: BusinessProfile) {
    if (busy) return;
    const reason = window.prompt(`Lý do đình chỉ trạm ${profile.businessName} (bắt buộc, tối đa 300 ký tự). Lý do sẽ được gửi cho trạm.`)?.trim();
    if (reason === undefined) return;
    if (!reason || reason.length > 300) { setError("Nhập lý do đình chỉ, tối đa 300 ký tự."); return; }
    setBusy(profile.id); setError(""); setMessage("");
    try {
      const updated = await api.suspend(profile.id, reason);
      setProfiles(value => value.map(item => item.id === updated.id ? updated : item));
      setMessage(`Đã đình chỉ trạm ${updated.businessName}.`);
    } catch (e) { setError(e instanceof Error ? e.message : "Không thể đình chỉ hồ sơ."); }
    finally { setBusy(undefined); }
  }
  async function reinstate(profile: BusinessProfile) {
    if (busy || !window.confirm(`Gỡ đình chỉ trạm ${profile.businessName}? Hồ sơ chuyển về bản nháp; trạm phải gửi duyệt lại trước khi hiển thị với cư dân.`)) return;
    setBusy(profile.id); setError(""); setMessage("");
    try {
      const updated = await api.reinstate(profile.id);
      setProfiles(value => value.map(item => item.id === updated.id ? updated : item));
      setMessage(`Đã gỡ đình chỉ trạm ${updated.businessName}. Trạm cần gửi duyệt lại.`);
    } catch (e) { setError(e instanceof Error ? e.message : "Không thể gỡ đình chỉ hồ sơ."); }
    finally { setBusy(undefined); }
  }
  async function review(profile: BusinessProfile, approved: boolean) {
    if (busy) return;
    if (!approved && (!reason.trim() || reason.trim().length > 300)) { setError("Nhập lý do từ chối, tối đa 300 ký tự."); return; }
    if (approved && !window.confirm(`Duyệt hồ sơ ${profile.businessName}? Hồ sơ đủ điều kiện sẽ được công khai.`)) return;
    setBusy(profile.id); setError(""); setMessage("");
    try {
      const updated = await api.review(profile.id, approved, approved ? null : reason.trim());
      setProfiles(value => value.map(item => item.id === updated.id ? updated : item));
      setMessage(approved ? `Đã duyệt ${updated.businessName}.` : `Đã từ chối ${updated.businessName}.`);
      setReviewTarget(null); setReason("");
    } catch (e) { setError(e instanceof Error ? e.message : "Không thể xét duyệt hồ sơ."); }
    finally { setBusy(undefined); }
  }
  const visible = profiles.filter(profile => (statusFilter === "all" || profile.status === statusFilter)
    && `${profile.businessName} ${profile.phone} ${profile.address}`.toLocaleLowerCase().includes(query.trim().toLocaleLowerCase()));
  const profilePage = usePagination(visible, 10);
  // Signs of a spam or copied registration, shown to the administrator before a decision.
  const normalizePhone = (phone: string) => { const digits = phone.replace(/\D/g, ""); return digits.startsWith("84") && digits.length >= 11 ? "0" + digits.slice(2) : digits; };
  const metersBetween = (a: BusinessProfile, b: BusinessProfile) => {
    if (a.latitude === null || a.longitude === null || b.latitude === null || b.longitude === null) return Infinity;
    const rad = Math.PI / 180, dLat = (b.latitude - a.latitude) * rad, dLon = (b.longitude - a.longitude) * rad;
    const h = Math.sin(dLat / 2) ** 2 + Math.cos(a.latitude * rad) * Math.cos(b.latitude * rad) * Math.sin(dLon / 2) ** 2;
    return 6371000 * 2 * Math.atan2(Math.sqrt(Math.min(1, h)), Math.sqrt(Math.max(0, 1 - h)));
  };
  const warnings = (profile: BusinessProfile) => profiles.filter(other => other.id !== profile.id && other.status !== "Suspended").flatMap(other => [
    ...(normalizePhone(other.phone) === normalizePhone(profile.phone) ? [`Trùng số điện thoại với trạm "${other.businessName}" (${labels[other.status as keyof typeof labels] ?? other.status}).`] : []),
    ...(metersBetween(profile, other) < 30 ? [`Ghim cách trạm "${other.businessName}" chưa tới 30 m.`] : []),
  ]);
  return <div className="space-y-6">
    <PageHeader title="Trạm dịch vụ" subtitle="Hồ sơ trạm dịch vụ, xét duyệt đăng ký và ngừng hoạt động." />
    <div className="grid grid-cols-3 gap-3">{([["Tổng số trạm", profiles.length], ["Chờ duyệt", profiles.filter(p => p.status === "Pending").length], ["Đã duyệt", profiles.filter(p => p.status === "Approved").length]] as const).map(([label, count]) =>
      <div key={label} className="rounded-2xl border border-slate-200 bg-white p-4"><p className="text-xs font-medium text-slate-500">{label}</p><p className="mt-1.5 text-xl font-bold text-slate-900">{count} trạm</p></div>)}</div>
    {error && <div role="alert" className="flex items-center justify-between rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">{error}<button type="button" disabled={!!busy} onClick={() => setReload(value => value + 1)} className="font-semibold hover:underline">Thử lại</button></div>}
    {message && <p role="status" className="rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">{message}</p>}
    <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:flex-row sm:items-center">
      <label className="flex-1"><span className="sr-only">Tìm trạm dịch vụ</span><input value={query} onChange={event => setQuery(event.target.value)} placeholder="Tên trạm, số điện thoại hoặc địa chỉ" className={`${inputClass} mt-0`} /></label>
      <select value={statusFilter} onChange={event => setStatusFilter(event.target.value)} aria-label="Lọc theo trạng thái" className={`${inputClass} mt-0 sm:w-52`}><option value="all">Mọi trạng thái</option>{Object.entries(labels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}</select>
      <button type="button" disabled={!!busy} onClick={() => setReload(value => value + 1)} className={secondary}>Làm mới</button>
    </div>
    {loading ? <div className="space-y-3">{[1, 2, 3].map(i => <div key={i} className="h-28 animate-pulse rounded-2xl bg-slate-100" />)}</div>
      : visible.length === 0 ? <div className="rounded-2xl border border-slate-200 bg-white px-6 py-14 text-center text-sm text-slate-500">Không có trạm dịch vụ phù hợp.</div> :
      <div className="space-y-4">{profilePage.items.map(profile => <article key={profile.id} className={card}>
        <div className="flex flex-wrap items-center justify-between gap-3"><h2 className="text-base font-semibold text-slate-900">{profile.businessName}</h2><StatusBadge status={profile.status} /></div>
        <dl className="mt-3 grid gap-3 text-sm sm:grid-cols-2">
          <div><dt className="text-xs font-medium text-slate-500">Điện thoại</dt><dd className="text-slate-900">{profile.phone}</dd></div>
          <div><dt className="text-xs font-medium text-slate-500">Địa chỉ</dt><dd className="text-slate-900">{profile.address}</dd></div>
          <div><dt className="text-xs font-medium text-slate-500">Giờ hoạt động</dt><dd className="text-slate-900">{profile.operatingHours || "Chưa bổ sung"}</dd></div>
          <div><dt className="text-xs font-medium text-slate-500">Tọa độ</dt><dd className="text-slate-900">{profile.latitude !== null ? <a href={`https://www.google.com/maps?q=${profile.latitude},${profile.longitude}`} target="_blank" rel="noreferrer" className="font-semibold text-blue-700 hover:underline">{profile.latitude}, {profile.longitude} · Xem trên bản đồ</a> : "Chưa bổ sung"}</dd></div>
          <div className="sm:col-span-2"><dt className="text-xs font-medium text-slate-500">Mô tả</dt><dd className="text-slate-900">{profile.description || "Chưa bổ sung"}</dd></div>
          {profile.rejectReason && <div className="sm:col-span-2"><dt className="text-xs font-medium text-slate-500">Lý do từ chối</dt><dd className="text-rose-700">{profile.rejectReason}</dd></div>}
          {profile.status === "Suspended" && profile.suspendReason && <div className="sm:col-span-2"><dt className="text-xs font-medium text-slate-500">Lý do đình chỉ</dt><dd className="text-rose-700">{profile.suspendReason}</dd></div>}
          <div><dt className="text-xs font-medium text-slate-500">Được giới thiệu bởi</dt><dd className="text-slate-900">{profile.invitedByName ?? (profile.invitedBy ? "Tài khoản đã xóa" : "Trạm tạo trước khi có mã mời")}</dd></div>
        </dl>
        <AdminPhotos api={api} profile={profile} />
        {profile.status === "Pending" && warnings(profile).length > 0 && <ul role="alert" className="mt-3 list-disc space-y-1 rounded-xl border border-amber-200 bg-amber-50 py-3 pl-8 pr-4 text-sm text-amber-800">
          {warnings(profile).map(text => <li key={text}>{text}</li>)}</ul>}
        {profile.status === "Pending" && <p className="mt-3 text-xs text-slate-500">Trước khi duyệt: mở bản đồ để kiểm tra ghim có đúng mặt tiền cửa hàng tại địa chỉ đã khai, và gọi thử số điện thoại.</p>}
        <div className="mt-4 flex flex-wrap gap-3">
          {profile.status === "Pending" && <>
            <button type="button" disabled={!!busy} onClick={() => void review(profile, true)} className={primary}>Duyệt hồ sơ</button>
            <button type="button" disabled={!!busy} onClick={() => { setReviewTarget(profile); setReason(""); setError(""); }} className={secondary}>Từ chối</button>
          </>}
          {profile.status !== "Suspended" && <button type="button" disabled={!!busy} onClick={() => void deactivate(profile)} className={danger}>{busy === profile.id ? "Đang xử lý…" : "Đình chỉ"}</button>}
          {profile.status === "Suspended" && <button type="button" disabled={!!busy} onClick={() => void reinstate(profile)} className={secondary}>{busy === profile.id ? "Đang xử lý…" : "Gỡ đình chỉ"}</button>}
        </div>
        {reviewTarget?.id === profile.id && <form onSubmit={event => { event.preventDefault(); void review(profile, false); }} className="mt-4 rounded-xl border border-amber-200 bg-amber-50 p-4">
          <label className="block text-sm font-medium text-slate-700">Lý do từ chối<textarea required maxLength={300} rows={3} value={reason} onChange={event => setReason(event.target.value)} disabled={!!busy} className={inputClass} /></label>
          <div className="mt-3 flex gap-3"><button type="submit" disabled={!!busy} className={danger}>Xác nhận từ chối</button>
            <button type="button" disabled={!!busy} onClick={() => setReviewTarget(null)} className={secondary}>Hủy</button></div>
        </form>}
      </article>)}<Pagination state={profilePage} unit="trạm" /></div>}
  </div>;
}
