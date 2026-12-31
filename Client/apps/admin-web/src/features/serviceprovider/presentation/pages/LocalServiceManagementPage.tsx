import { WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { useEffect, useMemo, useRef, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../../../auth";
import { createLocalServiceApi } from "../../data/localServiceApi";
import { createBusinessProfileApi } from "../../data/businessProfileApi";
import { ServiceLocationPicker, serviceLocationPayload } from "../widgets/ServiceLocationPicker";
import { LocalServiceError, type LocalService, type ListingStatus, type ServiceCategory, type ServiceNotice } from "../../domain/localService";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { formatVnd } from "../../../minihouse";
import { AnnouncementBar } from "../../../../shared/ui/AnnouncementBar";
import { ServicePhotoPicker } from "../widgets/ServicePhotoPicker";
import { ServicePhotos } from "../widgets/ServicePhotos";
import { ProviderSteps } from "../widgets/ProviderSteps";
import { ServiceProviderSummary } from "../widgets/ServiceProviderSummary";
import type { BusinessProfile } from "../../domain/businessProfile";
import { t } from "../../../../shared/i18n/language";

const labels: Record<ListingStatus, string> = { Draft: t("Bản nháp"), AwaitingSponsor: t("Chờ duyệt"), Pending: t("Chờ duyệt"), Published: t("Đang công khai"), Unpublished: t("Đã duyệt · Đang ẩn"), Rejected: t("Bị từ chối") };
const blank = { categoryIds: [] as string[], name: "", description: "", priceFrom: "", priceTo: "", priceNote: "", openingHours: "", imageUrl: "", latitude: "", longitude: "" };
const blankCategory = { code: "", name: "", icon: "", sortOrder: "0", isActive: true };
const button = "rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50";
const primary = "rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50";
const inputClass = "mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100 disabled:bg-slate-100";
const card = "rounded-2xl border border-slate-200 bg-white p-5";
const money = (value: number | null) => value === null ? t("Chưa ghi giá") : formatVnd(value);

export function LocalServiceManagementPage() {
  const { status, user, authFetch } = useAuth();
  const api = useMemo(() => createLocalServiceApi(authFetch), [authFetch]);
  const addressApi = useMemo(() => createBusinessProfileApi(authFetch), [authFetch]);
  const admin = user?.role === "ADMIN";
  const [list, setList] = useState<LocalService[]>([]);
  const [categories, setCategories] = useState<ServiceCategory[]>([]);
  const [profile, setProfile] = useState<{ status: string; latitude: number | null; longitude: number | null } | null>(null);
  /** Administrators only: the shops behind the services, to check that a service matches its shop. */
  const [providers, setProviders] = useState<BusinessProfile[]>([]);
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
  const [editing, setEditing] = useState(false);
  const [form, setForm] = useState(blank);
  const [photoIds, setPhotoIds] = useState<string[]>([]);
  /** False until the photos of the service being edited have loaded: saving then keeps them as they are. */
  const [photosReady, setPhotosReady] = useState(true);
  const [photoBusy, setPhotoBusy] = useState(false);
  const editorRef = useRef<HTMLElement>(null);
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
      .catch(e => { if (!controller.signal.aborted) { setError(e instanceof Error ? e.message : t("Không tải được dữ liệu.")); setLoadFailed(true); } })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    if (admin) {
      addressApi.management(controller.signal).then(value => { if (!controller.signal.aborted) setProviders(value); })
        .catch(() => { if (!controller.signal.aborted) setError(t("Chưa tải được thông tin cơ sở của các dịch vụ. Bấm Làm mới để thử lại.")); });
    } else {
      setNoticeError("");
      api.notices(controller.signal).then(value => { if (!controller.signal.aborted) setNotices(value); })
        .catch(() => { if (!controller.signal.aborted) setNoticeError(t("Chưa tải được thông báo. Bấm Làm mới để thử lại.")); });
    }
    return () => controller.abort();
  }, [api, addressApi, status, user?.id, user?.role, admin, reload]);

  // The form opens beside the list (above it on small screens); bring it into view for a user who has scrolled down.
  useEffect(() => { if (editing) editorRef.current?.scrollIntoView({ behavior: "smooth", block: "start" }); }, [editing, selected?.id]);
  useEffect(() => {
    if (!editing || !selected) return;
    const controller = new AbortController();
    api.photosOf(selected.id, controller.signal).then(ids => { if (!controller.signal.aborted) { setPhotoIds(ids); setPhotosReady(true); } })
      .catch(() => { if (!controller.signal.aborted) setError(t("Chưa tải được ảnh của dịch vụ. Bạn vẫn có thể sửa nội dung, ảnh cũ được giữ nguyên.")); });
    return () => controller.abort();
  }, [api, editing, selected]);
  useEffect(() => {
    if (!selected || editing) return;
    const onKey = (event: KeyboardEvent) => { if (event.key === "Escape") setSelected(null); };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [selected, editing]);

  function closeEditor() { setSelected(null); setEditing(false); setForm(blank); setUseStation(true); setLocationLabel(""); }
  function openService(service: LocalService) {
    if (editing) { setConfirmation({ text: t("Bỏ các thay đổi chưa lưu?"), run: () => { closeEditor(); setSelected(service); } }); return; }
    setSelected(service); setEditing(false); setError(""); setField(undefined);
  }
  function startEdit(service: LocalService | null) {
    setSelected(service); setEditing(true); setField(undefined); setError(""); setPhotoIds([]); setPhotosReady(!service);
    setUseStation(!service || (service.latitude === null && service.longitude === null)); setLocationLabel(service?.address ?? "");
    setForm(service ? { categoryIds: service.categoryIds, name: service.name, description: service.description ?? "",
      priceFrom: service.priceFrom?.toString() ?? "", priceTo: service.priceTo?.toString() ?? "", priceNote: service.priceNote ?? "",
      openingHours: service.openingHours ?? "", imageUrl: service.imageUrl ?? "", latitude: service.latitude?.toString() ?? "", longitude: service.longitude?.toString() ?? "" }
      : blank);
  }
  async function execute(work: () => Promise<unknown>, success: string, close = true) {
    if (busy) return;
    setBusy(true); setError(""); setField(undefined); setMessage("");
    try { await work(); setMessage(success); if (close) { closeEditor(); setCategoryOpen(false); setRejectId(null); } setReload(value => value + 1); }
    catch (e) { setError(e instanceof Error ? e.message : t("Không thể lưu.")); if (e instanceof LocalServiceError) setField(e.field); }
    finally { setBusy(false); }
  }
  function save(event: FormEvent) {
    event.preventDefault();
    if (form.categoryIds.length === 0) { setError(t("Chọn ít nhất một danh mục.")); setField("categoryId"); return; }
    const number = (text: string) => text.trim() === "" ? null : Number(text);
    if (photoBusy) { setError(t("Ảnh đang được tải lên, vui lòng chờ một chút rồi lưu.")); return; }
    const numbers = { priceFrom: number(form.priceFrom), priceTo: number(form.priceTo) };
    if (Object.values(numbers).some(value => value !== null && !Number.isFinite(value))) { setError(t("Giá phải là số hợp lệ.")); return; }
    if (numbers.priceFrom !== null && numbers.priceTo !== null && numbers.priceTo < numbers.priceFrom) { setError(t("Giá tối đa phải lớn hơn hoặc bằng giá tối thiểu.")); setField("priceTo"); return; }
    let location;
    try { location = serviceLocationPayload({ address: locationLabel, latitude: form.latitude, longitude: form.longitude }, useStation && !!stationPoint); }
    catch (e) { if (e instanceof LocalServiceError) { setError(e.message); setField(e.field); } return; }
    const data = { ...form, ...numbers, ...location, description: form.description.trim() || null, priceNote: form.priceNote.trim() || null,
      openingHours: form.openingHours.trim() || null, imageUrl: form.imageUrl.trim() || null, ...(photosReady ? { photoIds } : {}) };
    void execute(() => selected ? api.update(selected.id, data) : api.create(data), t("Đã lưu dịch vụ. Nội dung đã duyệt nếu thay đổi sẽ được xét duyệt lại."));
  }
  function categorySave(event: FormEvent) {
    event.preventDefault();
    const sortOrder = Number(categoryForm.sortOrder);
    if (!Number.isInteger(sortOrder) || sortOrder < 0 || sortOrder > 2147483647) { setError(t("Thứ tự danh mục phải là số nguyên không âm hợp lệ.")); return; }
    void execute(() => api.saveCategory(categoryId, { ...categoryForm, icon: categoryForm.icon.trim() || null, sortOrder }), t("Đã lưu danh mục."));
  }
  function editCategory(category: ServiceCategory | null) {
    setCategoryId(category?.id ?? null); setCategoryOpen(true); setError("");
    setCategoryForm(category ? { code: category.code, name: category.name, icon: category.icon ?? "", sortOrder: category.sortOrder.toString(), isActive: category.isActive } : blankCategory);
  }
  const visible = list.filter(s => (!filter || s.publishStatus === filter) && (!categoryFilter || s.categoryIds.includes(categoryFilter))
    && `${s.name} ${s.description ?? ""}`.toLocaleLowerCase("vi").includes(query.toLocaleLowerCase("vi")))
    .sort((a, b) => sort === "name" ? a.name.localeCompare(b.name, "vi") : b.updatedAt.localeCompare(a.updatedAt));
  const categoryNames = (service: LocalService) => service.categoryIds.map(id => categories.find(c => c.id === id)?.name ?? t("Danh mục đã ngừng sử dụng")).join(", ");
  /** Active categories, plus the retired ones the service still has so that the provider can untick them. */
  const choices = [...categories.filter(c => c.isActive).map(c => ({ id: c.id, name: c.name })),
    ...form.categoryIds.filter(id => !categories.some(c => c.id === id && c.isActive)).map(id => ({ id, name: t("Danh mục đã ngừng sử dụng, hãy bỏ chọn") }))];
  const servicePage = usePagination(visible, 10);
  // Paused by the provider itself or suspended by an administrator: services cannot be changed until it is active again.
  const suspended = profile?.status === "Suspended" || profile?.status === "Inactive";
  const canEdit = !admin && !!profile && !suspended;
  const canCreate = canEdit && profile?.status === "Approved";
  const providerOf = (service: LocalService) => providers.find(item => item.id === service.providerId);
  /** Location an older profile still stores; the administrator sees the one of the provider behind the opened service. */
  const holder = admin ? (selected ? providerOf(selected) : undefined) : profile;
  const stationPoint = holder?.latitude != null && holder.longitude != null ? { latitude: holder.latitude, longitude: holder.longitude } : null;

  // The portal guards the route and only gives it to admins and service providers.
  if (status !== "authenticated" || (!admin && user?.role !== "PROVIDER")) return null;

  return <div className="space-y-6">
    <AnnouncementBar kind="error" message={error} onClose={() => setError("")} />
    <AnnouncementBar kind="success" message={message} onClose={() => setMessage("")} />
    <WorkspaceHeading title={admin ? t("Dịch vụ địa phương") : t("Dịch vụ của nhà cung cấp")} description={admin ? t("Duyệt dịch vụ do các nhà cung cấp đăng và quản lý danh mục hiển thị cho cư dân.") : t("Theo dõi danh mục, giá và trạng thái hiển thị của các dịch vụ tại cơ sở.")}
      actions={!admin && <button className={primary} title={canCreate ? undefined : t("Hồ sơ tài khoản phải được duyệt trước khi tạo dịch vụ")} disabled={busy || !canCreate || editing} onClick={() => startEdit(null)}>{t("Tạo dịch vụ")}</button>} />
    {confirmation && <section role="alertdialog" aria-modal="true" aria-labelledby="confirm-title" className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4"><div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-xl"><h2 id="confirm-title" className="text-lg font-bold">{t("Xác nhận thao tác")}</h2><p className="mt-3">{confirmation.text}</p><div className="mt-5 flex gap-3"><button autoFocus className={primary} onClick={() => { const action = confirmation.run; setConfirmation(null); action(); }}>{t("Xác nhận")}</button><button className={button} onClick={() => setConfirmation(null)}>{t("Hủy")}</button></div></div></section>}
    {loading ? <div className="space-y-3">{[1, 2, 3].map(i => <div key={i} className="h-24 animate-pulse rounded-2xl bg-slate-100" />)}</div> : loadFailed ? <button className={button} onClick={() => setReload(v => v + 1)}>{t("Thử tải lại")}</button> : <>
      {!admin && <ProviderSteps profileStatus={profile?.status ?? null} services={list} />}
      {!admin && (!profile || profile.status !== "Approved") && <section className={card}>
        {!profile ? <p className="mt-2 text-sm">{t("Bạn cần")} <Link to="/provider-profile" className="font-semibold text-blue-700 hover:underline">{t("tạo hồ sơ nhà cung cấp dịch vụ")}</Link> {t("trước.")}</p>
          : suspended ? <p className="mt-2 text-sm text-rose-700">{t("Cơ sở đã ngừng hoạt động. Bạn có thể xem lịch sử và ẩn dịch vụ đang công khai.")}</p>
          : profile.status !== "Approved" && <p className="mt-2 text-sm text-amber-700">{t("Hồ sơ tài khoản chưa được duyệt. Khi quản trị viên duyệt xong, bạn mới tạo, gửi duyệt và công khai được dịch vụ.")}</p>}
      </section>}
      <div className="flex flex-wrap gap-2" aria-label={t("Lọc nhanh dịch vụ")}>
        {([["",admin ? t("Tất cả dịch vụ") : t("Dịch vụ của nhà cung cấp")],["Pending",t("Chờ duyệt")],["Published",t("Đang công khai")]] as const).map(([value,label]) => <button key={value} type="button" aria-pressed={filter === value} onClick={() => setFilter(value)}
          className={`rounded-lg px-3.5 py-2.5 text-sm font-semibold ${filter === value ? "bg-blue-100 text-blue-800" : "text-slate-600 hover:bg-slate-100"}`}>{label}</button>)}
        {admin && <a href="#service-categories" className="rounded-lg px-3.5 py-2.5 text-sm font-semibold text-blue-700 hover:bg-blue-50">{t("Danh mục")}</a>}
      </div>
      <section aria-label={t("Lọc dịch vụ")}>
        <div className="flex flex-wrap items-end gap-3">
          <label className="min-w-48 flex-1 text-sm font-medium text-slate-700">{t("Tìm dịch vụ")}<input className={inputClass} value={query} onChange={e => setQuery(e.target.value)} /></label>
          <label className="text-sm font-medium text-slate-700">{t("Trạng thái")}<select className={inputClass} value={filter} onChange={e => setFilter(e.target.value)}><option value="">{t("Tất cả")}</option>{Object.entries(labels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}</select></label>
          <label className="text-sm font-medium text-slate-700">{t("Danh mục")}<select className={inputClass} value={categoryFilter} onChange={e => setCategoryFilter(e.target.value)}><option value="">{t("Tất cả")}</option>{categories.map(c => <option key={c.id} value={c.id}>{c.name}{!c.isActive && t(" · Ngừng sử dụng")}</option>)}</select></label>
          <label className="text-sm font-medium text-slate-700">{t("Sắp xếp")}<select className={inputClass} value={sort} onChange={e => setSort(e.target.value)}><option value="updated">{t("Cập nhật gần nhất")}</option><option value="name">{t("Tên A–Z")}</option></select></label>
          <button className={button} disabled={busy} onClick={() => { const refresh = () => { closeEditor(); setCategoryOpen(false); setReload(v => v + 1); }; if (editing || categoryOpen) setConfirmation({ text: t("Bỏ thay đổi chưa lưu và tải lại?"), run: refresh }); else refresh(); }}>{t("Làm mới")}</button>
        </div>
      </section>
      <div className={`grid items-start gap-4 ${editing ? "xl:grid-cols-[minmax(0,1.75fr)_minmax(0,1fr)]" : ""}`}>
      <section className={`${card} min-w-0`}>
        <h2 className="text-lg font-bold text-slate-900">{t("Danh sách dịch vụ")}</h2>
        <div className="mt-4 divide-y divide-slate-200 border-y border-slate-200">
          {visible.length === 0 ? <p className="py-10 text-center text-sm text-slate-500">{t("Không có dịch vụ phù hợp.")}</p> : <>{servicePage.items.map(service => <article key={service.id} className={`px-3 py-3.5 ${selected?.id === service.id ? "bg-blue-50" : ""}`}>
            <div className="flex flex-wrap justify-between gap-3"><div><h2 className="text-base font-semibold text-slate-900">{service.name}</h2>{providerOf(service) && <p className="mt-0.5 text-sm font-medium text-slate-700">{t("Nhà cung cấp: {0}", providerOf(service)!.businessName)}</p>}<p className="mt-1 flex flex-wrap items-center gap-2 text-sm text-slate-600">{categoryNames(service)} <span className="rounded-full bg-slate-100 px-2 py-1 text-xs font-semibold text-slate-700">{labels[service.publishStatus]}</span></p><p className="mt-1 text-sm text-slate-600">{money(service.priceFrom)}{service.priceTo !== null ? ` – ${money(service.priceTo)}` : ""}{service.priceNote ? ` / ${service.priceNote}` : ""}</p></div>
              <button className={button} disabled={busy} onClick={() => openService(service)}>{t("Xem chi tiết")}</button></div>
            {service.rejectReason && <p className="mt-2 text-sm text-red-700">{t("Lý do từ chối:")} {service.rejectReason}</p>}
            <div className="mt-3 flex flex-wrap gap-2">
              {!admin && <>
                <button className={button} disabled={busy || !canEdit || editing || service.publishStatus === "Pending" || service.publishStatus === "AwaitingSponsor"} onClick={() => startEdit(service)}>{t("Chỉnh sửa")}</button>
                {(service.publishStatus === "Draft" || service.publishStatus === "Rejected") && <button className={primary} title={profile?.status !== "Approved" ? t("Hồ sơ nhà cung cấp cần được quản trị viên duyệt trước khi gửi duyệt dịch vụ") : undefined} disabled={busy || !canEdit || editing || profile?.status !== "Approved"} onClick={() => setConfirmation({ text: t("Gửi duyệt dịch vụ {0}?", service.name), run: () => { void execute(() => api.submit(service.id), t("Đã gửi dịch vụ để xét duyệt.")); } })}>{t("Gửi duyệt")}</button>}
                {service.publishStatus === "Unpublished" && <button className={primary} disabled={busy || profile?.status !== "Approved" || editing} onClick={() => setConfirmation({ text: t("Công khai dịch vụ {0}?", service.name), run: () => { void execute(() => api.publish(service.id, true), t("Dịch vụ đã được công khai.")); } })}>{t("Công khai")}</button>}
                {service.publishStatus === "Published" && <button className={button} disabled={busy || editing} onClick={() => setConfirmation({ text: t("Ẩn dịch vụ {0} khỏi danh sách công khai?", service.name), run: () => { void execute(() => api.publish(service.id, false), t("Đã ẩn dịch vụ.")); } })}>{t("Ẩn dịch vụ")}</button>}
              </>}
              {admin && (service.publishStatus === "Pending" || service.publishStatus === "AwaitingSponsor") && <><button className={primary} disabled={busy} onClick={() => setConfirmation({ text: t("Duyệt dịch vụ {0}? Sau khi duyệt, dịch vụ ở trạng thái \"Đã duyệt · Đang ẩn\" cho đến khi nhà cung cấp tự bấm Công khai.", service.name), run: () => { void execute(() => api.review(service.id, true, null), t("Đã duyệt dịch vụ; nhà cung cấp có thể công khai.")); } })}>{t("Duyệt dịch vụ")}</button>
                <button className={button} disabled={busy} onClick={() => { setRejectId(service.id); setReason(""); }}>{t("Từ chối")}</button></>}
            </div>
            {rejectId === service.id && <form className="mt-3" onSubmit={e => { e.preventDefault(); void execute(() => api.review(service.id, false, reason.trim()), t("Đã từ chối và thông báo cho nhà cung cấp dịch vụ.")); }}><label className="text-sm">{t("Lý do từ chối")}<textarea required maxLength={300} className={inputClass} value={reason} onChange={e => setReason(e.target.value)} /></label><div className="mt-2 flex gap-2"><button className={primary} disabled={busy || !reason.trim()}>{t("Xác nhận từ chối")}</button><button type="button" className={button} disabled={busy} onClick={() => setRejectId(null)}>{t("Hủy")}</button></div></form>}
          </article>)}<Pagination state={servicePage} unit={t("dịch vụ")} /></>}
        </div>
      </section>
      {editing && <section ref={editorRef} className={`${card} min-w-0 scroll-mt-32`} aria-label={selected ? t("Chỉnh sửa dịch vụ") : t("Tạo dịch vụ mới")}><h2 className="text-lg font-bold text-slate-900">{selected ? t("Chỉnh sửa dịch vụ") : t("Tạo dịch vụ mới")}</h2>
        <form onSubmit={save} className="mt-4 space-y-4"><fieldset disabled={busy} className="space-y-4">
          <p className="text-sm text-slate-600">{t("Chỉ dịch vụ và nhà cung cấp đã duyệt, thuộc danh mục đang hoạt động, mới hiển thị với cư dân. Khi bạn sửa dịch vụ đã duyệt, dịch vụ sẽ ẩn để xét duyệt lại.")}</p>
          <label className="block text-sm">{t("Tên dịch vụ *")}<input required maxLength={150} className={inputClass} value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} /></label>
          <fieldset><legend className="text-sm">{t("Danh mục * (tích được nhiều mục)")}</legend>
            <div className={`mt-2 grid gap-2 rounded-xl border p-3 sm:grid-cols-2 ${field === "categoryId" ? "border-rose-500" : "border-slate-200"}`}>
              {choices.map(choice => <label key={choice.id} className="flex cursor-pointer items-center gap-2 text-sm"><input type="checkbox" className="h-4 w-4" checked={form.categoryIds.includes(choice.id)}
                onChange={e => setForm({ ...form, categoryIds: e.target.checked ? [...form.categoryIds, choice.id] : form.categoryIds.filter(id => id !== choice.id) })} />{choice.name}</label>)}
            </div>
            <p className="mt-1 text-xs text-slate-500">{t("Cư dân lọc theo mục nào bạn đã tích cũng thấy dịch vụ này. Nếu mỗi loại có giá và ảnh khác nhau, bạn nên tạo thành dịch vụ riêng.")}</p></fieldset>
          <label className="block text-sm">{t("Mô tả")}<textarea maxLength={2000} className={inputClass} value={form.description} onChange={e => setForm({ ...form, description: e.target.value })} /></label>
          <div className="grid gap-4 sm:grid-cols-2">{([['priceFrom', t("Giá từ (đ)")], ['priceTo', t("Giá đến (đ)")]] as const).map(([key, label]) => <label key={key} className="text-sm">{label}<input type="number" min="0" step="0.01" aria-invalid={field === key} className={`${inputClass} ${field === key ? "border-rose-500" : ""}`} value={form[key]} onChange={e => setForm({ ...form, [key]: e.target.value })} /></label>)}</div>
          {photosReady ? <ServicePhotoPicker ids={photoIds} onChange={setPhotoIds} upload={api.uploadPhotos} loadUrl={api.photoUrl} onBusy={setPhotoBusy} onError={setError} /> : <p className="text-sm text-slate-500">{t("Đang tải ảnh của dịch vụ…")}</p>}
          <ServiceLocationPicker key={selected?.id ?? "new-service"} value={{ address: locationLabel, latitude: form.latitude, longitude: form.longitude }} useStation={useStation} station={stationPoint}
            onChange={value => { setLocationLabel(value.address); setForm(current => ({ ...current, latitude: value.latitude, longitude: value.longitude })); setField(undefined); }}
            onModeChange={value => { setUseStation(value); setLocationLabel(""); setForm(current => ({ ...current, latitude: "", longitude: "" })); setField(undefined); }}
            search={addressApi.addresses} disabled={busy} invalid={field === "address" || field === "latitude" || field === "longitude"} />
          {([['priceNote', t("Ghi chú giá"), 80], ['openingHours', t("Giờ hoạt động"), 80]] as const).map(([key, label, max]) => <label key={key} className="block text-sm">{label}<input type="text" maxLength={max} className={inputClass} value={form[key]} onChange={e => setForm({ ...form, [key]: e.target.value })} /></label>)}
          <div className="flex gap-2"><button className={primary} disabled={photoBusy}>{t("Lưu")} {selected ? t("thay đổi") : t("bản nháp")}</button><button type="button" className={button} onClick={closeEditor}>{t("Hủy chỉnh sửa")}</button></div>
        </fieldset></form>
      </section>}
      </div>
      {selected && !editing && <div className="fixed inset-0 z-[60] !m-0 flex items-start justify-center overflow-y-auto bg-black/40 p-4 sm:p-8" onClick={event => { if (event.target === event.currentTarget) closeEditor(); }}>
        <section role="dialog" aria-modal="true" aria-label={t("Chi tiết dịch vụ")} className="w-full max-w-3xl rounded-2xl bg-white p-6 shadow-xl">
          <div className="flex items-start justify-between gap-3"><h2 className="text-lg font-bold text-slate-900">{selected.name}</h2><button autoFocus className="text-sm font-semibold text-slate-600 hover:underline" onClick={closeEditor}>{t("Đóng")} ✕</button></div>
          <dl className="mt-4 grid gap-3 text-sm sm:grid-cols-2">{[[t("Trạng thái"), labels[selected.publishStatus]], [t("Danh mục"), categoryNames(selected)], [t("Địa chỉ"), selected.address || providerOf(selected)?.address || t("Theo hồ sơ nhà cung cấp")], [t("Mô tả"), selected.description ?? t("Chưa có")], [t("Giá"), `${money(selected.priceFrom)} – ${money(selected.priceTo)}`], [t("Ghi chú giá"), selected.priceNote ?? t("Chưa có")], [t("Giờ hoạt động"), selected.openingHours ?? t("Chưa có")], [t("Xét duyệt gần nhất"), selected.reviewedAt ? new Date(selected.reviewedAt).toLocaleString("vi-VN") : t("Chưa duyệt")]].map(([label, value]) => <div key={label}><dt className="text-slate-500">{label}</dt><dd className="mt-1 whitespace-pre-wrap break-words">{value}</dd></div>)}</dl>
          <ServicePhotos serviceId={selected.id} api={api} />
          {providerOf(selected) && <ServiceProviderSummary profile={providerOf(selected)!} />}
          <div className="mt-4"><ServiceLocationPicker value={{ address: "", latitude: selected.latitude?.toString() ?? "", longitude: selected.longitude?.toString() ?? "" }} useStation={selected.latitude === null && selected.longitude === null}
            station={stationPoint} onChange={() => {}} onModeChange={() => {}} search={addressApi.addresses} readOnly /></div>
          {selected.imageUrl && <a href={selected.imageUrl} target="_blank" rel="noreferrer" className="mt-4 inline-block underline">{t("Xem ảnh dịch vụ")}</a>}<div className="mt-4"><button className={button} onClick={closeEditor}>{t("Đóng")}</button></div>
        </section>
      </div>}
      {admin && <section id="service-categories" className={card}><div className="flex flex-wrap items-center justify-between gap-3"><div><h2 className="text-base font-semibold text-slate-900">{t("Danh mục dịch vụ")}</h2><p className="mt-1 text-sm text-slate-600">{t("Mã danh mục là duy nhất. Danh mục đang được dùng chỉ có thể ngừng sử dụng để giữ lịch sử.")}</p></div><button className={primary} disabled={busy || categoryOpen} onClick={() => editCategory(null)}>{t("Thêm danh mục")}</button></div>
        <div className="mt-4 space-y-2">{categories.map(c => <article key={c.id} className="flex flex-wrap items-center justify-between gap-2 rounded-lg border p-3"><div><h3 className="font-semibold">{c.name}</h3><p className="text-sm text-slate-600">{c.code} · {c.isActive ? t("Đang hoạt động") : t("Ngừng sử dụng")} {t("· Thứ tự")} {c.sortOrder}</p></div><div className="flex gap-2"><button className={button} disabled={busy || categoryOpen} onClick={() => editCategory(c)}>{t("Sửa danh mục")}</button><button className={button} disabled={busy} onClick={() => setConfirmation({ text: t("Xóa danh mục {0}? Chỉ xóa được khi chưa có dịch vụ sử dụng.", c.name), run: () => { void execute(() => api.deleteCategory(c.id), t("Đã xóa danh mục chưa sử dụng.")); } })}>{t("Xóa danh mục")}</button></div></article>)}</div>
        {categoryOpen && <form onSubmit={categorySave} className="mt-5 space-y-3"><h3 className="font-semibold">{categoryId ? t("Chỉnh sửa danh mục") : t("Danh mục mới")}</h3><fieldset disabled={busy} className="space-y-3">{([['code', t("Mã danh mục *"), 40], ['name', t("Tên danh mục *"), 80], ['icon', t("Biểu tượng"), 80]] as const).map(([key, label, max]) => <label key={key} className="block text-sm">{label}<input required={key !== 'icon'} maxLength={max} className={inputClass} value={categoryForm[key]} onChange={e => setCategoryForm({ ...categoryForm, [key]: e.target.value })} /></label>)}
          <label className="block text-sm">{t("Thứ tự")}<input type="number" min="0" max="2147483647" step="1" required className={inputClass} value={categoryForm.sortOrder} onChange={e => setCategoryForm({ ...categoryForm, sortOrder: e.target.value })} /></label>
          <label className="flex items-center gap-2 text-sm"><input type="checkbox" checked={categoryForm.isActive} onChange={e => setCategoryForm({ ...categoryForm, isActive: e.target.checked })} />{t("Đang hoạt động")}</label>
          <div className="flex gap-2"><button className={primary}>{t("Lưu danh mục")}</button><button type="button" className={button} onClick={() => setCategoryOpen(false)}>{t("Hủy")}</button></div></fieldset></form>}
      </section>}
      {!admin && <section className={card}><h2 className="text-base font-semibold text-slate-900">{t("Thông báo dịch vụ")}</h2>{noticeError && <p className="mt-2 text-amber-800">{noticeError}</p>}{notices.length === 0 ? <p className="mt-2 text-sm text-slate-600">{t("Chưa có thông báo.")}</p> : <ul className="mt-3 space-y-3">{notices.slice(0, 10).map(n => <li key={n.id} className="rounded-lg bg-slate-50 p-3"><p className="font-semibold">{n.title}</p><p className="mt-1 text-sm">{n.content}</p></li>)}</ul>}</section>}
    </>}
  </div>;
}

