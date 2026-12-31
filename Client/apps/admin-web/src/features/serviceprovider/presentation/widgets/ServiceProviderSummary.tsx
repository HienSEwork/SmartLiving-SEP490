import { t } from "../../../../shared/i18n/language";
import { PROFILE_STATUS_LABEL, type BusinessProfile } from "../../domain/businessProfile";

/** Who posted a service, shown to the administrator who reviews it. */
export function ServiceProviderSummary({ profile }: { profile: BusinessProfile }) {
  return <section className="mt-5 rounded-xl bg-slate-50 p-4" aria-label={t("Nhà cung cấp đăng dịch vụ này")}>
    <h3 className="text-sm font-semibold text-slate-900">{t("Nhà cung cấp đăng dịch vụ này")}</h3>
    <p className="mt-1 text-xs text-slate-500">{t("Trước khi duyệt, hãy xem ảnh, địa chỉ và vị trí trên bản đồ của dịch vụ có khớp nhau không.")}</p>
    <dl className="mt-3 grid gap-3 text-sm sm:grid-cols-2">
      {[[t("Tên nhà cung cấp"), profile.businessName], [t("Trạng thái"), PROFILE_STATUS_LABEL[profile.status]], [t("Điện thoại"), profile.phone], [t("Dịch vụ cung cấp"), profile.description || t("Chưa bổ sung")]]
        .map(([label, value]) => <div key={label}><dt className="text-xs text-slate-500">{label}</dt><dd className="mt-0.5 whitespace-pre-wrap break-words text-slate-900">{value}</dd></div>)}
    </dl>
  </section>;
}
