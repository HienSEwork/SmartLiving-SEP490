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
  if (useStation) return { latitude: null, longitude: null };
  const point = providerPoint(value);
  if (!point) throw new LocalServiceError(t("Hãy chọn vị trí dịch vụ trên bản đồ hoặc dùng vị trí của cơ sở."), "latitude");
  return { latitude: Number(point.latitude.toFixed(6)), longitude: Number(point.longitude.toFixed(6)) };
}

export function ServiceLocationPicker(props: Props) {
  const stationValue = { address: "", latitude: props.station?.latitude.toString() ?? "", longitude: props.station?.longitude.toString() ?? "" };
  return <div className="space-y-3" aria-label={t("Chọn vị trí dịch vụ")}>
    {!props.readOnly && <fieldset disabled={props.disabled} className="space-y-2">
      <legend className="mb-2 text-sm font-semibold text-slate-900">{t("Dịch vụ này ở đâu?")}</legend>
      <label className="flex items-center gap-2 text-sm"><input type="radio" name="service-location-mode" checked={props.useStation} onChange={() => props.onModeChange(true)} />{t("Dùng vị trí của cơ sở")}</label>
      <label className="flex items-center gap-2 text-sm"><input type="radio" name="service-location-mode" checked={!props.useStation} onChange={() => props.onModeChange(false)} />{t("Chọn vị trí riêng cho dịch vụ")}</label>
    </fieldset>}
    {props.useStation && <p className="text-sm text-slate-600">{t("Dịch vụ dùng vị trí trong hồ sơ nhà cung cấp và tự cập nhật khi vị trí cơ sở thay đổi.")}</p>}    {props.useStation && !providerPoint(stationValue)
      ? <p role="status" className="rounded-xl bg-amber-50 p-3 text-sm text-amber-800">{props.readOnly ? t("Dịch vụ không lưu vị trí riêng. Vị trí hiển thị với cư dân được lấy từ hồ sơ nhà cung cấp.") : t("Chưa có vị trí cơ sở để hiển thị. Hãy cập nhật hồ sơ nhà cung cấp hoặc chọn vị trí riêng cho dịch vụ.")}</p>
      : <BusinessLocationPicker key={props.useStation ? "station" : "custom"} purpose="service"
          value={props.useStation ? stationValue : props.value} search={props.search} onChange={props.onChange}
          readOnly={props.useStation || props.readOnly} disabled={props.disabled} invalid={props.invalid} />}
  </div>;
}
