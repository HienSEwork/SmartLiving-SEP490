import { LocalServiceError } from "../../domain/localService";
import { providerPoint, type ProviderAddressChoice, type ProviderLocationValue, type ProviderMapPoint } from "../../domain/providerLocation";
import { BusinessLocationPicker } from "./BusinessLocationPicker";
import { t } from "../../../../shared/i18n/language";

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

// Inheritance must stay null/null so later business location updates still apply.
export function serviceLocationPayload(value: ProviderLocationValue, useStation: boolean) {
  if (useStation) return { address: null, latitude: null, longitude: null };
  const point = providerPoint(value);
  if (!point) throw new LocalServiceError(t("Hãy chọn vị trí dịch vụ trên bản đồ."), "latitude");
  const address = value.address.trim();
  if (!address) throw new LocalServiceError(t("Hãy nhập địa chỉ của dịch vụ."), "address");
  return { address, latitude: Number(point.latitude.toFixed(6)), longitude: Number(point.longitude.toFixed(6)) };
}

export function ServiceLocationPicker(props: Props) {
  const stationValue = { address: "", latitude: props.station?.latitude.toString() ?? "", longitude: props.station?.longitude.toString() ?? "" };
  // Only older profiles store a location; every other service is placed on its own.
  const inherits = props.useStation && (!!providerPoint(stationValue) || !!props.readOnly);
  return <div className="space-y-3" aria-label={t("Chọn vị trí dịch vụ")}>
    {/* Most providers have one place, so the choice stays folded unless the service already has its own location. */}
    {!props.readOnly && providerPoint(stationValue) && <details open={!props.useStation || undefined}><summary className="cursor-pointer text-sm font-semibold text-blue-700">{t("Dịch vụ ở chỗ khác với cơ sở?")}</summary><fieldset disabled={props.disabled} className="mt-2 space-y-2">
      <legend className="sr-only">{t("Chọn vị trí dịch vụ")}</legend>
      <label className="flex items-center gap-2 text-sm"><input type="radio" name="service-location-mode" checked={props.useStation} onChange={() => props.onModeChange(true)} />{t("Dùng vị trí của cơ sở")}</label>
      <label className="flex items-center gap-2 text-sm"><input type="radio" name="service-location-mode" checked={!props.useStation} onChange={() => props.onModeChange(false)} />{t("Chọn vị trí riêng cho dịch vụ")}</label>
    </fieldset></details>}
    {inherits && <p className="text-sm text-slate-600">{t("Dịch vụ dùng vị trí trong hồ sơ nhà cung cấp và tự cập nhật khi vị trí cơ sở thay đổi.")}</p>}
    {inherits && !providerPoint(stationValue)
      ? <p role="status" className="rounded-xl bg-amber-50 p-3 text-sm text-amber-800">{t("Dịch vụ không lưu vị trí riêng. Vị trí hiển thị với cư dân được lấy từ hồ sơ nhà cung cấp.")}</p>
      : <BusinessLocationPicker key={inherits ? "station" : "custom"} purpose="service"
          value={inherits ? stationValue : props.value} search={props.search} onChange={props.onChange}
          readOnly={inherits || props.readOnly} disabled={props.disabled} invalid={props.invalid} />}
  </div>;
}
