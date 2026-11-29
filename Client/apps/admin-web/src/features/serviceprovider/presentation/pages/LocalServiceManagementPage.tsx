import { WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { useEffect, useMemo, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../../../auth";
import { createLocalServiceApi } from "../../data/localServiceApi";
import { createBusinessProfileApi } from "../../data/businessProfileApi";
import { ServiceLocationPicker, serviceLocationPayload } from "../widgets/ServiceLocationPicker";
import { LocalServiceError, type LocalService, type ListingStatus, type ServiceCategory, type ServiceNotice } from "../../domain/localService";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { formatVnd } from "../../../minihouse";

const labels: Record<ListingStatus, string> = { Draft: "Bản nháp", AwaitingSponsor: "Chờ chủ trọ xác nhận", Pending: "Chờ duyệt", Published: "Đang công khai", Unpublished: "Đã duyệt · Đang ẩn", Rejected: "Bị từ chối" };
const blank = { categoryId: "", name: "", description: "", priceFrom: "", priceTo: "", priceNote: "", openingHours: "", imageUrl: "", latitude: "", longitude: "" };
const blankCategory = { code: "", name: "", icon: "", sortOrder: "0", isActive: true };
const button = "rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50";
const primary = "rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50";
const inputClass = "mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100 disabled:bg-slate-100";
const card = "rounded-2xl border border-slate-200 bg-white p-5";
const money = (value: number | null) => value === null ? "Chưa ghi giá" : formatVnd(value);

export function LocalServiceManagementPage() {
  const { status, user, authFetch } = useAuth();
  const api = useMemo(() => createLocalServiceApi(authFetch), [authFetch]);
  const addressApi = useMemo(() => createBusinessProfileApi(authFetch), [authFetch]);
  const admin = user?.role === "ADMIN";
  const [list, setList] = useState<LocalService[]>([]);
  const [categories, setCategories] = useState<ServiceCategory[]>([]);
  const [profile, setProfile] = useState<{ status: string; latitude: number | null; longitude: number | null } | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadFailed, setLoadFailed] = useState(false);
  const [busy, setBusy] = useState(false);
  const [reload, setReload] = useState(0);
  const [error, setError] = useState("");
  const [field, setField] = useState<string>();
  const [message, setMessage] = useState("");
  const [query, setQuery] = useState("");
  const [filter, setFilter] = useState("");
  const [categoryFilter, setCategoryFilter] = useState("");
  const [sort, setSort] = useState("updated");
  const [selected, setSelected] = useState<LocalService | null>(null);
  const [detailClosed, setDetailClosed] = useState(false);
  const [editing, setEditing] = useState(false);
  const [form, setForm] = useState(blank);
  const [useStation, setUseStation] = useState(true);
  const [locationLabel, setLocationLabel] = useState("");
  const [rejectId, setRejectId] = useState<string | null>(null);
  const [reason, setReason] = useState("");
  const [categoryOpen, setCategoryOpen] = useState(false);
  const [categoryId, setCategoryId] = useState<string | null>(null);
  const [categoryForm, setCategoryForm] = useState(blankCategory);
  const [notices, setNotices] = useState<ServiceNotice[]>([]);
  const [noticeError, setNoticeError] = useState("");
  const [confirmation, setConfirmation] = useState<{ text: string; run: () => void } | null>(null);

  useEffect(() => {
    if (status !== "authenticated" || !["PROVIDER", "ADMIN"].includes(user?.role ?? "")) return;
    const controller = new AbortController();
    setLoading(true); setLoadFailed(false); setError("");
    Promise.all([api.listings(admin, controller.signal), api.categories(controller.signal), admin ? Promise.resolve(null) : api.profile(controller.signal)])
      .then(([services, cats, own]) => { if (!controller.signal.aborted) { setList(services); setCategories(cats); setProfile(own); } })
      .catch(e => { if (!controller.signal.aborted) { setError(e instanceof Error ? e.message : "Không tải được dữ liệu."); setLoadFailed(true); } })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    if (!admin) {
      setNoticeError("");
      api.notices(controller.signal).then(value => { if (!controller.signal.aborted) setNotices(value); })
        .catch(() => { if (!controller.signal.aborted) setNoticeError("Chưa tải được thông báo. Bấm Làm mới để thử lại."); });
    }
    return () => controller.abort();
  }, [api, status, user?.id, user?.role, admin, reload]);

  function closeEditor() { setDetailClosed(true); setSelected(null); setEditing(false); setForm(blank); setUseStation(true); setLocationLabel(""); }
  function focusServicePanel() {
    requestAnimationFrame(() => document.getElementById("service-panel")?.focus());
  }
  function openService(service: LocalService) {
    if (editing) { setConfirmation({ text: "Bỏ các thay đổi chưa lưu?", run: () => { closeEditor(); setDetailClosed(false); setSelected(service); focusServicePanel(); } }); return; }
    setDetailClosed(false); focusServicePanel(); setSelected(service); setEditing(false); setError(""); setField(undefined);
  }
  function startEdit(service: LocalService | null) {
    setDetailClosed(false); focusServicePanel(); setSelected(service); setEditing(true); setField(undefined); setError("");
    setUseStation(!service || (service.latitude === null && service.longitude === null)); setLocationLabel("");
    setForm(service ? { categoryId: service.categoryId, name: service.name, description: service.description ?? "",
      priceFrom: service.priceFrom?.toString() ?? "", priceTo: service.priceTo?.toString() ?? "", priceNote: service.priceNote ?? "",
      openingHours: service.openingHours ?? "", imageUrl: service.imageUrl ?? "", latitude: service.latitude?.toString() ?? "", longitude: service.longitude?.toString() ?? "" }
      : { ...blank, categoryId: categories.find(c => c.isActive)?.id ?? "" });
  }
  async function execute(work: () => Promise<unknown>, success: string, close = true) {
    if (busy) return;
    setBusy(true); setError(""); setField(undefined); setMessage("");
    try { await work(); setMessage(success); if (close) { closeEditor(); setCategoryOpen(false); setRejectId(null); } setReload(value => value + 1); }
    catch (e) { setError(e instanceof Error ? e.message : "Không thể lưu."); if (e instanceof LocalServiceError) setField(e.field); }
    finally { setBusy(false); }
  }
  function save(event: FormEvent) {
    event.preventDefault();
    const number = (text: string) => text.trim() === "" ? null : Number(text);
    const numbers = { priceFrom: number(form.priceFrom), priceTo: number(form.priceTo) };
    if (Object.values(numbers).some(value => value !== null && !Number.isFinite(value))) { setError("Giá phải là số hợp lệ."); return; }
    let location;
    try { location = serviceLocationPayload({ address: locationLabel, latitude: form.latitude, longitude: form.longitude }, useStation); }
    catch (e) { if (e instanceof LocalServiceError) { setError(e.message); setField(e.field); } return; }
    const data = { ...form, ...numbers, ...location, description: form.description.trim() || null, priceNote: form.priceNote.trim() || null,
      openingHours: form.openingHours.trim() || null, imageUrl: form.imageUrl.trim() || null };
    void execute(() => selected ? api.update(selected.id, data) : api.create(data), "Đã lưu dịch vụ. Nội dung đã duyệt nếu thay đổi sẽ được xét duyệt lại.");
  }
  function categorySave(event: FormEvent) {
    event.preventDefault();
    const sortOrder = Number(categoryForm.sortOrder);
    if (!Number.isInteger(sortOrder) || sortOrder < 0 || sortOrder > 2147483647) { setError("Thứ tự danh mục phải là số nguyên không âm hợp lệ."); return; }
    void execute(() => api.saveCategory(categoryId, { ...categoryForm, icon: categoryForm.icon.trim() || null, sortOrder }), "Đã lưu danh mục.");
  }
  function editCategory(category: ServiceCategory | null) {
    setCategoryId(category?.id ?? null); setCategoryOpen(true); setError("");
    setCategoryForm(category ? { code: category.code, name: category.name, icon: category.icon ?? "", sortOrder: category.sortOrder.toString(), isActive: category.isActive } : blankCategory);
  }
  const visible = list.filter(s => (!filter || s.publishStatus === filter) && (!categoryFilter || s.categoryId === categoryFilter)
    && `${s.name} ${s.description ?? ""}`.toLocaleLowerCase("vi").includes(query.toLocaleLowerCase("vi")))
    .sort((a, b) => sort === "name" ? a.name.localeCompare(b.name, "vi") : b.updatedAt.localeCompare(a.updatedAt));
  const categoryName = (id: string) => categories.find(c => c.id === id)?.name ?? "Danh mục đã ngừng sử dụng";
  const servicePage = usePagination(visible, 10);
  const preview = detailClosed ? null : servicePage.items.find(service => service.id === selected?.id) ?? servicePage.items[0];
  // Paused by the station itself or suspended by an administrator: services cannot be changed until it is active again.
  const suspended = profile?.status === "Suspended" || profile?.status === "Inactive";
  const canEdit = !admin && !!profile && !suspended;
  const stationPoint = profile?.latitude != null && profile.longitude != null ? { latitude: profile.latitude, longitude: profile.longitude } : null;

  // The portal guards the route and only gives it to admins and service stations.
  if (status !== "authenticated" || (!admin && user?.role !== "PROVIDER")) return null;

  return <div className="space-y-6">
    <WorkspaceHeading title={admin ? "Dịch vụ địa phương" : "Dịch vụ của trạm"} description={admin ? "Duyệt dịch vụ do các trạm đăng và quản lý danh mục hiển thị cho cư dân." : "Theo dõi danh mục, giá và trạng thái hiển thị của các dịch vụ tại trạm."}
      actions={!admin && <button className={primary} disabled={busy || !canEdit || editing} onClick={() => startEdit(null)}>Tạo dịch vụ</button>} />
    {error && <div role="alert" className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">{error}</div>}
    {message && <p role="status" className="rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">{message}</p>}
    {confirmation && <section role="alertdialog" aria-modal="true" aria-labelledby="confirm-title" className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4"><div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-xl"><h2 id="confirm-title" className="text-lg font-bold">Xác nhận thao tác</h2><p className="mt-3">{confirmation.text}</p><div className="mt-5 flex gap-3"><button autoFocus className={primary} onClick={() => { const action = confirmation.run; setConfirmation(null); action(); }}>Xác nhận</button><button className={button} onClick={() => setConfirmation(null)}>Hủy</button></div></div></section>}
    {loading ? <div className="space-y-3">{[1, 2, 3].map(i => <div key={i} className="h-24 animate-pulse rounded-2xl bg-slate-100" />)}</div> : loadFailed ? <button className={button} onClick={() => setReload(v => v + 1)}>Thử tải lại</button> : <>
      {!admin && (!profile || profile.status !== "Approved") && <section className={card}>
        {!profile ? <p className="mt-2 text-sm">Bạn cần <Link to="/provider-profile" className="font-semibold text-blue-700 hover:underline">tạo hồ sơ trạm dịch vụ</Link> trước.</p>
          : suspended ? <p className="mt-2 text-sm text-rose-700">Trạm đã ngừng hoạt động. Bạn có thể xem lịch sử và ẩn dịch vụ đang công khai.</p>
          : profile.status !== "Approved" && <p className="mt-2 text-sm text-amber-700">Hồ sơ trạm chưa được duyệt; bạn có thể soạn bản nháp nhưng chưa thể gửi duyệt hay công khai dịch vụ.</p>}
      </section>}
      <div className="flex flex-wrap gap-2" aria-label="Lọc nhanh dịch vụ">
        {([["",admin ? "Tất cả dịch vụ" : "Dịch vụ của trạm"],["Pending","Chờ duyệt"],["Published","Đang công khai"]] as const).map(([value,label]) => <button key={value} type="button" aria-pressed={filter === value} onClick={() => setFilter(value)}
          className={`rounded-lg px-3.5 py-2.5 text-sm font-semibold ${filter === value ? "bg-blue-100 text-blue-800" : "text-slate-600 hover:bg-slate-100"}`}>{label}</button>)}
        {admin && <a href="#service-categories" className="rounded-lg px-3.5 py-2.5 text-sm font-semibold text-blue-700 hover:bg-blue-50">Danh mục</a>}
      </div>
      <section aria-label="Lọc dịch vụ">
        <div className="flex flex-wrap items-end gap-3">
          <label className="min-w-48 flex-1 text-sm font-medium text-slate-700">Tìm dịch vụ<input className={inputClass} value={query} onChange={e => setQuery(e.target.value)} /></label>
          <label className="text-sm font-medium text-slate-700">Trạng thái<select className={inputClass} value={filter} onChange={e => setFilter(e.target.value)}><option value="">Tất cả</option>{Object.entries(labels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}</select></label>
          <label className="text-sm font-medium text-slate-700">Danh mục<select className={inputClass} value={categoryFilter} onChange={e => setCategoryFilter(e.target.value)}><option value="">Tất cả</option>{categories.map(c => <option key={c.id} value={c.id}>{c.name}{!c.isActive && " · Ngừng sử dụng"}</option>)}</select></label>
          <label className="text-sm font-medium text-slate-700">Sắp xếp<select className={inputClass} value={sort} onChange={e => setSort(e.target.value)}><option value="updated">Cập nhật gần nhất</option><option value="name">Tên A–Z</option></select></label>
          <button className={button} disabled={busy} onClick={() => { const refresh = () => { closeEditor(); setCategoryOpen(false); setReload(v => v + 1); }; if (editing || categoryOpen) setConfirmation({ text: "Bỏ thay đổi chưa lưu và tải lại?", run: refresh }); else refresh(); }}>Làm mới</button>
        </div>
      </section>
      <div className={`grid items-start gap-4 ${(editing || preview) ? "xl:grid-cols-[minmax(0,1.75fr)_minmax(0,1fr)]" : ""}`}>
      <section className={`${card} min-w-0`}>
        <h2 className="text-lg font-bold text-slate-900">Danh sách dịch vụ</h2>
        <div className="mt-4 divide-y divide-slate-200 border-y border-slate-200">
          {visible.length === 0 ? <p className="py-10 text-center text-sm text-slate-500">Không có dịch vụ phù hợp.</p> : <>{servicePage.items.map(service => <article key={service.id} className={`px-3 py-3.5 ${preview?.id === service.id ? "bg-blue-50" : ""}`}>
            <div className="flex flex-wrap justify-between gap-3"><div><h2 className="text-base font-semibold text-slate-900">{service.name}</h2><p className="mt-1 flex flex-wrap items-center gap-2 text-sm text-slate-600">{categoryName(service.categoryId)} <span className="rounded-full bg-slate-100 px-2 py-1 text-xs font-semibold text-slate-700">{labels[service.publishStatus]}</span></p><p className="mt-1 text-sm text-slate-600">{money(service.priceFrom)}{service.priceTo !== null ? ` – ${money(service.priceTo)}` : ""}{service.priceNote ? ` / ${service.priceNote}` : ""}</p></div>
              <button className={button} disabled={busy} onClick={() => openService(service)}>Xem chi tiết</button></div>
            {service.rejectReason && <p className="mt-2 text-sm text-red-700">Lý do từ chối: {service.rejectReason}</p>}
            {service.publishStatus === "AwaitingSponsor" && <p className="mt-2 text-sm text-amber-700">{admin
              ? "Chủ trọ giới thiệu trạm chưa xác nhận dịch vụ này. Bạn vẫn có thể duyệt nếu chủ trọ không phản hồi."
              : "Đang chờ chủ trọ đã giới thiệu trạm của bạn xác nhận, sau đó quản trị viên mới duyệt."}</p>}
            {service.sponsorConfirmedAt && <p className="mt-2 text-sm text-emerald-700">Chủ trọ giới thiệu đã xác nhận lúc {new Date(service.sponsorConfirmedAt).toLocaleString("vi-VN")}.</p>}
            <div className="mt-3 flex flex-wrap gap-2">
              {!admin && <>
                <button className={button} disabled={busy || !canEdit || editing || service.publishStatus === "Pending" || service.publishStatus === "AwaitingSponsor"} onClick={() => startEdit(service)}>Chỉnh sửa</button>
                {(service.publishStatus === "Draft" || service.publishStatus === "Rejected") && <button className={primary} disabled={busy || !canEdit || editing || profile?.status !== "Approved"} onClick={() => setConfirmation({ text: `Gửi duyệt dịch vụ ${service.name}?`, run: () => { void execute(() => api.submit(service.id), "Đã gửi dịch vụ để xét duyệt."); } })}>Gửi duyệt</button>}
                {service.publishStatus === "Unpublished" && <button className={primary} disabled={busy || profile?.status !== "Approved" || editing} onClick={() => setConfirmation({ text: `Công khai dịch vụ ${service.name}?`, run: () => { void execute(() => api.publish(service.id, true), "Dịch vụ đã được công khai."); } })}>Công khai</button>}
                {service.publishStatus === "Published" && <button className={button} disabled={busy || editing} onClick={() => setConfirmation({ text: `Ẩn dịch vụ ${service.name} khỏi danh sách công khai?`, run: () => { void execute(() => api.publish(service.id, false), "Đã ẩn dịch vụ."); } })}>Ẩn dịch vụ</button>}
              </>}
              {admin && (service.publishStatus === "Pending" || service.publishStatus === "AwaitingSponsor") && <><button className={primary} disabled={busy} onClick={() => setConfirmation({ text: `Duyệt dịch vụ ${service.name}? Sau khi duyệt, dịch vụ ở trạng thái "Đã duyệt · Đang ẩn" cho đến khi trạm tự bấm Công khai.`, run: () => { void execute(() => api.review(service.id, true, null), "Đã duyệt dịch vụ; trạm có thể công khai."); } })}>Duyệt dịch vụ</button>
                <button className={button} disabled={busy} onClick={() => { setRejectId(service.id); setReason(""); }}>Từ chối</button></>}
            </div>
            {rejectId === service.id && <form className="mt-3" onSubmit={e => { e.preventDefault(); void execute(() => api.review(service.id, false, reason.trim()), "Đã từ chối và thông báo cho trạm dịch vụ."); }}><label className="text-sm">Lý do từ chối<textarea required maxLength={300} className={inputClass} value={reason} onChange={e => setReason(e.target.value)} /></label><div className="mt-2 flex gap-2"><button className={primary} disabled={busy || !reason.trim()}>Xác nhận từ chối</button><button type="button" className={button} disabled={busy} onClick={() => setRejectId(null)}>Hủy</button></div></form>}
          </article>)}<Pagination state={servicePage} unit="dịch vụ" /></>}
        </div>
      </section>
      {(preview || editing) && <section id="service-panel" tabIndex={-1} className={`${card} min-w-0`} aria-label="Chi tiết dịch vụ"><h2 className="text-lg font-bold text-slate-900">{editing ? selected ? "Chỉnh sửa dịch vụ" : "Tạo dịch vụ mới" : preview?.name}</h2>
        {editing ? <form onSubmit={save} className="mt-4 space-y-4"><fieldset disabled={busy} className="space-y-4">
          <p className="text-sm text-slate-600">Chỉ dịch vụ và trạm đã duyệt, thuộc danh mục đang hoạt động, mới hiển thị với cư dân. Khi bạn sửa dịch vụ đã duyệt, dịch vụ sẽ ẩn để xét duyệt lại.</p>
          <label className="block text-sm">Tên dịch vụ *<input required maxLength={150} className={inputClass} value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} /></label>
          <label className="block text-sm">Danh mục *<select required className={inputClass} value={form.categoryId} onChange={e => setForm({ ...form, categoryId: e.target.value })}><option value="">Chọn danh mục</option>{categories.filter(c => c.isActive).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}{form.categoryId && !categories.some(c => c.id === form.categoryId && c.isActive) && <option value={form.categoryId} disabled>Danh mục đã ngừng sử dụng — hãy chọn lại</option>}</select></label>
          <label className="block text-sm">Mô tả<textarea maxLength={2000} className={inputClass} value={form.description} onChange={e => setForm({ ...form, description: e.target.value })} /></label>
          <div className="grid gap-4 sm:grid-cols-2">{([['priceFrom', 'Giá từ (đ)'], ['priceTo', 'Giá đến (đ)']] as const).map(([key, label]) => <label key={key} className="text-sm">{label}<input type="number" min="0" step="0.01" className={inputClass} value={form[key]} onChange={e => setForm({ ...form, [key]: e.target.value })} /></label>)}</div>
          <ServiceLocationPicker key={selected?.id ?? "new-service"} value={{ address: locationLabel, latitude: form.latitude, longitude: form.longitude }} useStation={useStation} station={stationPoint}
            onChange={value => { setLocationLabel(value.address); setForm(current => ({ ...current, latitude: value.latitude, longitude: value.longitude })); setField(undefined); }}
            onModeChange={value => { setUseStation(value); setLocationLabel(""); setForm(current => ({ ...current, latitude: "", longitude: "" })); setField(undefined); }}
            search={addressApi.addresses} disabled={busy} invalid={field === "latitude" || field === "longitude"} />
          {([['priceNote', 'Ghi chú giá', 80], ['openingHours', 'Giờ hoạt động', 80], ['imageUrl', 'Đường dẫn ảnh (http/https)', 500]] as const).map(([key, label, max]) => <label key={key} className="block text-sm">{label}<input type={key === 'imageUrl' ? 'url' : 'text'} maxLength={max} className={inputClass} value={form[key]} onChange={e => setForm({ ...form, [key]: e.target.value })} /></label>)}
          <div className="flex gap-2"><button className={primary}>Lưu {selected ? "thay đổi" : "bản nháp"}</button><button type="button" className={button} onClick={closeEditor}>Hủy chỉnh sửa</button></div>
        </fieldset></form> : preview && <><dl className="mt-4 grid gap-3 text-sm sm:grid-cols-2">{[["Trạng thái", labels[preview.publishStatus]], ["Danh mục", categoryName(preview.categoryId)], ["Mô tả", preview.description ?? "Chưa có"], ["Giá", `${money(preview.priceFrom)} – ${money(preview.priceTo)}`], ["Ghi chú giá", preview.priceNote ?? "Chưa có"], ["Giờ hoạt động", preview.openingHours ?? "Chưa có"], ["Xét duyệt gần nhất", preview.reviewedAt ? new Date(preview.reviewedAt).toLocaleString("vi-VN") : "Chưa duyệt"]].map(([label, value]) => <div key={label}><dt className="text-slate-500">{label}</dt><dd className="mt-1 whitespace-pre-wrap break-words">{value}</dd></div>)}</dl>
          <div className="mt-4"><ServiceLocationPicker value={{ address: "", latitude: preview.latitude?.toString() ?? "", longitude: preview.longitude?.toString() ?? "" }} useStation={preview.latitude === null && preview.longitude === null}
            station={stationPoint} onChange={() => {}} onModeChange={() => {}} search={addressApi.addresses} readOnly /></div>
          {preview.imageUrl && <a href={preview.imageUrl} target="_blank" rel="noreferrer" className="mt-4 inline-block underline">Xem ảnh dịch vụ</a>}<div className="mt-4"><button className={button} onClick={closeEditor}>Đóng chi tiết</button></div></>}
      </section>}
      </div>
      {admin && <section id="service-categories" className={card}><div className="flex flex-wrap items-center justify-between gap-3"><div><h2 className="text-base font-semibold text-slate-900">Danh mục dịch vụ</h2><p className="mt-1 text-sm text-slate-600">Mã danh mục là duy nhất. Danh mục đang được dùng chỉ có thể ngừng sử dụng để giữ lịch sử.</p></div><button className={primary} disabled={busy || categoryOpen} onClick={() => editCategory(null)}>Thêm danh mục</button></div>
        <div className="mt-4 space-y-2">{categories.map(c => <article key={c.id} className="flex flex-wrap items-center justify-between gap-2 rounded-lg border p-3"><div><h3 className="font-semibold">{c.name}</h3><p className="text-sm text-slate-600">{c.code} · {c.isActive ? "Đang hoạt động" : "Ngừng sử dụng"} · Thứ tự {c.sortOrder}</p></div><div className="flex gap-2"><button className={button} disabled={busy || categoryOpen} onClick={() => editCategory(c)}>Sửa danh mục</button><button className={button} disabled={busy} onClick={() => setConfirmation({ text: `Xóa danh mục ${c.name}? Chỉ xóa được khi chưa có dịch vụ sử dụng.`, run: () => { void execute(() => api.deleteCategory(c.id), "Đã xóa danh mục chưa sử dụng."); } })}>Xóa danh mục</button></div></article>)}</div>
        {categoryOpen && <form onSubmit={categorySave} className="mt-5 space-y-3"><h3 className="font-semibold">{categoryId ? "Chỉnh sửa danh mục" : "Danh mục mới"}</h3><fieldset disabled={busy} className="space-y-3">{([['code', 'Mã danh mục *', 40], ['name', 'Tên danh mục *', 80], ['icon', 'Biểu tượng', 80]] as const).map(([key, label, max]) => <label key={key} className="block text-sm">{label}<input required={key !== 'icon'} maxLength={max} className={inputClass} value={categoryForm[key]} onChange={e => setCategoryForm({ ...categoryForm, [key]: e.target.value })} /></label>)}
          <label className="block text-sm">Thứ tự<input type="number" min="0" max="2147483647" step="1" required className={inputClass} value={categoryForm.sortOrder} onChange={e => setCategoryForm({ ...categoryForm, sortOrder: e.target.value })} /></label>
          <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={categoryForm.isActive} onChange={e => setCategoryForm({ ...categoryForm, isActive: e.target.checked })} />Đang hoạt động</label>
          <div className="flex gap-2"><button className={primary}>Lưu danh mục</button><button type="button" className={button} onClick={() => setCategoryOpen(false)}>Hủy</button></div></fieldset></form>}
      </section>}
      {!admin && <section className={card}><h2 className="text-base font-semibold text-slate-900">Thông báo dịch vụ</h2>{noticeError && <p className="mt-2 text-amber-800">{noticeError}</p>}{notices.length === 0 ? <p className="mt-2 text-sm text-slate-600">Chưa có thông báo.</p> : <ul className="mt-3 space-y-3">{notices.slice(0, 10).map(n => <li key={n.id} className="rounded-lg bg-slate-50 p-3"><p className="font-semibold">{n.title}</p><p className="mt-1 text-sm">{n.content}</p></li>)}</ul>}</section>}
    </>}
  </div>;
}

