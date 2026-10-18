import { useEffect, useMemo, useRef, useState, type FormEvent } from "react";
import { useAuth } from "../../../auth";
import { discoveryApi } from "../../data/discoveryApi";
import { DiscoveryError, type DiscoveryService, type DiscoveryCategory, type NearbySearchParams } from "../../domain/discovery";

const fieldClass = "mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm disabled:bg-slate-100";
const buttonClass = "rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-[#123B35] disabled:opacity-50";
const primaryClass = "rounded-lg bg-[#146C5C] px-4 py-2 text-sm font-semibold text-white disabled:opacity-50";
const panelClass = "rounded-2xl border border-slate-200 bg-white p-5 shadow-sm";
const money = (value: number | null) => value === null ? null : `${value.toLocaleString("vi-VN")} đ`;
const price = (service: DiscoveryService) => service.priceFrom === null && service.priceTo === null ? "Liên hệ để biết giá"
  : `${money(service.priceFrom) ?? "Đến"}${service.priceTo !== null ? `${service.priceFrom !== null ? " – " : " "}${money(service.priceTo)}` : " trở lên"}${service.priceNote ? ` / ${service.priceNote}` : ""}`;
const distanceLabel = (value: number | null) => value === null ? "" : value < 1000 ? `${Math.round(value)} m` : `${(value / 1000).toFixed(2)} km`;
const phoneLink = (phone: string) => { const number = phone.replace(/[^\d+]/g, ""); return /^\+?\d{8,15}$/.test(number) ? `tel:${number}` : null; };
const imageLink = (url: string | null) => { try { const parsed = new URL(url ?? ""); return ["http:", "https:"].includes(parsed.protocol) ? parsed.href : null; } catch { return null; } };
const mapsLink = (s: DiscoveryService) => `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(`${s.latitude},${s.longitude}`)}`;

