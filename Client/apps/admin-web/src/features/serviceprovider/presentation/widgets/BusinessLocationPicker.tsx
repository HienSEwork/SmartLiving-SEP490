import { useEffect, useRef, useState } from "react";
import * as L from "leaflet";
import "leaflet/dist/leaflet.css";
import { changeProviderAddress, placeProviderPin, providerPoint, type ProviderAddressChoice, type ProviderLocationValue, type ProviderMapPoint } from "../../domain/providerLocation";
import { t } from "../../../../shared/i18n/language";

interface Props {
  value: ProviderLocationValue;
  onChange: (value: ProviderLocationValue) => void;
  search: (query: string, signal?: AbortSignal) => Promise<ProviderAddressChoice[]>;
  disabled?: boolean;
  readOnly?: boolean;
  invalid?: boolean;
  purpose?: "business" | "service";
}

export function BusinessLocationPicker(props: Props) {
  const [query, setQuery] = useState("");
  const [results, setResults] = useState<ProviderAddressChoice[]>([]);
  const [searching, setSearching] = useState(false);
  const [locating, setLocating] = useState(false);
  const [feedback, setFeedback] = useState("");
  const request = useRef<AbortController>();
  const generation = useRef(0);
  const current = useRef(props); current.current = props;
  const locked = !!(props.disabled || props.readOnly);
  const point = providerPoint(props.value);
  const service = props.purpose === "service";
  const title = service ? t("Vị trí dịch vụ") : t("Vị trí doanh nghiệp");

  function cancelPending() {
    generation.current++; request.current?.abort(); setSearching(false); setLocating(false); setResults([]);
  }
  useEffect(() => {
    if (locked) { generation.current++; request.current?.abort(); setSearching(false); setLocating(false); setResults([]); }
    return () => { generation.current++; request.current?.abort(); };
  }, [locked]);

  function pick(point: ProviderMapPoint, address?: string) {
    if (current.current.disabled || current.current.readOnly) return;
    cancelPending();
    const value = current.current.value;
    current.current.onChange(placeProviderPin({ ...value, address: address ?? (current.current.purpose === "service" ? "" : value.address) }, point));
    setFeedback(current.current.purpose === "service" ? t("Đã chọn vị trí dịch vụ. Kiểm tra ghim trước khi lưu.") : t("Đã chọn vị trí. Kiểm tra địa chỉ chi tiết và ghim trước khi lưu hồ sơ."));
  }
  async function lookup() {
    if (locked) return;
    cancelPending(); setFeedback("");
    const text = query.trim();
    if (text.length < 3 || text.length > 180) { setFeedback(t("Nhập tên đường, phường hoặc địa chỉ từ 3 đến 180 ký tự.")); return; }
    const controller = new AbortController(); request.current = controller;
    const attempt = generation.current; setSearching(true);
    try {
      const found = await props.search(text, controller.signal);
      if (controller.signal.aborted || generation.current !== attempt) return;
      setResults(found);
      if (!found.length) setFeedback(service ? t("Không tìm thấy địa điểm. Thử thêm tên tỉnh/thành hoặc chọn điểm trên bản đồ.") : t("Không tìm thấy địa điểm. Thử thêm tên tỉnh/thành, hoặc nhập địa chỉ chi tiết rồi chọn điểm trên bản đồ."));
    } catch (error) {
      if (!controller.signal.aborted && generation.current === attempt) setFeedback(error instanceof Error ? error.message : t("Chưa tìm được địa chỉ. Hãy chọn điểm trên bản đồ."));
    } finally { if (generation.current === attempt) setSearching(false); }
  }
  function locate() {
    if (locked) return;
    cancelPending(); setFeedback("");
    if (!navigator.geolocation) { setFeedback(t("Thiết bị chưa hỗ trợ định vị. Bạn có thể tìm địa chỉ hoặc chọn điểm trên bản đồ.")); return; }
    const attempt = generation.current; setLocating(true);
    navigator.geolocation.getCurrentPosition(position => {
      if (generation.current !== attempt) return;
      pick({ latitude: position.coords.latitude, longitude: position.coords.longitude });
    }, () => {
      if (generation.current !== attempt) return;
      setLocating(false); setFeedback(t("Chưa lấy được vị trí. Bạn có thể tìm địa chỉ hoặc chọn điểm trên bản đồ."));
    }, { enableHighAccuracy: true, timeout: 10000, maximumAge: 0 });
  }

  return <section aria-label={service ? title : props.readOnly ? t("Vị trí doanh nghiệp") : t("Địa chỉ và vị trí doanh nghiệp")} className="space-y-4 rounded-2xl border border-slate-200 bg-slate-50 p-4 sm:p-5">
    <div><h3 className="font-bold">{title}</h3><p className="mt-1 text-sm text-slate-600">{service ? t("Điểm trên bản đồ dùng để cư dân tìm dịch vụ quanh khu vực này.") : props.readOnly ? t("Vị trí đã lưu của doanh nghiệp trên bản đồ.") : t("Tìm địa chỉ, sau đó đặt ghim đúng cửa hàng để khách hàng tìm thấy bạn.")}</p></div>
    {!props.readOnly && <>
      <label className="block text-sm font-medium" htmlFor={service ? "service-location-query" : "provider-location-query"}>{service ? t("Tìm địa điểm dịch vụ") : t("Tìm vị trí doanh nghiệp")}</label>
      <div className="flex flex-wrap gap-2">
        <input id={service ? "service-location-query" : "provider-location-query"} value={query} maxLength={180} disabled={locked} placeholder={t("Ví dụ: Xuân Khánh, Cần Thơ")} onChange={event => { cancelPending(); setQuery(event.target.value); setFeedback(""); }}
          onKeyDown={event => { if (event.key === "Enter") { event.preventDefault(); void lookup(); } }} className="min-w-0 flex-1 rounded-xl border border-slate-300 bg-white px-3 py-2.5" />
        <button type="button" disabled={locked || searching} onClick={() => void lookup()} className="rounded-xl bg-brand-700 px-4 py-2.5 font-semibold text-white disabled:opacity-50">{searching ? t("Đang tìm…") : t("Tìm địa điểm")}</button>
        <button type="button" disabled={locked || locating} onClick={locate} className="rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-brand-700 disabled:opacity-50">{locating ? t("Đang định vị…") : t("Dùng vị trí hiện tại")}</button>
      </div>
      {!!results.length && <ul aria-label={t("Kết quả tìm địa chỉ")} className="overflow-hidden rounded-xl border bg-white">{results.map(result => <li key={result.id} className="border-b last:border-0">
        <button type="button" disabled={locked} onClick={() => pick(result, result.label.slice(0, 300))} className="w-full px-4 py-3 text-left text-sm hover:bg-emerald-50"><span className="block font-semibold text-brand-700">{result.label}</span><span className="mt-1 block text-xs text-slate-500">{t("Chọn địa chỉ này và hiển thị trên bản đồ")}</span></button>
      </li>)}</ul>}
      {!service && <label className="block text-sm font-medium" htmlFor="address">{t("Địa chỉ chi tiết *")}
        <input id="address" name="address" required maxLength={300} disabled={locked} value={props.value.address} aria-invalid={props.invalid} placeholder={t("Số nhà, tên đường, phường/xã, tỉnh/thành")}
          onChange={event => { cancelPending(); setFeedback(""); props.onChange(changeProviderAddress(props.value, event.target.value)); }} className="mt-1 block w-full rounded-xl border border-slate-300 bg-white px-3 py-2.5" />
      </label>}
      {service && props.value.address && <p className="text-sm text-slate-600">{t("Địa điểm vừa chọn:")} {props.value.address}</p>}
    </>}
    <p role="status" className={`text-sm ${point ? "text-brand-700" : "text-amber-800"}`}>{point ? t("Đã có ghim vị trí trên bản đồ") : t("Chưa chọn vị trí trên bản đồ")}</p>
    <ProviderPinMap point={point} readOnly={locked} onPick={pick} service={service} />
    {!props.readOnly && <p className="text-xs leading-relaxed text-slate-600">{service ? t("Bấm bản đồ hoặc kéo ghim để chỉnh vị trí. Tên địa điểm chỉ hỗ trợ chọn ghim; địa chỉ liên hệ vẫn theo hồ sơ nhà cung cấp.") : t("Bấm bản đồ hoặc kéo ghim để chỉnh vị trí. Thao tác này không tự đổi địa chỉ chi tiết. Khi sửa địa chỉ, hãy chọn lại ghim. Có thể lưu nháp khi chưa chọn vị trí; cần chọn vị trí trước khi gửi duyệt.")}</p>}
    {feedback && <p role="status" className="rounded-xl border border-slate-300 bg-white p-3 text-sm">{feedback}</p>}
  </section>;
}

