import { useEffect, useMemo, useState, type FormEvent } from "react";
import { Link, Navigate, useLocation } from "react-router-dom";
import { useAuth } from "../../../auth";
import { createBusinessProfileApi } from "../../data/businessProfileApi";
import { BusinessProfileError, type BusinessProfile, type BusinessProfileInput, type ProviderNotice } from "../../domain/businessProfile";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";

const labels = { Draft: "Bản nháp", Pending: "Chờ duyệt", Approved: "Đã duyệt", Rejected: "Bị từ chối", Suspended: "Ngừng hoạt động" };
const empty = { businessName: "", phone: "", address: "", latitude: "", longitude: "", description: "", operatingHours: "" };

export function BusinessProfilePage() {
  const { status, user, authFetch, logout } = useAuth();
  const location = useLocation();
  const api = useMemo(() => createBusinessProfileApi(authFetch), [authFetch]);
  const [profile, setProfile] = useState<BusinessProfile | null>(null);
  const [form, setForm] = useState(empty);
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
      .catch(() => { if (!controller.signal.aborted) setNoticeError("Chưa tải được thông báo. Bạn có thể bấm Làm mới trạng thái để thử lại."); });
    api.mine(controller.signal).then(value => { if (!controller.signal.aborted) adopt(value); })
      .catch(e => { if (!controller.signal.aborted) { setError(e instanceof Error ? e.message : "Không thể tải hồ sơ."); setLoadFailed(true); } })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [api, status, user?.id, user?.role, reload]);

  const editable = !profile || profile.status === "Draft" || profile.status === "Rejected" || profile.status === "Approved";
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
    const input: BusinessProfileInput = { ...form, latitude: form.latitude.trim() === "" ? null : Number(form.latitude),
      longitude: form.longitude.trim() === "" ? null : Number(form.longitude), description: form.description.trim() || null,
      operatingHours: form.operatingHours.trim() || null };
    if ((input.latitude !== null && !Number.isFinite(input.latitude)) || (input.longitude !== null && !Number.isFinite(input.longitude))) {
      setError("Tọa độ phải là số hợp lệ."); return;
    }
    void execute(() => profile ? api.update(input) : api.create(input), profile ? "Đã cập nhật hồ sơ." : "Đã tạo hồ sơ nháp.");
  }

  if (status === "loading") return <p className="p-8" role="status">Đang kiểm tra phiên đăng nhập…</p>;
  if (status === "anonymous") return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  if (user?.role === "ADMIN") return <ProviderAdministration />;
  if (user?.role !== "PROVIDER") return <main className="p-8"><h1 className="text-xl font-bold">Hồ sơ doanh nghiệp</h1><p>Trang này dành cho tài khoản nhà cung cấp dịch vụ.</p><Link to="/">Về trang chủ</Link></main>;

  return <main className="min-h-screen bg-[#F3F7F5] px-4 py-8 text-[#123B35]">
    <div className="mx-auto max-w-3xl space-y-5">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <div><Link to="/" className="text-sm underline">SmartLiving</Link><h1 className="mt-2 text-2xl font-bold">Hồ sơ doanh nghiệp của tôi</h1><p className="text-sm text-slate-600">FE-17 · {user.email}</p></div>
        <button type="button" disabled={busy} onClick={() => void logout()} className="rounded-lg border bg-white px-4 py-2">Đăng xuất</button>
      </header>
      {error && <div role="alert" className="rounded-xl border border-red-200 bg-red-50 p-4 text-red-800">{error}{field && <span className="block text-sm">Trường: {field}</span>}</div>}
      {message && <p role="status" className="rounded-xl bg-emerald-100 p-4">{message}</p>}
      {loading ? <p role="status">Đang tải hồ sơ…</p> : loadFailed ? <button onClick={() => setReload(value => value + 1)} className="rounded-lg border bg-white p-3">Thử tải lại</button> : <>
        <ol aria-label="Quy trình hồ sơ" className="grid grid-cols-3 gap-3 text-sm">
          {["1. Tạo hồ sơ nháp", "2. Gửi xét duyệt", "3. Công khai sau duyệt"].map(step => <li key={step} className="rounded-xl border bg-white p-3">{step}</li>)}
        </ol>
        <section className="rounded-2xl border bg-white p-6">
          <h2 className="font-bold">{profile ? labels[profile.status] : "Chưa có hồ sơ"}</h2>
          <p className="mt-2 text-sm text-slate-600">Hồ sơ nháp và chờ duyệt chưa xuất hiện trong danh sách nhà cung cấp. Chỉnh sửa thông tin hồ sơ đã duyệt sẽ chuyển lại sang chờ duyệt.</p>
          {profile?.rejectReason && <p className="mt-2 text-red-700">Lý do từ chối: {profile.rejectReason}</p>}
          {profile?.status === "Suspended" && <p className="mt-2">Hồ sơ đã ngừng hoạt động. Dữ liệu được giữ lại, không thể sửa hoặc gửi duyệt lại tại đây.</p>}
          {profile?.status === "Pending" && <p className="mt-2">Đang chờ quản trị viên xét duyệt. Không thể sửa trong thời gian này.</p>}
          <button type="button" disabled={busy} onClick={() => {
            if (!dirty || window.confirm("Tải lại sẽ bỏ các thay đổi chưa lưu. Tiếp tục?")) setReload(value => value + 1);
          }} className="mt-3 text-sm underline disabled:opacity-50">Làm mới trạng thái</button>
        </section>
        {profile && !editing && <section className="rounded-2xl border bg-white p-6">
          <div className="flex flex-wrap items-center justify-between gap-3"><h2 className="text-xl font-bold">{profile.businessName}</h2>
            {editable && <button type="button" disabled={busy} onClick={() => { setEditing(true); setMessage(""); setError(""); }} className="rounded-lg border px-4 py-2">Chỉnh sửa hồ sơ</button>}
          </div>
          <dl className="mt-5 grid gap-5 sm:grid-cols-2">
            {[["Điện thoại", profile.phone], ["Địa chỉ", profile.address], ["Giờ hoạt động", profile.operatingHours || "Chưa bổ sung"],
              ["Tọa độ", profile.latitude !== null ? `${profile.latitude}, ${profile.longitude}` : "Chưa bổ sung"],
              ["Mô tả", profile.description || "Chưa bổ sung"]].map(([label, value]) => <div key={label}><dt className="text-sm text-slate-500">{label}</dt><dd className="mt-1 whitespace-pre-wrap">{value}</dd></div>)}
          </dl>
        </section>}
        <section className="space-y-4 rounded-2xl border bg-white p-6" aria-busy={busy}>
        {(!profile || editing) && <form onSubmit={save}>
          <fieldset disabled={busy || !editable} className="space-y-4">
            {([
              ["businessName", "Tên doanh nghiệp", 150, true], ["phone", "Số điện thoại", 20, true],
              ["address", "Địa chỉ", 300, true], ["latitude", "Vĩ độ (-90 đến 90)", undefined, false],
              ["longitude", "Kinh độ (-180 đến 180)", undefined, false],
              ["operatingHours", "Giờ hoạt động (ví dụ 08:00–20:00)", 100, false],
            ] as const).map(([key, label, maxLength, required]) => <label key={key} className="block text-sm font-medium" htmlFor={key}>
              {label}{required ? " *" : ""}<input id={key} name={key} value={form[key]} required={required} maxLength={maxLength}
                type={key === "phone" ? "tel" : key === "latitude" || key === "longitude" ? "number" : "text"}
                min={key === "latitude" ? -90 : key === "longitude" ? -180 : undefined}
                max={key === "latitude" ? 90 : key === "longitude" ? 180 : undefined} step="0.000001"
                aria-invalid={field?.toLowerCase() === key.toLowerCase()}
                onChange={event => setForm(value => ({ ...value, [key]: event.target.value }))}
                className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 disabled:bg-slate-100" />
            </label>)}
            <label className="block text-sm font-medium" htmlFor="description">Mô tả<textarea id="description" maxLength={2000} rows={4} value={form.description} onChange={event => setForm(value => ({ ...value, description: event.target.value }))} className="mt-1 block w-full rounded-lg border border-slate-300 p-3 disabled:bg-slate-100" /></label>
            <p className="text-sm text-slate-600">Tọa độ có thể để trống khi tạo nháp; cần nhập cả vĩ độ và kinh độ trước khi gửi duyệt.</p>
            {editable && <button type="submit" className="rounded-lg bg-[#126B57] px-5 py-3 font-semibold text-white disabled:opacity-50">{busy ? "Đang xử lý…" : profile ? "Lưu thay đổi" : "Tạo hồ sơ nháp"}</button>}
            {profile && <button type="button" disabled={busy} onClick={() => { adopt(profile); setError(""); setField(undefined); }} className="ml-3 rounded-lg border px-4 py-3">Hủy chỉnh sửa</button>}
          </fieldset>
        </form>}
          {profile && <div className="flex flex-wrap gap-3 border-t pt-4">
            {(profile.status === "Draft" || profile.status === "Rejected") && <button type="button" disabled={busy || dirty} onClick={() => void execute(api.submit, "Đã gửi hồ sơ để xét duyệt.")} className="rounded-lg bg-[#126B57] px-4 py-2 text-white disabled:opacity-50">Gửi duyệt</button>}
            {profile.status !== "Suspended" && <button type="button" disabled={busy} onClick={() => {
              if (window.confirm("Ngừng hoạt động hồ sơ doanh nghiệp? Hồ sơ sẽ bị ẩn, dữ liệu lịch sử được giữ lại."))
                void execute(api.deactivate, "Đã ngừng hoạt động hồ sơ.");
            }} className="rounded-lg border border-red-300 px-4 py-2 text-red-700 disabled:opacity-50">Ngừng hoạt động</button>}
            {dirty && <p className="w-full text-sm text-amber-800">Vui lòng lưu thay đổi trước khi gửi duyệt.</p>}
          </div>}
        </section>
        <section className="rounded-2xl border bg-white p-6"><h2 className="font-bold">Thông báo hồ sơ</h2>
          {noticeError && <p role="status" className="mt-2 text-amber-800">{noticeError}</p>}
          {notices.length === 0 ? <p className="mt-2 text-sm text-slate-500">Chưa có thông báo hồ sơ.</p> :
            <ul className="mt-3 space-y-3">{notices.slice(0, 10).map(notice => <li key={notice.id} className="border-t pt-3"><p className="font-medium">{notice.title}</p><p className="text-sm text-slate-600">{notice.content}</p></li>)}</ul>}
        </section>
      </>}
    </div>
  </main>;
}

