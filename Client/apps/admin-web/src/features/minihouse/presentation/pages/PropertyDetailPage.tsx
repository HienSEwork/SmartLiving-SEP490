import { useEffect, useState, type FormEvent, type ReactNode } from "react";
import { Link, useParams } from "react-router-dom";
import { PublicFooter, PublicHeader } from "../../../../shared/ui/PublicChrome";
import { useAuth } from "../../../auth";
import { fetchPropertyById } from "../../data/datasources/minihouseApi";
import { formatVnd, LISTING_KIND_LABEL, type PropertyListingItem } from "../../domain/entities/minihouse";
import { PHOTO_CROP, PinIcon, PropertySpecs, Rating } from "../components/PropertyCard";
import { t } from "../../../../shared/i18n/language";

const TABS = [
  { id: "overview", label: t("Tổng quan") },
  { id: "amenities", label: t("Tiện ích") },
  { id: "location", label: t("Vị trí") },
  { id: "host", label: t("Thông tin liên hệ") },
] as const;

type RequestKind = "tour" | "contact";

/** FE-03 public detail of a listing: gallery, price, amenities, location and host. */
export function PropertyDetailPage() {
  const { id = "" } = useParams();
  const { user } = useAuth();
  const [property, setProperty] = useState<PropertyListingItem | null | undefined>(undefined);
  const [photo, setPhoto] = useState(0);
  const [request, setRequest] = useState<RequestKind | null>(null);

  useEffect(() => {
    let mounted = true;
    setProperty(undefined);
    setPhoto(0);
    fetchPropertyById(id).then((p) => mounted && setProperty(p ?? null));
    return () => {
      mounted = false;
    };
  }, [id]);

  const account = user ? { name: user.displayName, role: user.role } : undefined;

  if (property === undefined) {
    return (
      <Page account={account}>
        <div className="grid animate-pulse gap-6 lg:grid-cols-2">
          <div className="aspect-[4/3] rounded-2xl bg-slate-200" />
          <div className="space-y-3">
            <div className="h-8 w-2/3 rounded bg-slate-200" />
            <div className="h-5 w-1/3 rounded bg-slate-200" />
          </div>
        </div>
      </Page>
    );
  }

  if (property === null) {
    return (
      <Page account={account}>
        <div className="rounded-2xl border border-dashed border-slate-300 bg-white px-6 py-16 text-center">
          <p className="text-lg font-bold">{t("Tin đăng không tồn tại hoặc đã bị gỡ")}</p>
          <Link to="/properties" className="mt-4 inline-block rounded-lg bg-blue-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-blue-700">
            {t("Quay lại danh sách")}
          </Link>
        </div>
      </Page>
    );
  }

  const photos = property.gallery.length ? property.gallery : [property.image];

  return (
    <Page account={account} crumb={property.title}>
      <section className="grid gap-6 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:p-6 lg:grid-cols-[minmax(0,1.15fr)_minmax(0,1fr)]">
        {/* Gallery */}
        <div>
          <div className="relative aspect-[4/3] overflow-hidden rounded-xl bg-slate-100">
            <img src={photos[photo]} alt={property.title} className={PHOTO_CROP} />
            {property.featured && (
              <span className="absolute left-3 top-3 rounded-md bg-blue-600 px-2.5 py-1 text-xs font-semibold text-white">{t("Nổi bật")}</span>
            )}
          </div>
          {photos.length > 1 && (
            <div className="mt-3 grid grid-cols-4 gap-2">
              {photos.map((src, i) => (
                <button
                  key={src}
                  type="button"
                  onClick={() => setPhoto(i)}
                  aria-label={`Ảnh ${i + 1}`}
                  className={`aspect-[4/3] overflow-hidden rounded-lg border-2 ${i === photo ? "border-blue-600" : "border-transparent opacity-80 hover:opacity-100"}`}
                >
                  <img src={src} alt="" className={PHOTO_CROP} />
                </button>
              ))}
            </div>
          )}
        </div>

        {/* Summary */}
        <div className="flex flex-col gap-4">
          <div>
            <span className="text-xs font-semibold uppercase tracking-wide text-blue-600">{LISTING_KIND_LABEL[property.type]}</span>
            <h1 className="page-title mt-1">{property.title}</h1>
            <p className="mt-2 flex items-center gap-1.5 text-sm text-slate-500">
              <PinIcon className="h-4 w-4" />
              {property.address}, {property.district}, {property.city}
            </p>
          </div>
          <div>
            <p className="text-2xl font-bold text-blue-700">
              {formatVnd(property.price)}<span className="text-sm font-medium text-slate-500">{t("/tháng")}</span>
            </p>
            <p className="mt-1 text-xs text-slate-500">{t("Đặt cọc")} {formatVnd(property.deposit)}</p>
            <div className="mt-2">
              <Rating value={property.rating} count={property.reviewsCount} />
            </div>
          </div>
          <PropertySpecs property={property} large />
          <div className="flex flex-wrap gap-1.5">
            {property.amenities.map((a) => (
              <span key={a} className="rounded-md bg-blue-50 px-2.5 py-1 text-xs font-medium text-blue-700">{a}</span>
            ))}
          </div>
          <div className="mt-auto grid gap-2 sm:grid-cols-2">
            <button
              type="button"
              onClick={() => setRequest("tour")}
              className="rounded-lg bg-blue-600 px-4 py-3 text-sm font-semibold text-white shadow-sm hover:bg-blue-700"
            >
              {t("Đặt lịch xem phòng")}
            </button>
            <button
              type="button"
              onClick={() => setRequest("contact")}
              className="rounded-lg border border-blue-600 px-4 py-3 text-sm font-semibold text-blue-700 hover:bg-blue-50"
            >
              {t("Liên hệ")}
            </button>
          </div>
        </div>
      </section>

      <nav className="sticky top-16 z-10 mt-6 flex gap-1 overflow-x-auto rounded-xl border border-slate-200 bg-white p-1 shadow-sm" aria-label={t("Mục tin đăng")}>
        {TABS.map((tab) => (
          <a key={tab.id} href={`#${tab.id}`} className="whitespace-nowrap rounded-lg px-4 py-2 text-sm font-semibold text-slate-600 hover:bg-blue-50 hover:text-blue-700">
            {tab.label}
          </a>
        ))}
      </nav>

      <div className="mt-6 grid gap-6 lg:grid-cols-[minmax(0,1fr)_340px]">
        <div className="space-y-6">
          <Card id="overview" title={t("Mô tả")}>
            <p className="text-sm leading-relaxed text-slate-600">{property.description}</p>
            {property.miniHouseName && (
              <p className="mt-3 text-sm text-slate-500">
                {t("Thuộc toà nhà")} <span className="font-semibold text-slate-700">{property.miniHouseName}</span>
              </p>
            )}
          </Card>
          <Card id="amenities" title={t("Tiện ích nổi bật")}>
            <ul className="grid grid-cols-2 gap-3 sm:grid-cols-3">
              {property.amenities.map((a) => (
                <li key={a} className="flex items-center gap-2.5 text-sm text-slate-700">
                  <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-blue-50 text-blue-600">
                    <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.2} aria-hidden="true">
                      <path d="M5 12.5l4.5 4.5L19 7.5" />
                    </svg>
                  </span>
                  {a}
                </li>
              ))}
            </ul>
          </Card>
        </div>

        <div className="space-y-6">
          <Card id="location" title={t("Vị trí")}>
            <a
              href={`https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(`${property.address}, ${property.district}, ${property.city}`)}`}
              target="_blank"
              rel="noreferrer"
              className="group relative block aspect-[16/10] overflow-hidden rounded-xl bg-[linear-gradient(90deg,#e2e8f0_1px,transparent_1px),linear-gradient(#e2e8f0_1px,transparent_1px)] bg-[length:28px_28px] bg-blue-50/60"
            >
              <span className="absolute left-1/2 top-1/2 -translate-x-1/2 -translate-y-full text-blue-600">
                <PinIcon className="h-9 w-9" />
              </span>
              <span className="absolute bottom-3 right-3 rounded-md bg-white px-2.5 py-1 text-xs font-semibold text-blue-700 shadow-sm group-hover:underline">
                {t("Xem bản đồ ↗")}
              </span>
            </a>
            <p className="mt-3 text-xs text-slate-500">{property.address}, {property.district}, {property.city}</p>
          </Card>

          <Card id="host" title={t("Thông tin nhà cung cấp")}>
            <div className="flex items-center gap-3">
              <span className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-blue-100 text-base font-bold text-blue-700">
                {property.host.name.split(" ").pop()?.[0]}
              </span>
              <div className="min-w-0">
                <p className="truncate font-semibold text-slate-900">{property.host.name}</p>
                <p className={`text-xs font-medium ${property.host.verified ? "text-emerald-600" : "text-slate-400"}`}>
                  {property.host.verified ? t("✓ Đã xác thực") : t("Chưa xác thực")}
                </p>
                <Rating value={property.host.rating} count={property.host.reviewsCount} />
              </div>
            </div>
            <button
              type="button"
              onClick={() => setRequest("contact")}
              className="mt-4 w-full rounded-lg bg-blue-600 py-2.5 text-sm font-semibold text-white hover:bg-blue-700"
            >
              {t("Nhắn tin cho chủ nhà")}
            </button>
          </Card>
        </div>
      </div>

      {request && <RequestDialog kind={request} property={property} defaultName={user?.displayName} onClose={() => setRequest(null)} />}
    </Page>
  );
}