function ProviderPinMap(props: { point: ProviderMapPoint | null; readOnly: boolean; onPick: (point: ProviderMapPoint) => void; service?: boolean }) {
  const element = useRef<HTMLDivElement>(null);
  const map = useRef<L.Map | null>(null);
  const marker = useRef<L.Marker | null>(null);
  const tiles = useRef<L.TileLayer | null>(null);
  const current = useRef(props); current.current = props;
  const [tileError, setTileError] = useState(false);
  useEffect(() => {
    if (!element.current) return;
    // Same low-traffic non-commercial demo tile configuration as Discovery; not a GPS default.
    const instance = L.map(element.current, { scrollWheelZoom: false }).setView([10.032, 105.77], 13);
    map.current = instance;
    tiles.current = L.tileLayer(import.meta.env.VITE_DISCOVERY_TILE_URL || "https://tile.openstreetmap.de/{z}/{x}/{y}.png", {
      maxZoom: 18, attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">OpenStreetMap</a> contributors' +
        (import.meta.env.VITE_DISCOVERY_TILE_ATTRIBUTION || (import.meta.env.VITE_DISCOVERY_TILE_URL ? "" : ' · Tiles <a href="https://openstreetmap.de/germanstyle/" target="_blank" rel="noreferrer">FOSSGIS</a>')),
    }).addTo(instance);
    tiles.current.on("tileerror", () => setTileError(true));
    instance.on("click", (event: L.LeafletMouseEvent) => {
      if (!current.current.readOnly) current.current.onPick({ latitude: event.latlng.lat, longitude: ((event.latlng.lng + 180) % 360 + 360) % 360 - 180 });
    });
    L.control.scale({ imperial: false, position: "bottomleft" }).addTo(instance);
    const resize = new ResizeObserver(() => { instance.invalidateSize({ pan: false, animate: false }); });
    resize.observe(element.current);
    return () => { resize.disconnect(); instance.remove(); map.current = null; marker.current = null; };
  }, []);
  useEffect(() => {
    const instance = map.current;
    if (!instance) return;
    marker.current?.remove(); marker.current = null;
    if (!props.point) return;
    const point: L.LatLngExpression = [props.point.latitude, props.point.longitude];
    const badge = document.createElement("span"); badge.textContent = "●";
    badge.style.cssText = "display:flex;align-items:center;justify-content:center;width:36px;height:36px;border:3px solid white;border-radius:50% 50% 50% 5px;transform:rotate(-12deg);background:#146C5C;color:white;font-size:16px;box-shadow:0 3px 10px #123b3540";
    marker.current = L.marker(point, { draggable: !props.readOnly, bubblingMouseEvents: false, title: props.service ? t("Vị trí dịch vụ") : t("Vị trí doanh nghiệp"), alt: props.service ? t("Ghim vị trí dịch vụ") : t("Ghim vị trí doanh nghiệp"), icon: L.divIcon({ html: badge, className: "", iconSize: [36, 36], iconAnchor: [18, 34] }) }).addTo(instance);
    marker.current.on("dragend", () => {
      const moved = marker.current?.getLatLng();
      if (moved && !current.current.readOnly) current.current.onPick({ latitude: moved.lat, longitude: ((moved.lng + 180) % 360 + 360) % 360 - 180 });
    });
    instance.setView(point, Math.max(instance.getZoom(), 16), { animate: false });
  }, [props.point?.latitude, props.point?.longitude, props.readOnly]);
  return <div className="relative isolate overflow-hidden rounded-2xl border border-slate-300 bg-slate-100">
    <div ref={element} className="h-[340px] w-full sm:h-[380px]" aria-label={props.service ? t("Bản đồ vị trí dịch vụ") : props.readOnly ? t("Bản đồ vị trí doanh nghiệp") : t("Bản đồ chọn vị trí doanh nghiệp")} />
    {tileError && <p role="status" className="absolute inset-x-3 bottom-8 z-[500] rounded-xl bg-white p-3 text-sm text-amber-900">{t("Chưa tải được một phần bản đồ. Ghim đã chọn vẫn được giữ.")}
      <button type="button" className="ml-2 underline" onClick={() => { setTileError(false); tiles.current?.redraw(); }}>{t("Thử tải bản đồ")}</button></p>}
  </div>;
}