function ProviderAdministration() {
  const { authFetch, logout } = useAuth();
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
    if (busy || !window.confirm(`Ngừng hoạt động hồ sơ ${profile.businessName}? Dữ liệu lịch sử được giữ lại.`)) return;
    setBusy(profile.id); setError(""); setMessage("");
    try {
      const updated = await api.deactivateById(profile.id);
      setProfiles(value => value.map(item => item.id === updated.id ? updated : item));
      setMessage(`Đã ngừng hoạt động hồ sơ ${updated.businessName}.`);
    } catch (e) { setError(e instanceof Error ? e.message : "Không thể ngừng hồ sơ."); }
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
  return <main className="min-h-screen bg-[#F3F7F5] p-6 text-[#123B35]"><div className="mx-auto max-w-5xl space-y-5">
    <Link to="/dashboard" className="underline">Về Dashboard</Link>
    <button type="button" disabled={!!busy} onClick={() => void logout()} className="float-right rounded-lg border bg-white px-4 py-2">Đăng xuất</button>
    <h1 className="text-2xl font-bold">FE-17 · Hồ sơ nhà cung cấp</h1>
    <p>Xem hồ sơ, xét duyệt đăng ký và ngừng hoạt động nhà cung cấp.</p>
    <div className="grid grid-cols-3 gap-3">{[["Tổng hồ sơ", profiles.length], ["Chờ duyệt", profiles.filter(p => p.status === "Pending").length], ["Đã duyệt", profiles.filter(p => p.status === "Approved").length]].map(([label, count]) => <div key={label} className="rounded-xl border bg-white p-4"><p className="text-sm text-slate-500">{label}</p><p className="text-2xl font-bold">{count}</p></div>)}</div>
    {error && <div role="alert" className="rounded-xl bg-red-50 p-4 text-red-800">{error}<button disabled={!!busy} onClick={() => setReload(value => value + 1)} className="ml-4 underline">Tải lại</button></div>}
    {message && <p role="status" className="rounded-xl bg-emerald-100 p-4">{message}</p>}
    <label className="block">Tìm hồ sơ<input value={query} onChange={event => setQuery(event.target.value)} className="ml-3 rounded-lg border p-2" /></label>
    <label className="block">Trạng thái<select value={statusFilter} onChange={event => setStatusFilter(event.target.value)} className="ml-3 rounded-lg border p-2"><option value="all">Tất cả</option>{Object.entries(labels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}</select></label>
    <button disabled={!!busy} onClick={() => setReload(value => value + 1)} className="underline">Làm mới danh sách</button>
    {loading ? <p role="status">Đang tải hồ sơ…</p> : visible.length === 0 ? <p>Không có hồ sơ phù hợp.</p> :
      <div className="space-y-4">{profilePage.items.map(profile => <article key={profile.id} className="rounded-xl border bg-white p-5">
        <div className="flex flex-wrap justify-between gap-3"><h2 className="font-bold">{profile.businessName}</h2><span>{labels[profile.status]}</span></div>
        <dl className="mt-3 grid gap-2 text-sm sm:grid-cols-2">
          <div><dt className="text-slate-500">Điện thoại</dt><dd>{profile.phone}</dd></div>
          <div><dt className="text-slate-500">Địa chỉ</dt><dd>{profile.address}</dd></div>
          <div><dt className="text-slate-500">Giờ hoạt động</dt><dd>{profile.operatingHours || "Chưa bổ sung"}</dd></div>
          <div><dt className="text-slate-500">Tọa độ</dt><dd>{profile.latitude !== null ? `${profile.latitude}, ${profile.longitude}` : "Chưa bổ sung"}</dd></div>
          <div><dt className="text-slate-500">Mô tả</dt><dd>{profile.description || "Chưa bổ sung"}</dd></div>
          {profile.rejectReason && <div><dt className="text-slate-500">Lý do từ chối</dt><dd>{profile.rejectReason}</dd></div>}
        </dl>
        {profile.status === "Pending" && <div className="mt-4 flex gap-3">
          <button disabled={!!busy} onClick={() => void review(profile, true)} className="rounded-lg bg-[#126B57] px-4 py-2 text-white disabled:opacity-50">Duyệt hồ sơ</button>
          <button disabled={!!busy} onClick={() => { setReviewTarget(profile); setReason(""); setError(""); }} className="rounded-lg border px-4 py-2">Từ chối</button>
        </div>}
        {reviewTarget?.id === profile.id && <form onSubmit={event => { event.preventDefault(); void review(profile, false); }} className="mt-4 rounded-xl border border-amber-200 bg-amber-50 p-4">
          <label className="block">Lý do từ chối<textarea required maxLength={300} rows={3} value={reason} onChange={event => setReason(event.target.value)} disabled={!!busy} className="mt-2 block w-full rounded-lg border p-3" /></label>
          <button type="submit" disabled={!!busy} className="mt-3 rounded-lg border border-red-300 px-4 py-2 text-red-700">Xác nhận từ chối</button>
          <button type="button" disabled={!!busy} onClick={() => setReviewTarget(null)} className="ml-3 underline">Hủy</button>
        </form>}
        {profile.status !== "Suspended" && <button disabled={!!busy} onClick={() => void deactivate(profile)} className="mt-4 rounded-lg border border-red-300 px-4 py-2 text-red-700 disabled:opacity-50">{busy === profile.id ? "Đang xử lý…" : "Ngừng hoạt động"}</button>}
      </article>)}<Pagination state={profilePage} unit="hồ sơ" /></div>}
  </div></main>;
}
