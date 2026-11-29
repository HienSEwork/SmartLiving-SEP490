import { useEffect, useRef, useState } from "react";
import * as L from "leaflet";
import "leaflet/dist/leaflet.css";
import type { DiscoveryLocation, DiscoveryService } from "../../domain/discovery";
import { t } from "../../../../shared/i18n/language";

interface Props {
  center: DiscoveryLocation | null;
  radius: number;
  services: DiscoveryService[];
  selectedId: string | null;
  onPick: (point: DiscoveryLocation) => void;
  onSelect: (id: string) => void;
}

export function DiscoveryMap(props: Props) {
  const element = useRef<HTMLDivElement>(null);
  const map = useRef<L.Map | null>(null);
  const tiles = useRef<L.TileLayer | null>(null);
  const serviceLayers = useRef<L.LayerGroup | null>(null);
  const locationLayers = useRef<L.LayerGroup | null>(null);
  const callbacks = useRef(props); callbacks.current = props;
  const [searchHere, setSearchHere] = useState<DiscoveryLocation | null>(null);
  const [tileError, setTileError] = useState(false);

  useEffect(() => {
    if (!element.current) return;
    // This is an overview of the project's initial region, not the user's GPS location.
    const instance = L.map(element.current, { scrollWheelZoom: false }).setView([10.032, 105.77], 13);
    map.current = instance;
    // FOSSGIS tiles are for this low-traffic, non-commercial capstone demo. Replace the
    // configured provider before commercial deployment; do not silently rotate providers.
    tiles.current = L.tileLayer(import.meta.env.VITE_DISCOVERY_TILE_URL || "https://tile.openstreetmap.de/{z}/{x}/{y}.png", {
      maxZoom: 18, attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">OpenStreetMap</a> contributors' +
        (import.meta.env.VITE_DISCOVERY_TILE_ATTRIBUTION || (import.meta.env.VITE_DISCOVERY_TILE_URL ? "" : ' · Tiles <a href="https://openstreetmap.de/germanstyle/" target="_blank" rel="noreferrer">FOSSGIS</a>')),
    }).addTo(instance);
    tiles.current.on("tileerror", () => setTileError(true));
    serviceLayers.current = L.layerGroup().addTo(instance);
    locationLayers.current = L.layerGroup().addTo(instance);
    instance.on("click", (event: L.LeafletMouseEvent) => {
      setSearchHere(null);
      callbacks.current.onPick({ latitude: event.latlng.lat, longitude: ((event.latlng.lng + 180) % 360 + 360) % 360 - 180, label: t("Vị trí đã chọn trên bản đồ") });
    });
    instance.on("dragend", () => {
      const point = instance.getCenter();
      setSearchHere({ latitude: point.lat, longitude: ((point.lng + 180) % 360 + 360) % 360 - 180, label: t("Khu vực đã chọn trên bản đồ") });
    });
    L.control.scale({ imperial: false, position: "bottomleft" }).addTo(instance);
    let visibleBefore = false;
    const resize = new ResizeObserver(() => {
      const visible = !!element.current?.offsetWidth;
      if (!visible) { visibleBefore = false; return; }
      instance.invalidateSize({ pan: false, animate: false });
      if (!visibleBefore) {
        const current = callbacks.current;
        if (current.center) instance.fitBounds(L.latLng(current.center.latitude, current.center.longitude).toBounds(current.radius * 2), { padding: [28, 28], maxZoom: 16, animate: false });
        else instance.setView([10.032, 105.77], 13, { animate: false });
      }
      visibleBefore = true;
    });
    resize.observe(element.current);
    return () => { resize.disconnect(); instance.remove(); map.current = null; };
  }, []);

  useEffect(() => {
    const instance = map.current, layer = locationLayers.current;
    if (!instance || !layer) return;
    layer.clearLayers(); setSearchHere(null);
    if (!props.center) return;
    const point: L.LatLngExpression = [props.center.latitude, props.center.longitude];
    const circle = L.circle(point, { radius: props.radius, color: "#146C5C", weight: 1.5, fillColor: "#18B878", fillOpacity: 0.08, interactive: false }).addTo(layer);
    L.circleMarker(point, { radius: 7, color: "white", weight: 3, fillColor: "#2563EB", fillOpacity: 1, interactive: false }).addTo(layer);
    if (element.current?.offsetWidth) instance.fitBounds(circle.getBounds(), { padding: [28, 28], maxZoom: 16, animate: false });
  }, [props.center?.latitude, props.center?.longitude, props.radius]);

  useEffect(() => {
    const layer = serviceLayers.current;
    if (!layer) return;
    layer.clearLayers();
    const groups = new Map<string, DiscoveryService[]>();
    for (const service of props.services) {
      const key = `${service.latitude},${service.longitude}`;
      groups.set(key, [...(groups.get(key) ?? []), service]);
    }
    for (const group of groups.values()) {
      const first = group[0], active = group.some(service => service.id === props.selectedId);
      const badge = document.createElement("span");
      badge.textContent = group.length > 1 ? String(group.length) : "●";
      badge.style.cssText = `display:flex;align-items:center;justify-content:center;width:36px;height:36px;border:3px solid white;border-radius:50% 50% 50% 5px;transform:rotate(-12deg);background:${active ? "#F97316" : "#146C5C"};color:white;font-size:15px;font-weight:700;box-shadow:0 3px 10px #123b3540`;
      const marker = L.marker([first.latitude, first.longitude], {
        icon: L.divIcon({ html: badge, className: "", iconSize: [36, 36], iconAnchor: [18, 34] }),
        title: group.map(service => service.name).join(", "),
        alt: group.length > 1 ? t("{0} dịch vụ tại {1}", group.length, first.providerName) : first.name,
        bubblingMouseEvents: false,
      }).addTo(layer);
      const popup = document.createElement("div");
      const title = document.createElement("strong"); title.textContent = first.providerName; popup.append(title);
      for (const service of group) {
        const button = document.createElement("button");
        button.type = "button"; button.textContent = service.name;
        button.style.cssText = "display:block;width:100%;text-align:left;padding:10px 0;color:#146C5C;text-decoration:underline";
        button.addEventListener("click", () => callbacks.current.onSelect(service.id)); popup.append(button);
      }
      marker.bindPopup(popup);
      marker.on("click", () => { if (group.length === 1) callbacks.current.onSelect(first.id); });
      if (active && element.current?.offsetWidth) { marker.openPopup(); map.current?.panTo([first.latitude, first.longitude]); }
    }
  }, [props.services, props.selectedId]);

  return <section className="relative isolate overflow-hidden rounded-2xl border border-slate-200 bg-slate-100" aria-label={t("Bản đồ dịch vụ")}>
    <div ref={element} className="h-[430px] w-full lg:h-[640px]" aria-label={t("Bản đồ đường phố, bấm để chọn vị trí tìm kiếm")} />
    <div className="pointer-events-none absolute inset-x-12 top-4 z-[500] flex justify-center">
      {searchHere ? <button type="button" className="pointer-events-auto rounded-full border border-slate-300 bg-white px-5 py-3 text-sm font-bold text-brand-700 shadow-lg" onClick={() => { props.onPick(searchHere); setSearchHere(null); }}>{t("Tìm quanh khu vực này")}</button>
        : <p className="rounded-full bg-white/95 px-4 py-2 text-center text-xs text-slate-900 shadow">{props.center ? t("Bấm bản đồ để đổi vị trí · Kéo để khám phá") : t("Chọn một điểm trên bản đồ để bắt đầu")}</p>}
    </div>
    {tileError && <div role="status" className="absolute inset-x-3 bottom-10 z-[500] rounded-xl border border-amber-200 bg-white p-3 text-sm text-amber-900">
      {t("Chưa tải được một phần bản đồ. Danh sách dịch vụ vẫn sử dụng được.")}
      <button type="button" className="ml-2 font-bold underline" onClick={() => { setTileError(false); tiles.current?.redraw(); }}>{t("Thử tải bản đồ")}</button>
    </div>}
  </section>;
}
