import { WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { useEffect, useMemo, useRef, useState, type FormEvent } from "react";
import { useAuth } from "../../../auth";
import { discoveryApi } from "../../data/discoveryApi";
import { DiscoveryMap } from "../widgets/DiscoveryMap";
import { DiscoveryError, type DiscoveryService, type DiscoveryCategory, type NearbySearchParams, type DiscoveryAddress, type DiscoveryLocation } from "../../domain/discovery";
import { ServiceReviewsPanel, serviceReviewApi } from "../../../servicereview";
import { ProviderPhotoGallery, createBusinessProfileApi, createLocalServiceApi } from "../../../serviceprovider";
import { t } from "../../../../shared/i18n/language";

const input = "w-full rounded-xl border border-slate-300 bg-white px-4 py-3 text-sm outline-none focus:border-brand-600 focus:ring-2 focus:ring-brand-600/15 disabled:bg-slate-100";
const button = "rounded-xl border border-slate-300 bg-white px-4 py-3 text-sm font-semibold text-slate-900 transition hover:bg-slate-50 disabled:opacity-50";
const primary = "rounded-xl bg-brand-700 px-5 py-3 text-sm font-semibold text-white transition hover:bg-brand-800 disabled:opacity-50";
const panel = "rounded-2xl border border-slate-200 bg-white p-5 shadow-sm";
const distance = (value: number | null) => value === null ? "" : value < 1000 ? `${Math.round(value)} m` : `${(value / 1000).toFixed(1)} km`;
const money = (value: number) => t("{0} đ", value.toLocaleString("vi-VN"));
const price = (s: DiscoveryService) => s.priceFrom === null && s.priceTo === null ? t("Liên hệ để biết giá")
  : `${s.priceFrom !== null ? money(s.priceFrom) : t("Đến")}${s.priceTo !== null ? ` ${s.priceFrom !== null ? "– " : ""}${money(s.priceTo)}` : t(" trở lên")}${s.priceNote ? ` / ${s.priceNote}` : ""}`;
const phoneLink = (phone: string) => { const value = phone.replace(/[^\d+]/g, ""); return /^\+?\d{8,15}$/.test(value) ? `tel:${value}` : null; };
const imageLink = (url: string | null) => { try { const parsed = new URL(url ?? ""); return ["http:", "https:"].includes(parsed.protocol) ? parsed.href : null; } catch { return null; } };

export function NearbyDiscoveryPage() {
  const { authFetch } = useAuth();
  const api = useMemo(() => discoveryApi(authFetch), [authFetch]);
  const reviewApi = useMemo(() => serviceReviewApi(authFetch), [authFetch]);
  const photoApi = useMemo(() => createBusinessProfileApi(authFetch), [authFetch]);
  const servicePhotoApi = useMemo(() => createLocalServiceApi(authFetch), [authFetch]);
  const [center, setCenter] = useState<DiscoveryLocation | null>(null);
  const [address, setAddress] = useState("");
  const [addresses, setAddresses] = useState<DiscoveryAddress[]>([]);
  const [addressBusy, setAddressBusy] = useState(false);
  const [addressError, setAddressError] = useState("");
  const [addressSearched, setAddressSearched] = useState(false);
  const [radius, setRadius] = useState(1000);
  const [keyword, setKeyword] = useState("");
  const [categoryId, setCategoryId] = useState("");
  const [categories, setCategories] = useState<DiscoveryCategory[]>([]);
  const [categoryError, setCategoryError] = useState("");
  const [categoryReload, setCategoryReload] = useState(0);
  const [query, setQuery] = useState<NearbySearchParams | null>(null);
  const [results, setResults] = useState<DiscoveryService[]>([]);
  const [loading, setLoading] = useState(false);
  const [gpsBusy, setGpsBusy] = useState(false);
  const [locationError, setLocationError] = useState("");
  const [error, setError] = useState("");
  const [selected, setSelected] = useState<DiscoveryService | null>(null);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [detailError, setDetailError] = useState("");
  const [contactMessage, setContactMessage] = useState("");
  const [mobileView, setMobileView] = useState<"list" | "map">("map");
  const detailController = useRef<AbortController | null>(null);
  const addressController = useRef<AbortController | null>(null);
  const mounted = useRef(true);
  const locationVersion = useRef(0);
  const filters = useRef({ radius, keyword, categoryId }); filters.current = { radius, keyword, categoryId };
  useEffect(() => { mounted.current = true; return () => { mounted.current = false; locationVersion.current++; detailController.current?.abort(); addressController.current?.abort(); }; }, []);

  useEffect(() => {
    const controller = new AbortController(); setCategoryError("");
    api.categories(controller.signal).then(value => { if (!controller.signal.aborted) setCategories(value); })
      .catch(() => { if (!controller.signal.aborted) { setCategories([]); setCategoryError(t("Chưa tải được danh mục. Bạn vẫn có thể tìm tất cả dịch vụ.")); } });
    return () => controller.abort();
  }, [api, categoryReload]);

  useEffect(() => {
    detailController.current?.abort(); setSelected(null); setSelectedId(null); setDetailLoading(false); setDetailError("");
    setResults([]); setError("");
    if (!query) { setLoading(false); return; }
    const controller = new AbortController(); setLoading(true);
    api.search(query, controller.signal).then(value => { if (!controller.signal.aborted) setResults(value); })
      .catch(e => { if (!controller.signal.aborted) setError(e instanceof Error ? e.message : t("Không thể tìm dịch vụ.")); })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [api, query]);

  function chooseLocation(point: DiscoveryLocation) {
    locationVersion.current++; setGpsBusy(false); setLocationError("");
    addressController.current?.abort(); setAddressBusy(false); setAddresses([]); setAddressError(""); setAddressSearched(false);
    setCenter(point); setAddress(point.label);
    const latest = filters.current;
    setQuery({ latitude: point.latitude, longitude: point.longitude, radiusMeters: latest.radius, keyword: latest.keyword.trim(), categoryId: latest.categoryId });
  }
  async function findAddress(event: FormEvent) {
    event.preventDefault();
    addressController.current?.abort(); const controller = new AbortController(); addressController.current = controller;
    setAddressError(""); setAddresses([]); setAddressSearched(false);
    if (address.trim().length < 3) { setAddressError(t("Nhập địa chỉ ít nhất 3 ký tự, ví dụ: Xuân Khánh, Cần Thơ.")); return; }
    setAddressBusy(true);
    try { const found = await api.addresses(address.trim(), controller.signal); if (!controller.signal.aborted) { setAddresses(found); setAddressSearched(true); } }
    catch (e) { if (!controller.signal.aborted) setAddressError(e instanceof Error ? e.message : t("Chưa tìm được địa chỉ. Hãy chọn một điểm trên bản đồ.")); }
    finally { if (!controller.signal.aborted) setAddressBusy(false); }
  }
  function currentLocation() {
    setLocationError("");
    if (!navigator.geolocation) { setLocationError(t("Thiết bị chưa hỗ trợ định vị. Hãy tìm địa chỉ hoặc chọn một điểm trên bản đồ.")); return; }
    const version = ++locationVersion.current; setGpsBusy(true);
    navigator.geolocation.getCurrentPosition(position => {
      if (!mounted.current || version !== locationVersion.current) return;
      chooseLocation({ latitude: position.coords.latitude, longitude: position.coords.longitude, label: t("Vị trí hiện tại của bạn") });
    }, () => {
      if (!mounted.current || version !== locationVersion.current) return;
      setGpsBusy(false); setLocationError(t("Chưa lấy được vị trí. Bạn có thể cấp quyền định vị, tìm địa chỉ hoặc chọn điểm trên bản đồ."));
    }, { enableHighAccuracy: false, timeout: 10000, maximumAge: 0 });
  }
  function search(event: FormEvent) {
    event.preventDefault();
    if (!center) { setLocationError(t("Hãy tìm địa chỉ, dùng vị trí của bạn hoặc chọn một điểm trên bản đồ trước.")); return; }
    setQuery({ latitude: center.latitude, longitude: center.longitude, radiusMeters: radius, keyword: keyword.trim(), categoryId });
  }
  function filterCategory(value: string) {
    setCategoryId(value); if (query) setQuery({ ...query, categoryId: value });
  }
  async function openDetails(id: string) {
    detailController.current?.abort(); const controller = new AbortController(); detailController.current = controller;
    setSelectedId(id); setSelected(null); setDetailLoading(true); setDetailError(""); setContactMessage(""); setMobileView("list");
    try { const service = await api.detail(id, controller.signal); if (!controller.signal.aborted) setSelected(service); }
    catch (e) {
      if (!controller.signal.aborted) {
        setDetailError(e instanceof DiscoveryError && e.status === 404 ? t("Dịch vụ đã ẩn hoặc ngừng hoạt động. Hãy làm mới kết quả.") : t("Chưa tải được chi tiết. Hãy thử chọn lại dịch vụ."));
        if (e instanceof DiscoveryError && e.status === 404) { setResults(value => value.filter(s => s.id !== id)); setSelectedId(null); }
      }
    } finally { if (!controller.signal.aborted) setDetailLoading(false); }
  }
  function closeDetails() { detailController.current?.abort(); setSelected(null); setSelectedId(null); setDetailLoading(false); setDetailError(""); }
  // FE-18: calling or copying the number is the contact that lets the resident rate the service later.
  function recordContact(id: string) { void reviewApi.contact(id, "Call").catch(() => undefined); }
  async function copyPhone(phone: string) {
    if (selected) recordContact(selected.id);
    try { await navigator.clipboard.writeText(phone); if (mounted.current) setContactMessage(t("Đã sao chép số điện thoại.")); }
    catch { if (mounted.current) setContactMessage(t("Bạn có thể chọn số điện thoại ở trên để sao chép thủ công.")); }
  }

  return <div className="space-y-5 text-slate-900">
    <WorkspaceHeading title={t("Dịch vụ gần bạn")} description={t("Tìm dịch vụ theo địa chỉ hoặc vị trí hiện tại của bạn.")} />

    <section className={panel} aria-label={t("Chọn khu vực tìm kiếm")}>
      <form onSubmit={findAddress} className="flex flex-wrap items-end gap-3">
        <label className="min-w-[180px] flex-1 text-sm font-semibold">{t("Bạn muốn tìm quanh đâu?")}
          <input className={`${input} mt-2`} maxLength={180} minLength={3} required placeholder={t("Nhập địa chỉ, phường hoặc thành phố…")} value={address}
            onChange={e => { addressController.current?.abort(); setAddressBusy(false); setAddress(e.target.value); setAddresses([]); setAddressSearched(false); setAddressError(""); }} />
        </label>
        <button className={primary} disabled={addressBusy}>{addressBusy ? t("Đang tìm địa điểm…") : t("Tìm địa điểm")}</button>
        <button type="button" className={button} disabled={gpsBusy} onClick={currentLocation}>{gpsBusy ? t("Đang định vị…") : t("◎ Vị trí của tôi")}</button>
      </form>
      <div className="mt-3 flex flex-wrap justify-between gap-2 text-xs text-slate-500"><p>{t("Hoặc bấm một điểm trên bản đồ. Địa chỉ chỉ được tìm khi bạn bấm nút.")}</p><a className="underline" href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">{t("Địa chỉ © OpenStreetMap contributors")}</a></div>
      {addressError && <p role="alert" className="mt-3 rounded-xl bg-amber-50 p-3 text-sm text-amber-900">{addressError}</p>}
      {locationError && <p role="alert" className="mt-3 rounded-xl bg-amber-50 p-3 text-sm text-amber-900">{locationError}</p>}
      {addresses.length > 0 && <ul aria-label={t("Địa điểm tìm được")} className="mt-3 divide-y rounded-xl border border-slate-300">{addresses.map(item => <li key={item.id}><button type="button" onClick={() => chooseLocation(item)} className="w-full px-4 py-3 text-left text-sm hover:bg-slate-50">{item.label}</button></li>)}</ul>}
      {addressSearched && addresses.length === 0 && <p role="status" className="mt-3 text-sm text-slate-600">{t("Chưa thấy địa chỉ này. Thử thêm tên tỉnh/thành phố hoặc chọn điểm trên bản đồ.")}</p>}
      {center && <div className="mt-4 flex items-start gap-2 rounded-xl bg-brand-50 p-3 text-sm"><span className="text-brand-700">●</span><p><span className="text-slate-500">{t("Đang tìm quanh:")} </span><strong>{center.label}</strong></p></div>}
    </section>

    <section className="space-y-4" aria-label={t("Lọc dịch vụ")}>
      <form onSubmit={search} className="flex flex-wrap gap-3">
        <label className="min-w-[180px] flex-1"><span className="sr-only">{t("Từ khóa dịch vụ")}</span><input className={input} value={keyword} maxLength={100} onChange={e => setKeyword(e.target.value)} placeholder={t("Bạn cần giặt ủi, sửa chữa hay dịch vụ gì?")} /></label>
        <label><span className="sr-only">{t("Bán kính")}</span><select className={input} value={radius} onChange={e => { const value = Number(e.target.value); setRadius(value); if (query) setQuery({ ...query, radiusMeters: value }); }}><option value={500}>Trong 500 m</option><option value={1000}>Trong 1 km</option><option value={2000}>Trong 2 km</option><option value={5000}>Trong 5 km</option></select></label>
        <button className={primary} disabled={loading}>{t("Tìm dịch vụ")}</button>
      </form>
      <div className="flex flex-wrap gap-2" aria-label={t("Danh mục dịch vụ")}><button type="button" aria-pressed={!categoryId} onClick={() => filterCategory("")} className={!categoryId ? primary : button}>{t("Tất cả")}</button>{categories.map(c => <button key={c.id} type="button" aria-pressed={categoryId === c.id} onClick={() => filterCategory(c.id)} className={categoryId === c.id ? primary : button}>{c.name}</button>)}</div>
      {categoryError && <p role="alert" className="text-sm text-amber-800">{categoryError} <button className="underline" onClick={() => setCategoryReload(value => value + 1)}>{t("Tải lại")}</button></p>}
    </section>

    <div className="flex gap-2 lg:hidden" aria-label={t("Chế độ xem")}><button className={mobileView === "list" ? primary : button} aria-pressed={mobileView === "list"} onClick={() => setMobileView("list")}>{t("Danh sách")}</button><button className={mobileView === "map" ? primary : button} aria-pressed={mobileView === "map"} onClick={() => setMobileView("map")}>{t("Bản đồ")}</button></div>
    <div className="grid items-start gap-5 lg:grid-cols-[minmax(0,1.4fr)_minmax(280px,0.9fr)]">
      <div className={`min-w-0 space-y-4 lg:order-2 lg:block ${mobileView === "list" ? "block" : "hidden"}`}>
        {(selected || detailLoading || detailError) && <section className={panel} aria-label={t("Chi tiết dịch vụ")}>
          <div className="flex items-start justify-between gap-3"><h2 className="text-xl font-bold">{selected?.name ?? t("Chi tiết dịch vụ")}</h2><button className="text-sm underline" onClick={closeDetails}>{t("Đóng")}</button></div>
          {detailLoading && <p role="status" className="mt-3 text-sm">{t("Đang tải chi tiết…")}</p>}
          {detailError && <p role="alert" className="mt-3 text-sm text-red-700">{detailError}</p>}
          {selected && <>
            {imageLink(selected.imageUrl) && <img src={imageLink(selected.imageUrl)!} alt={selected.name} className="mt-4 h-40 w-full rounded-xl object-cover" onError={e => { e.currentTarget.hidden = true; }} />}
            {selected.servicePhotoIds && selected.servicePhotoIds.length > 0 && <div className="mt-4"><p className="mb-2 text-xs text-slate-500">{t("Ảnh của dịch vụ này")}</p><ProviderPhotoGallery photos={selected.servicePhotoIds.map(id => ({ id, kind: "Service" }))} loadUrl={(id, signal) => servicePhotoApi.photoUrl(id, signal)} /></div>}
            {selected.photos && selected.photos.length > 0 && <div className="mt-4"><p className="mb-2 text-xs text-slate-500">{t("Ảnh cửa hàng, giúp bạn nhận ra khi tìm đến")}</p><ProviderPhotoGallery photos={selected.photos} loadUrl={(id, signal) => photoApi.photoUrl(id, signal)} /></div>}
            <p className="mt-3 text-sm font-semibold text-brand-700">{selected.categoryName}</p><p className="mt-1 text-sm">{selected.providerName}</p>
            <dl className="mt-4 space-y-3 text-sm">{[[t("Địa chỉ"), selected.address], [t("Giá tham khảo"), price(selected)], [t("Giờ hoạt động"), selected.openingHours ?? t("Liên hệ nhà cung cấp")], [t("Mô tả"), selected.description ?? t("Chưa bổ sung")], [t("Điện thoại"), selected.phone || t("Chưa bổ sung")]].map(([label, value]) => <div key={label}><dt className="text-xs text-slate-500">{label}</dt><dd className="mt-1 whitespace-pre-wrap break-words">{value}</dd></div>)}</dl>
            <div className="mt-5 flex flex-wrap gap-2">{phoneLink(selected.phone) && <a href={phoneLink(selected.phone)!} className={primary} onClick={() => recordContact(selected.id)}>{t("Gọi nhà cung cấp")}</a>}<a className={button} target="_blank" rel="noreferrer" href={`https://www.google.com/maps/dir/?api=1&destination=${encodeURIComponent(`${selected.latitude},${selected.longitude}`)}`}>{t("Chỉ đường")}</a>{selected.phone && <button className="text-sm underline" onClick={() => void copyPhone(selected.phone)}>{t("Sao chép số điện thoại")}</button>}</div>
            {contactMessage && <p role="status" className="mt-3 text-sm text-brand-700">{contactMessage}</p>}
            <ServiceReviewsPanel key={selected.id} serviceId={selected.id} canReview />
          </>}
        </section>}
        <section className={panel} aria-live="polite">
          <div className="flex items-start justify-between gap-2"><h2 className="text-lg font-bold">{!query ? t("Khám phá quanh bạn") : loading ? t("Đang tìm dịch vụ…") : error ? t("Chưa tải được kết quả") : t("{0} dịch vụ phù hợp", results.length)}</h2>{query && <button className="text-xs underline disabled:opacity-50" disabled={loading} onClick={() => setQuery({ ...query })}>{t("Làm mới")}</button>}</div>
          <p className="mt-2 text-xs text-slate-500">{t("Gần nhất trước · Khoảng cách đường chim bay")}{query?.keyword ? t(" · Từ khóa: {0}", query.keyword) : ""}</p>
          {!query && <p className="mt-5 rounded-xl bg-slate-50 p-4 text-sm text-slate-600">{t("Tìm một địa chỉ, dùng vị trí của bạn hoặc chọn điểm trên bản đồ để xem dịch vụ gần đó.")}</p>}
          {error && <div role="alert" className="mt-4 rounded-xl bg-red-50 p-4 text-sm text-red-800">{error}<button className="ml-2 underline" onClick={() => setQuery(query ? { ...query } : null)}>{t("Thử lại")}</button></div>}
          {query && !loading && !error && results.length === 0 && <div className="mt-5 rounded-xl bg-slate-50 p-4 text-sm text-slate-600"><p>{t("Chưa có dịch vụ phù hợp quanh vị trí này.")}</p><p className="mt-2">{t("Thử tăng bán kính, đổi danh mục hoặc bỏ từ khóa.")}</p></div>}
          {!loading && !error && <ol className="mt-4 space-y-3">{results.map(s => <li key={s.id}><article className={`rounded-xl border p-4 transition ${selectedId === s.id ? "border-brand-600 bg-brand-50" : "border-slate-200 hover:border-brand-600"}`}><div className="flex items-start justify-between gap-2"><span className="rounded-full bg-brand-100 px-2 py-1 text-xs font-semibold text-brand-700">{s.categoryName}</span><span className="whitespace-nowrap text-xs text-slate-500">{distance(s.distanceMeters)}</span></div><h3 className="mt-3 font-bold">{s.name}</h3><p className="mt-1 text-sm text-slate-500">{s.providerName}</p><p className="mt-2 text-xs leading-relaxed text-slate-500">{s.address}</p><p className="mt-3 text-sm font-semibold">{price(s)}</p><button className="mt-3 text-sm font-bold text-brand-700 underline" onClick={() => void openDetails(s.id)}>{t("Xem chi tiết")}</button></article></li>)}</ol>}
        </section>
      </div>
      <div className={`min-w-0 lg:order-1 lg:sticky lg:top-5 lg:block ${mobileView === "map" ? "block" : "hidden"}`}>
        <DiscoveryMap center={center} radius={radius} services={results} selectedId={selectedId} onPick={chooseLocation} onSelect={id => void openDetails(id)} />
        <p className="mt-3 px-1 text-xs leading-relaxed text-slate-500">{t("Chấm xanh dương: vị trí tìm kiếm · Ghim xanh: nhà cung cấp · Số trên ghim: nhiều dịch vụ cùng địa điểm.")}</p>
      </div>
    </div>
    <p className="text-xs leading-relaxed text-slate-500">{t("Dịch vụ do nhà cung cấp đăng và được duyệt trên SmartLiving. Bản đồ đường phố không đồng nghĩa mọi cửa hàng trên bản đồ đều là đối tác của hệ thống.")}</p>
  </div>;
}