function Page({ account, crumb, children }: { account?: { name: string; role: string }; crumb?: string; children: ReactNode }) {
  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      <PublicHeader active="properties" account={account} />
      <main className="mx-auto max-w-7xl px-4 py-6 sm:px-6 lg:px-8">
        <nav className="mb-4 truncate text-xs text-slate-500" aria-label="Breadcrumb">
          <Link to="/" className="hover:text-blue-700">{t("Trang chủ")}</Link>
          <span className="mx-1.5">/</span>
          <Link to="/properties" className="hover:text-blue-700">{t("Nhà & Phòng")}</Link>
          {crumb && (
            <>
              <span className="mx-1.5">/</span>
              <span className="font-semibold text-slate-700">{crumb}</span>
            </>
          )}
        </nav>
        {children}
      </main>
      <PublicFooter />
    </div>
  );
}

function Card({ id, title, children }: { id: string; title: string; children: ReactNode }) {
  return (
    <section id={id} className="scroll-mt-32 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm sm:p-6">
      <h2 className="mb-4 text-base font-bold text-slate-900">{title}</h2>
      {children}
    </section>
  );
}

/**
 * Viewing / contact request. There is no booking API yet, so the request is only confirmed on screen;
 * wire it to the contract or notification feature when that endpoint exists.
 */
