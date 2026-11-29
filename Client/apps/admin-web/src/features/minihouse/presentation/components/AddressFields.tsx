import { useId } from "react";
import type { Province } from "../../data/adminUnits";
import { t } from "../../../../shared/i18n/language";

const control =
  "w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-slate-900 focus:border-brand-600 focus:outline-none";
const caption = "block text-xs font-bold text-slate-900 mb-1";

/**
 * Province and ward of the address after the 2025 merger. The district level no longer exists; the old district can
 * still be written down so people recognise the place. A stored value from before the merger stays selectable until
 * the owner picks a new one.
 */
export function AddressFields({ provinces, city, ward, district, onCity, onWard, onDistrict }: {
  provinces: Province[];
  city: string;
  ward: string;
  district: string;
  onCity: (value: string) => void;
  onWard: (value: string) => void;
  onDistrict: (value: string) => void;
}) {
  const listId = useId();
  const province = provinces.find((p) => p.name === city);
  const unlisted = provinces.length > 0 && !!city && !province; // a name from before the merger, or typed differently
  const unknownWard = !!province && !!ward.trim() && !province.wards.includes(ward.trim());

  function pickProvince(name: string) {
    onCity(name);
    if (ward && !provinces.find((p) => p.name === name)?.wards.includes(ward.trim())) onWard("");
  }

  return (
    <div>
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
        <label className="block">
          <span className={caption}>{t("Tỉnh/Thành phố")}</span>
          <select value={city} onChange={(e) => pickProvince(e.target.value)} className={control}>
            {!province && <option value={city}>{city || t("Chọn tỉnh/thành phố")}</option>}
            {provinces.map((p) => <option key={p.name} value={p.name}>{p.name}</option>)}
          </select>
        </label>
        <label className="block">
          <span className={caption}>{t("Phường/Xã")}</span>
          <input type="text" list={listId} value={ward} onChange={(e) => onWard(e.target.value)} maxLength={100}
            placeholder={t("Gõ để tìm phường/xã")} autoComplete="off" className={control} />
          <datalist id={listId}>{province?.wards.map((w) => <option key={w} value={w} />)}</datalist>
        </label>
        <label className="block">
          <span className={caption}>{t("Quận/Huyện cũ")}</span>
          <input type="text" value={district} onChange={(e) => onDistrict(e.target.value)} maxLength={100}
            placeholder={t("Không bắt buộc")} className={control} />
        </label>
      </div>
      {unlisted ? (
        <p className="mt-1 text-[11px] font-semibold text-amber-700">{t("{0} không có trong danh sách 34 tỉnh/thành mới. Hãy chọn lại.", city)}</p>
      ) : unknownWard ? (
        <p className="mt-1 text-[11px] font-semibold text-amber-700">{t("Phường/xã này không có trong danh sách mới của {0}. Hãy chọn lại.", city)}</p>
      ) : (
        <p className="mt-1 text-[11px] text-slate-500">{t("Địa chỉ theo đơn vị hành chính sau sáp nhập: 34 tỉnh/thành, không còn cấp quận/huyện.")}</p>
      )}
    </div>
  );
}