export function NearbyDiscoveryPage() {
  const { authFetch } = useAuth();
  const api = useMemo(() => discoveryApi(authFetch), [authFetch]);
  const [latitude, setLatitude] = useState("");
  const [longitude, setLongitude] = useState("");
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
  const [invalidField, setInvalidField] = useState<string>();
  const [loadedAt, setLoadedAt] = useState<Date | null>(null);
  const [selected, setSelected] = useState<DiscoveryService | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [detailError, setDetailError] = useState("");
  const [contactMessage, setContactMessage] = useState("");
  const detailController = useRef<AbortController | null>(null);
  const mounted = useRef(true);
  const detailSection = useRef<HTMLElement | null>(null);
  useEffect(() => { if (selected || detailError) detailSection.current?.scrollIntoView({ behavior: "smooth", block: "start" }); }, [selected, detailError]);
  useEffect(() => { mounted.current = true; return () => { mounted.current = false; detailController.current?.abort(); }; }, []);

  useEffect(() => {
    const controller = new AbortController(); setCategoryError("");
    api.categories(controller.signal).then(value => { if (!controller.signal.aborted) setCategories(value); })
      .catch(() => { if (!controller.signal.aborted) { setCategories([]); setCategoryError("Chưa tải được danh mục. Bạn vẫn có thể tìm tất cả dịch vụ."); } });
    return () => controller.abort();
  }, [api, categoryReload]);

  useEffect(() => {
    detailController.current?.abort(); setSelected(null); setDetailLoading(false); setDetailError("");
    setResults([]); setLoadedAt(null); setError("");
    if (!query) { setLoading(false); return; }
    const controller = new AbortController(); setLoading(true); setInvalidField(undefined);
    api.search(query, controller.signal).then(value => { if (!controller.signal.aborted) { setResults(value); setLoadedAt(new Date()); } })
      .catch(e => { if (!controller.signal.aborted) { setError(e instanceof Error ? e.message : "Không thể tìm dịch vụ."); if (e instanceof DiscoveryError) setInvalidField(e.field); } })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [api, query]);

  function search(event: FormEvent) {
    event.preventDefault(); setLocationError(""); setInvalidField(undefined);
    const lat = Number(latitude), lon = Number(longitude);
    if (!latitude.trim() || !Number.isFinite(lat) || lat < -90 || lat > 90) { setLocationError("Nhập vĩ độ hợp lệ từ -90 đến 90."); return; }
    if (!longitude.trim() || !Number.isFinite(lon) || lon < -180 || lon > 180) { setLocationError("Nhập kinh độ hợp lệ từ -180 đến 180."); return; }
    setQuery({ latitude: lat, longitude: lon, radiusMeters: radius, keyword: keyword.trim(), categoryId });
  }
  function currentLocation() {
    setLocationError("");
    if (!navigator.geolocation) { setLocationError("Trình duyệt không hỗ trợ vị trí. Hãy nhập tọa độ thủ công."); return; }
    setGpsBusy(true); setQuery(null);
    navigator.geolocation.getCurrentPosition(position => {
      if (!mounted.current) return;
      const lat = Number(position.coords.latitude.toFixed(6)), lon = Number(position.coords.longitude.toFixed(6));
      setLatitude(String(lat)); setLongitude(String(lon)); setGpsBusy(false);
      setQuery({ latitude: lat, longitude: lon, radiusMeters: radius, keyword: keyword.trim(), categoryId });
    }, failure => {
      if (!mounted.current) return;
      setGpsBusy(false); setLocationError(failure.code === 1 ? "Bạn chưa cho phép truy cập vị trí. Nhập tọa độ bên dưới hoặc cấp quyền rồi thử lại."
        : "Chưa lấy được vị trí hiện tại. Hãy thử lại hoặc nhập tọa độ thủ công.");
    }, { enableHighAccuracy: false, timeout: 10000, maximumAge: 0 });
  }
  async function openDetails(id: string) {
    detailController.current?.abort(); const controller = new AbortController(); detailController.current = controller;
    setSelected(null); setDetailLoading(true); setDetailError(""); setContactMessage("");
    try { const service = await api.detail(id, controller.signal); if (!controller.signal.aborted) setSelected(service); }
    catch (e) {
      if (!controller.signal.aborted) {
        setDetailError(e instanceof DiscoveryError && e.status === 404 ? "Dịch vụ không còn công khai hoặc đã ngừng hoạt động. Hãy làm mới kết quả."
          : e instanceof Error ? e.message : "Không tải được chi tiết dịch vụ.");
        if (e instanceof DiscoveryError && e.status === 404) setResults(value => value.filter(s => s.id !== id));
      }
    } finally { if (!controller.signal.aborted) setDetailLoading(false); }
  }
  function closeDetails() { detailController.current?.abort(); setSelected(null); setDetailLoading(false); setDetailError(""); }
  function position(service: DiscoveryService) {
    if (!query) return { x: 160, y: 160 };
    const deltaLongitude = ((service.longitude - query.longitude + 540) % 360) - 180;
    const east = deltaLongitude * Math.cos(query.latitude * Math.PI / 180) * 111195;
    const north = (service.latitude - query.latitude) * 111195;
    return { x: 160 + Math.max(-135, Math.min(135, east / query.radiusMeters * 130)), y: 160 - Math.max(-135, Math.min(135, north / query.radiusMeters * 130)) };
  }

  return <div className="space-y-5 text-[#123B35]">
    <header><p className="text-sm font-semibold text-[#146C5C]">FE-15 · Dịch vụ địa phương</p><h1 className="mt-1 text-2xl font-bold">Khám phá dịch vụ gần bạn</h1><p className="mt-2 text-sm text-slate-600">Tìm dịch vụ đã công khai từ nhà cung cấp được duyệt trên SmartLiving.</p></header>
    <section className={panelClass}>
      <div className="flex flex-wrap items-center justify-between gap-3"><h2 className="font-bold">Chọn vị trí tìm kiếm</h2><button type="button" className={buttonClass} disabled={gpsBusy} onClick={currentLocation}>{gpsBusy ? "Đang lấy vị trí…" : "Dùng vị trí hiện tại"}</button></div>
      <p className="mt-2 text-sm text-slate-600">Bạn có thể nhập tọa độ thủ công nếu không dùng GPS. Vị trí chỉ dùng để tìm kiếm, không lưu vào hồ sơ.</p>
      {locationError && <p role="alert" className="mt-3 rounded-lg bg-amber-50 p-3 text-amber-900">{locationError}</p>}
      <form onSubmit={search} className="mt-4 space-y-4"><div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <label className="text-sm">Vĩ độ *<input type="number" step="any" min="-90" max="90" required disabled={gpsBusy} aria-invalid={invalidField === "latitude"} className={fieldClass} placeholder="Ví dụ: 10.0305" value={latitude} onChange={e => setLatitude(e.target.value)} /></label>
        <label className="text-sm">Kinh độ *<input type="number" step="any" min="-180" max="180" required disabled={gpsBusy} aria-invalid={invalidField === "longitude"} className={fieldClass} placeholder="Ví dụ: 105.7679" value={longitude} onChange={e => setLongitude(e.target.value)} /></label>
        <label className="text-sm">Bán kính<select className={fieldClass} disabled={gpsBusy} value={radius} onChange={e => { const value = Number(e.target.value); setRadius(value); if (query) setQuery({ ...query, radiusMeters: value }); }}><option value={500}>500 m</option><option value={1000}>1 km</option><option value={2000}>2 km</option><option value={5000}>5 km</option></select></label>
        <label className="text-sm sm:col-span-2">Từ khóa<input maxLength={100} className={fieldClass} placeholder="Tên dịch vụ, nhà cung cấp hoặc mô tả…" value={keyword} onChange={e => setKeyword(e.target.value)} /></label>
        <label className="text-sm">Danh mục<select className={fieldClass} disabled={gpsBusy || !!categoryError} value={categoryId} onChange={e => { const value = e.target.value; setCategoryId(value); if (query) setQuery({ ...query, categoryId: value }); }}><option value="">Tất cả danh mục</option>{categories.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}</select></label>
      </div><div className="flex flex-wrap items-center gap-3"><button className={primaryClass} disabled={gpsBusy || loading}>Tìm dịch vụ</button>
        {query && <button type="button" className={buttonClass} disabled={loading || gpsBusy} onClick={() => setQuery({ ...query })}>Làm mới kết quả</button>}
        <span className="text-sm text-slate-500">Kết quả sắp xếp theo khoảng cách tăng dần.</span></div></form>
      {categoryError && <div role="alert" className="mt-3 text-sm text-amber-900">{categoryError} <button className="underline" onClick={() => setCategoryReload(v => v + 1)}>Tải lại danh mục</button></div>}
    </section>
    {!query ? <section className={panelClass}><h2 className="font-bold">Bắt đầu tìm dịch vụ</h2><p className="mt-2 text-sm text-slate-600">Chọn vị trí hiện tại hoặc nhập vĩ độ và kinh độ, sau đó bấm Tìm dịch vụ.</p></section>
      : <section aria-live="polite" className={panelClass}><h2 className="text-lg font-bold">{loading ? "Đang tìm dịch vụ…" : error ? "Chưa tải được kết quả" : `${results.length} dịch vụ phù hợp`}</h2>
        <p className="mt-1 text-sm text-slate-600">Tâm tìm kiếm: {query.latitude}, {query.longitude} · Bán kính {distanceLabel(query.radiusMeters)}{query.keyword ? ` · Từ khóa: ${query.keyword}` : ""}</p>
        {loadedAt && !loading && !error && <p className="mt-1 text-xs text-slate-500">Tải lúc {loadedAt.toLocaleTimeString("vi-VN")} · Nguồn: dịch vụ đăng ký trên SmartLiving</p>}
        {error && <div role="alert" className="mt-3 rounded-lg bg-red-50 p-3 text-red-800">{error}{invalidField && <p>Trường: {invalidField}</p>}<button className="mt-2 underline" onClick={() => setQuery({ ...query })}>Thử lại</button></div>}
        {!loading && !error && results.length === 0 && <p className="mt-4 rounded-lg bg-slate-50 p-4 text-sm">Không tìm thấy dịch vụ phù hợp. Thử tăng bán kính, bỏ từ khóa hoặc chọn danh mục khác.</p>}
        {!loading && !error && results.length > 0 && <div className="mt-5 grid gap-5 lg:grid-cols-[minmax(0,1fr)_280px]">
          <ol className="space-y-3">{results.map((s, index) => <li key={s.id}><article className="rounded-xl border border-slate-200 p-4"><div className="flex flex-wrap justify-between gap-3"><div className="min-w-0"><p className="text-xs font-semibold text-[#146C5C]">{index + 1}. {s.categoryName} · {distanceLabel(s.distanceMeters)}</p><h3 className="mt-1 text-lg font-bold">{s.name}</h3><p className="mt-1 text-sm">{s.providerName}</p></div><button className={buttonClass} onClick={() => void openDetails(s.id)}>Xem chi tiết</button></div><p className="mt-2 text-sm text-slate-600">{s.address}</p><p className="mt-2 text-sm font-semibold">{price(s)}</p>{s.openingHours && <p className="mt-1 text-sm text-slate-600">Giờ hoạt động: {s.openingHours}</p>}</article></li>)}</ol>
          <aside className="w-full max-w-sm self-start rounded-xl bg-slate-50 p-3"><h3 className="text-sm font-bold">Sơ đồ vị trí tương đối</h3><p className="mt-1 text-xs text-slate-500">Bắc ở trên. Bấm số để xem dịch vụ. Đây là sơ đồ theo tọa độ, không phải bản đồ đường đi.</p>
            <svg viewBox="0 0 320 320" className="mt-3 h-72 w-full" role="group" aria-label="Vị trí dịch vụ so với tâm tìm kiếm"><circle cx="160" cy="160" r="130" fill="white" stroke="#CBD5E1" /><circle cx="160" cy="160" r="65" fill="none" stroke="#E2E8F0" /><path d="M160 20V300M20 160H300" stroke="#E2E8F0" /><text x="160" y="14" textAnchor="middle" fontSize="12">Bắc</text><circle cx="160" cy="160" r="5" fill="#2563EB" />
              {results.map((s, index) => { const p = position(s); return <g key={s.id} role="button" tabIndex={0} aria-label={`Xem ${s.name}`} onClick={() => void openDetails(s.id)} onKeyDown={e => { if (e.key === "Enter" || e.key === " ") { e.preventDefault(); void openDetails(s.id); } }} className="cursor-pointer"><circle cx={p.x} cy={p.y} r="12" fill="#146C5C" stroke="white" strokeWidth="2" /><text x={p.x} y={p.y + 4} textAnchor="middle" fontSize="10" fill="white">{index + 1}</text></g>; })}</svg><p className="text-xs text-slate-600">Chấm xanh dương: tâm tìm kiếm. Số xanh lá: dịch vụ trong danh sách.</p>
          </aside>
        </div>}
      </section>}
    {(selected || detailLoading || detailError) && <section ref={detailSection} aria-label="Chi tiết dịch vụ" className={panelClass}><div className="flex justify-between gap-3"><h2 className="text-xl font-bold">{selected?.name ?? "Chi tiết dịch vụ"}</h2><button className={buttonClass} onClick={closeDetails}>Đóng chi tiết</button></div>
      {detailLoading && <p role="status" className="mt-3">Đang kiểm tra trạng thái và tải chi tiết…</p>}
      {detailError && <p role="alert" className="mt-3 text-red-800">{detailError}</p>}
      {selected && <><p className="mt-2 text-sm text-[#146C5C]">{selected.categoryName} · Nguồn SmartLiving</p><dl className="mt-4 grid gap-4 text-sm sm:grid-cols-2">{[["Nhà cung cấp", selected.providerName], ["Địa chỉ", selected.address], ["Mô tả", selected.description ?? "Chưa bổ sung"], ["Giá tham khảo", price(selected)], ["Giờ hoạt động", selected.openingHours ?? "Liên hệ nhà cung cấp"], ["Số điện thoại", selected.phone || "Chưa bổ sung"]].map(([label, value]) => <div key={label}><dt className="text-slate-500">{label}</dt><dd className="mt-1 whitespace-pre-wrap break-words">{value}</dd></div>)}</dl>
        <div className="mt-5 flex flex-wrap gap-3">{phoneLink(selected.phone) && <a className={primaryClass} href={phoneLink(selected.phone)!}>Gọi nhà cung cấp</a>}
          {selected.phone && <button className={buttonClass} onClick={() => { void navigator.clipboard?.writeText(selected.phone).then(() => setContactMessage("Đã sao chép số điện thoại.")).catch(() => setContactMessage("Không sao chép được. Bạn có thể chọn số điện thoại ở trên để sao chép thủ công.")); if (!navigator.clipboard) setContactMessage("Hãy chọn số điện thoại ở trên để sao chép thủ công."); }}>Sao chép số điện thoại</button>}
          <a href={mapsLink(selected)} target="_blank" rel="noreferrer" className={buttonClass}>Mở vị trí trên Google Maps</a>
          {imageLink(selected.imageUrl) && <a href={imageLink(selected.imageUrl)!} target="_blank" rel="noreferrer" className={buttonClass}>Xem ảnh dịch vụ</a>}
        </div>{contactMessage && <p role="status" className="mt-3 text-sm">{contactMessage}</p>}<p className="mt-3 text-xs text-slate-500">Nút gọi mở ứng dụng điện thoại của thiết bị; SmartLiving không tự thực hiện cuộc gọi. Giá và chất lượng dịch vụ do nhà cung cấp chịu trách nhiệm.</p></>}
    </section>}
    <p className="text-xs text-slate-500">Trang này hiển thị dịch vụ đăng ký trên SmartLiving. Địa điểm bên ngoài từ Google Places chưa được tích hợp.</p>
  </div>;
}