function RequestDialog({ kind, property, defaultName, onClose }: {
  kind: RequestKind;
  property: PropertyListingItem;
  defaultName?: string;
  onClose: () => void;
}) {
  const [sent, setSent] = useState(false);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  function submit(event: FormEvent) {
    event.preventDefault();
    setSent(true);
  }

  const input = "mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100";

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4" onMouseDown={onClose}>
      <div
        role="dialog"
        aria-modal="true"
        aria-label={kind === "tour" ? t("Đặt lịch xem phòng") : t("Liên hệ chủ nhà")}
        className="w-full max-w-md rounded-2xl bg-white p-6 shadow-xl"
        onMouseDown={(e) => e.stopPropagation()}
      >
        {sent ? (
          <div className="text-center">
            <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-full bg-emerald-50 text-emerald-600">
              <svg className="h-6 w-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5} aria-hidden="true"><path d="M5 12.5l4.5 4.5L19 7.5" /></svg>
            </div>
            <h2 className="mt-3 text-lg font-bold">{t("Đã gửi yêu cầu")}</h2>
            <p className="mt-1 text-sm text-slate-500">{property.host.name} {t("sẽ liên hệ lại với bạn sớm nhất.")}</p>
            <button type="button" onClick={onClose} className="mt-5 rounded-lg bg-blue-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-blue-700">
              {t("Đóng")}
            </button>
          </div>
        ) : (
          <form onSubmit={submit} className="space-y-3">
            <h2 className="text-lg font-bold">{kind === "tour" ? t("Đặt lịch xem phòng") : t("Liên hệ chủ nhà")}</h2>
            <p className="text-sm text-slate-500">{property.title}</p>
            <label className="block text-sm font-medium text-slate-700">
              {t("Họ và tên")}
              <input required defaultValue={defaultName} className={input} />
            </label>
            <label className="block text-sm font-medium text-slate-700">
              {t("Số điện thoại")}
              <input required type="tel" pattern="\+?\d{8,15}" placeholder="0901234567" className={input} />
            </label>
            {kind === "tour" ? (
              <label className="block text-sm font-medium text-slate-700">
                {t("Ngày muốn xem")}
                <input required type="date" min={new Date().toISOString().slice(0, 10)} className={input} />
              </label>
            ) : (
              <label className="block text-sm font-medium text-slate-700">
                {t("Lời nhắn")}
                <textarea required rows={3} defaultValue={t("Chào anh/chị, phòng này còn trống không ạ?")} className={input} />
              </label>
            )}
            <div className="flex justify-end gap-2 pt-2">
              <button type="button" onClick={onClose} className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50">
                {t("Huỷ")}
              </button>
              <button type="submit" className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700">
                {t("Gửi yêu cầu")}
              </button>
            </div>
          </form>
        )}
      </div>
    </div>
  );
}
