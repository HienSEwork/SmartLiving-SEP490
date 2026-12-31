import { Check } from "lucide-react";
import { Link } from "react-router-dom";
import { t } from "../../../../shared/i18n/language";
import type { ListingStatus } from "../../domain/localService";

/** The three steps a provider goes through, in order: approved account profile, approved service, published service. */
export function ProviderSteps({ profileStatus, services }: { profileStatus: string | null; services: ReadonlyArray<{ publishStatus: ListingStatus }> }) {
  const has = (...states: ListingStatus[]) => services.some(service => states.includes(service.publishStatus));
  const approved = profileStatus === "Approved";
  const published = has("Published");
  const steps = [
    { to: "/provider-profile", title: t("Hồ sơ tài khoản"), done: approved,
      hint: approved ? t("Đã duyệt") : profileStatus === "Pending" ? t("Đang chờ quản trị viên duyệt") : t("Khai tên, số điện thoại và dịch vụ cung cấp, rồi gửi duyệt") },
    { to: "/local-services", title: t("Tạo dịch vụ"), done: approved && has("Published", "Unpublished"),
      hint: !approved ? t("Làm được sau khi hồ sơ được duyệt") : has("Published", "Unpublished") ? t("Đã có dịch vụ được duyệt")
        : has("Pending", "AwaitingSponsor") ? t("Đang chờ quản trị viên duyệt") : t("Nhập giá, địa chỉ, ảnh của từng dịch vụ, rồi gửi duyệt") },
    { to: "/local-services", title: t("Công khai"), done: approved && published,
      hint: approved && published ? t("Cư dân đã tìm thấy bạn") : t("Bấm Công khai để cư dân tìm thấy dịch vụ") },
  ];
  const current = steps.findIndex(step => !step.done);
  return <ol className="grid gap-3 sm:grid-cols-3" aria-label={t("Các bước đăng dịch vụ")}>
    {steps.map((step, index) => <li key={step.title} aria-current={index === current ? "step" : undefined}
      className={`rounded-2xl border p-4 ${index === current ? "border-blue-500 bg-blue-50" : "border-slate-200 bg-white"}`}>
      <div className="flex items-start gap-3">
        <span className={`flex h-7 w-7 shrink-0 items-center justify-center rounded-full text-sm font-bold ${step.done ? "bg-emerald-600 text-white" : index === current ? "bg-blue-600 text-white" : "bg-slate-200 text-slate-600"}`}>
          {step.done ? <Check className="h-4 w-4" aria-hidden="true" /> : index + 1}</span>
        <div className="min-w-0"><Link to={step.to} className="text-sm font-semibold text-slate-900 hover:underline">{step.title}</Link>
          <p className="mt-0.5 text-xs text-slate-600">{step.hint}</p></div>
      </div>
    </li>)}
  </ol>;
}
