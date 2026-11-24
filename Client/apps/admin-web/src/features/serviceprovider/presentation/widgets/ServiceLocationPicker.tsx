import { LocalServiceError } from "../../domain/localService";
import { providerPoint, type ProviderAddressChoice, type ProviderLocationValue, type ProviderMapPoint } from "../../domain/providerLocation";
import { BusinessLocationPicker } from "./BusinessLocationPicker";

interface Props {
  value: ProviderLocationValue;
  useStation: boolean;
  station: ProviderMapPoint | null;
  onChange: (value: ProviderLocationValue) => void;
  onModeChange: (useStation: boolean) => void;
  search: (query: string, signal?: AbortSignal) => Promise<ProviderAddressChoice[]>;
  disabled?: boolean;
  readOnly?: boolean;
  invalid?: boolean;
}

/** Same limit as the server: a service pin must stay near the station's approved address. */
export const MAX_SERVICE_DISTANCE_METERS = 300;

function distanceMeters(a: ProviderMapPoint, b: ProviderMapPoint) {
  const rad = Math.PI / 180;
  const dLat = (b.latitude - a.latitude) * rad;
  const dLon = (b.longitude - a.longitude) * rad;
  const h = Math.sin(dLat / 2) ** 2 + Math.cos(a.latitude * rad) * Math.cos(b.latitude * rad) * Math.sin(dLon / 2) ** 2;
  return 6371000 * 2 * Math.atan2(Math.sqrt(Math.min(1, h)), Math.sqrt(Math.max(0, 1 - h)));
}

// Inheritance must stay null/null so later station location updates still apply.
export function serviceLocationPayload(value: ProviderLocationValue, useStation: boolean, station: ProviderMapPoint | null = null) {
  if (useStation) return { latitude: null, longitude: null };
  const point = providerPoint(value);
  if (!point) throw new LocalServiceError("Hãy chọn vị trí dịch vụ trên bản đồ hoặc dùng vị trí của trạm.", "latitude");
  if (!station) throw new LocalServiceError("Hồ sơ trạm chưa có vị trí. Hãy dùng vị trí của trạm hoặc cập nhật hồ sơ trạm trước.", "latitude");
  if (distanceMeters(station, point) > MAX_SERVICE_DISTANCE_METERS)
    throw new LocalServiceError(`Vị trí dịch vụ phải cách vị trí trạm đã đăng ký không quá ${MAX_SERVICE_DISTANCE_METERS} m.`, "latitude");
  return { latitude: Number(point.latitude.toFixed(6)), longitude: Number(point.longitude.toFixed(6)) };
}

export function ServiceLocationPicker(props: Props) {
  const stationValue = { address: "", latitude: props.station?.latitude.toString() ?? "", longitude: props.station?.longitude.toString() ?? "" };
  return <div className="space-y-3" aria-label="Chọn vị trí dịch vụ">
    {!props.readOnly && <fieldset disabled={props.disabled} className="space-y-2">
      <legend className="mb-2 text-sm font-semibold text-slate-900">Dịch vụ này ở đâu?</legend>
      <label className="flex items-center gap-2 text-sm"><input type="radio" name="service-location-mode" checked={props.useStation} onChange={() => props.onModeChange(true)} />Dùng vị trí của trạm</label>
      <label className="flex items-center gap-2 text-sm"><input type="radio" name="service-location-mode" checked={!props.useStation} onChange={() => props.onModeChange(false)} />Chọn vị trí riêng cho dịch vụ</label>
    </fieldset>}
    {props.useStation && <p className="text-sm text-slate-600">Dịch vụ dùng vị trí trong hồ sơ trạm và tự cập nhật khi vị trí trạm thay đổi.</p>}
    {!props.useStation && !props.readOnly && <p className="text-sm text-slate-600">Vị trí riêng chỉ được cách vị trí trạm đã đăng ký tối đa {MAX_SERVICE_DISTANCE_METERS} m (ví dụ quầy nhận đồ ở cùng dãy phố).</p>}
    {props.useStation && !providerPoint(stationValue)
      ? <p role="status" className="rounded-xl bg-amber-50 p-3 text-sm text-amber-800">{props.readOnly ? "Dịch vụ không lưu vị trí riêng. Vị trí hiển thị với cư dân được lấy từ hồ sơ trạm." : "Chưa có vị trí trạm để hiển thị. Hãy cập nhật hồ sơ trạm hoặc chọn vị trí riêng cho dịch vụ."}</p>
      : <BusinessLocationPicker key={props.useStation ? "station" : "custom"} purpose="service"
          value={props.useStation ? stationValue : props.value} search={props.search} onChange={props.onChange}
          readOnly={props.useStation || props.readOnly} disabled={props.disabled} invalid={props.invalid} />}
  </div>;
}
