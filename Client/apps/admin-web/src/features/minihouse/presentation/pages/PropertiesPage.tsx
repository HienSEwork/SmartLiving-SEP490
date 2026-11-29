import { useEffect, useMemo, useState, type ReactNode } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { PublicFooter, PublicHeader } from "../../../../shared/ui/PublicChrome";
import { useAuth } from "../../../auth";
import { fetchPropertyListings } from "../../data/datasources/minihouseApi";
import {
  formatVnd,
  LISTING_KIND_LABEL,
  type ListingKind,
  type PropertyListingItem,
  type PropertySort,
} from "../../domain/entities/minihouse";
import { PHOTO_CROP, PinIcon, PropertySpecs, Rating } from "../components/PropertyCard";
import { t } from "../../../../shared/i18n/language";

const PRICE_MIN = 1_000_000;
const PRICE_MAX = 15_000_000;
const PRICE_STEP = 500_000;
const PAGE_SIZE = 4;
const COLLAPSED_OPTIONS = 5;

interface Filters {
  districts: string[];
  kinds: ListingKind[];
  maxPrice: number;
  amenities: string[];
}

const EMPTY_FILTERS: Filters = { districts: [], kinds: [], maxPrice: PRICE_MAX, amenities: [] };

/** Initial filters from the landing-page search (?district=&type=&max=&amenity=). */
function filtersFromUrl(params: URLSearchParams): Filters {
  const kind = params.get("type") as ListingKind | null;
  const max = Number(params.get("max"));
  return {
    districts: params.get("district") ? [params.get("district")!] : [],
    kinds: kind && kind in LISTING_KIND_LABEL ? [kind] : [],
    maxPrice: max >= PRICE_MIN && max <= PRICE_MAX ? max : PRICE_MAX,
    amenities: params.get("amenity") ? [params.get("amenity")!] : [],
  };
}

const toggle = <T,>(list: T[], value: T) => (list.includes(value) ? list.filter((v) => v !== value) : [...list, value]);

/** FE-03 public catalogue of Mini-Houses and rooms (SCR "Nhà & Phòng"). */
export function PropertiesPage() {
  const { user } = useAuth();
  const [searchParams, setSearchParams] = useSearchParams();
  const keyword = searchParams.get("q") ?? "";

  const [properties, setProperties] = useState<PropertyListingItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [draft, setDraft] = useState<Filters>(() => filtersFromUrl(searchParams));
  const [applied, setApplied] = useState<Filters>(draft);
  const [sortBy, setSortBy] = useState<PropertySort>("popular");
  const [page, setPage] = useState(1);
  const [favorites, setFavorites] = useState<Record<string, boolean>>({});
  const [filtersOpen, setFiltersOpen] = useState(false);

  useEffect(() => {
    let mounted = true;
    fetchPropertyListings().then((data) => {
      if (mounted) {
        setProperties(data);
        setLoading(false);
      }
    });
    return () => {
      mounted = false;
    };
  }, []);

  const districtOptions = useMemo(() => [...new Set(properties.map((p) => p.district))].sort(), [properties]);
  const amenityOptions = useMemo(() => [...new Set(properties.flatMap((p) => p.amenities))], [properties]);

  const results = useMemo(() => {
    const q = keyword.trim().toLowerCase();
    return properties
      .filter((p) => {
        if (q && ![p.title, p.address, p.district, p.city, p.miniHouseName ?? ""].some((v) => v.toLowerCase().includes(q))) return false;
        if (applied.districts.length && !applied.districts.includes(p.district)) return false;
        if (applied.kinds.length && !applied.kinds.includes(p.type)) return false;
        if (p.price > applied.maxPrice) return false;
        return applied.amenities.every((a) => p.amenities.includes(a));
      })
      .sort((a, b) => {
        if (sortBy === "price-asc") return a.price - b.price;
        if (sortBy === "price-desc") return b.price - a.price;
        if (sortBy === "area-desc") return b.area - a.area;
        return b.rating * b.reviewsCount - a.rating * a.reviewsCount;
      });
  }, [properties, keyword, applied, sortBy]);

  const pageCount = Math.max(1, Math.ceil(results.length / PAGE_SIZE));
  const currentPage = Math.min(page, pageCount);
  const visible = results.slice((currentPage - 1) * PAGE_SIZE, currentPage * PAGE_SIZE);

  function apply(next: Filters) {
    setApplied(next);
    setPage(1);
    setFiltersOpen(false);
  }

  function reset() {
    setDraft(EMPTY_FILTERS);
    apply(EMPTY_FILTERS);
    setSearchParams({});
  }

  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      <PublicHeader active="properties" account={user ? { name: user.displayName, role: user.role } : undefined} />

      <main className="mx-auto max-w-7xl px-4 py-6 sm:px-6 lg:px-8">
        <nav className="mb-4 text-xs text-slate-500" aria-label="Breadcrumb">
          <Link to="/" className="hover:text-blue-700">{t("Trang chủ")}</Link>
          <span className="mx-1.5">/</span>
          <span className="font-semibold text-slate-700">{t("Nhà & Phòng")}</span>
        </nav>

        <div className="grid gap-6 lg:grid-cols-[260px_minmax(0,1fr)]">
          {/* Filters */}
          <aside className={`${filtersOpen ? "block" : "hidden"} lg:block`}>
            <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm lg:sticky lg:top-24">
              <h2 className="text-base font-bold">{t("Bộ lọc")}</h2>

              <CheckGroup
                title={t("Khu vực")}
                options={districtOptions}
                selected={draft.districts}
                onToggle={(v) => setDraft((d) => ({ ...d, districts: toggle(d.districts, v) }))}
              />
              <CheckGroup
                title={t("Loại hình")}
                options={Object.keys(LISTING_KIND_LABEL)}
                label={(v) => LISTING_KIND_LABEL[v as ListingKind]}
                selected={draft.kinds}
                onToggle={(v) => setDraft((d) => ({ ...d, kinds: toggle(d.kinds, v as ListingKind) }))}
              />

              <fieldset className="mt-5">
                <legend className="text-sm font-semibold text-slate-800">{t("Giá thuê tối đa")}</legend>
                <div className="mt-2 flex justify-between text-xs text-slate-500">
                  <span>{formatVnd(PRICE_MIN)}</span>
                  <span className="font-semibold text-blue-700">{formatVnd(draft.maxPrice)}</span>
                </div>
                <input
                  type="range"
                  min={PRICE_MIN}
                  max={PRICE_MAX}
                  step={PRICE_STEP}
                  value={draft.maxPrice}
                  onChange={(e) => setDraft((d) => ({ ...d, maxPrice: Number(e.target.value) }))}
                  className="mt-2 w-full accent-blue-600"
                  aria-label={t("Giá thuê tối đa")}
                />
              </fieldset>

              <CheckGroup
                title={t("Tiện ích")}
                options={amenityOptions}
                selected={draft.amenities}
                onToggle={(v) => setDraft((d) => ({ ...d, amenities: toggle(d.amenities, v) }))}
              />

              <button
                type="button"
                onClick={() => apply(draft)}
                className="mt-6 w-full rounded-lg bg-blue-600 py-2.5 text-sm font-semibold text-white shadow-sm hover:bg-blue-700"
              >
                {t("Áp dụng")}
              </button>
              <button type="button" onClick={reset} className="mt-2 w-full py-2 text-sm font-semibold text-blue-700 hover:underline">
                {t("Đặt lại")}
              </button>
            </div>
          </aside>

          {/* Results */}
          <section aria-label={t("Kết quả tìm kiếm")}>
            <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
              <div className="flex flex-wrap items-center gap-2">
                <h1 className="text-lg font-bold">
                  {t("Tìm thấy")} {results.length} {t("kết quả")}
                </h1>
                {keyword && (
                  <button
                    type="button"
                    onClick={() => setSearchParams({})}
                    className="rounded-full bg-blue-50 px-3 py-1 text-xs font-semibold text-blue-700 hover:bg-blue-100"
                    title={t("Xoá từ khoá")}
                  >
                    “{keyword}” ✕
                  </button>
                )}
              </div>
              <div className="flex items-center gap-2">
                <button
                  type="button"
                  onClick={() => setFiltersOpen((v) => !v)}
                  className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm font-semibold text-slate-700 lg:hidden"
                >
                  {t("Bộ lọc")}
                </button>
                <label className="flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm">
                  <span className="text-slate-500">{t("Sắp xếp:")}</span>
                  <select
                    value={sortBy}
                    onChange={(e) => setSortBy(e.target.value as PropertySort)}
                    className="bg-transparent font-semibold text-slate-800 focus:outline-none"
                  >
                    <option value="popular">{t("Phổ biến")}</option>
                    <option value="price-asc">{t("Giá thấp đến cao")}</option>
                    <option value="price-desc">{t("Giá cao đến thấp")}</option>
                    <option value="area-desc">{t("Diện tích lớn nhất")}</option>
                  </select>
                </label>
              </div>
            </div>

            {loading ? (
              <div className="space-y-4">
                {[1, 2, 3].map((i) => (
                  <div key={i} className="h-44 animate-pulse rounded-2xl border border-slate-200 bg-white" />
                ))}
              </div>
            ) : visible.length === 0 ? (
              <div className="rounded-2xl border border-dashed border-slate-300 bg-white px-6 py-16 text-center">
                <p className="text-base font-bold">{t("Không tìm thấy nhà hoặc phòng phù hợp")}</p>
                <p className="mt-1 text-sm text-slate-500">{t("Hãy thử bỏ bớt bộ lọc hoặc tăng mức giá tối đa.")}</p>
                <button type="button" onClick={reset} className="mt-5 rounded-lg bg-blue-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-blue-700">
                  {t("Đặt lại bộ lọc")}
                </button>
              </div>
            ) : (
              <ul className="space-y-4">
                {visible.map((property) => (
                  <li key={property.id}>
                    <ListingRow
                      property={property}
                      favorite={!!favorites[property.id]}
                      onFavorite={() => setFavorites((f) => ({ ...f, [property.id]: !f[property.id] }))}
                    />
                  </li>
                ))}
              </ul>
            )}

            {pageCount > 1 && (
              <nav className="mt-6 flex items-center justify-center gap-1.5" aria-label={t("Phân trang")}>
                <PageButton disabled={currentPage === 1} onClick={() => setPage(currentPage - 1)} label={t("Trang trước")}>‹</PageButton>
                {Array.from({ length: pageCount }, (_, i) => i + 1).map((n) => (
                  <PageButton key={n} active={n === currentPage} onClick={() => setPage(n)} label={`Trang ${n}`}>{n}</PageButton>
                ))}
                <PageButton disabled={currentPage === pageCount} onClick={() => setPage(currentPage + 1)} label="Trang sau">›</PageButton>
              </nav>
            )}
          </section>
        </div>
      </main>

      <PublicFooter />
    </div>
  );
}

function CheckGroup({ title, options, selected, onToggle, label = (v) => v }: {
  title: string;
  options: string[];
  selected: string[];
  onToggle: (value: string) => void;
  label?: (value: string) => string;
}) {
  const [expanded, setExpanded] = useState(false);
  const shown = expanded ? options : options.slice(0, COLLAPSED_OPTIONS);
  return (
    <fieldset className="mt-5">
      <legend className="text-sm font-semibold text-slate-800">{title}</legend>
      <div className="mt-2 space-y-2">
        {shown.map((option) => (
          <label key={option} className="flex cursor-pointer items-center gap-2.5 text-sm text-slate-600 hover:text-slate-900">
            <input
              type="checkbox"
              checked={selected.includes(option)}
              onChange={() => onToggle(option)}
              className="h-4 w-4 rounded border-slate-300 accent-blue-600"
            />
            {label(option)}
          </label>
        ))}
      </div>
      {options.length > COLLAPSED_OPTIONS && (
        <button type="button" onClick={() => setExpanded((v) => !v)} className="mt-2 text-xs font-semibold text-blue-700 hover:underline">
          {expanded ? t("Thu gọn") : t("Xem thêm")}
        </button>
      )}
    </fieldset>
  );
}

function ListingRow({ property, favorite, onFavorite }: { property: PropertyListingItem; favorite: boolean; onFavorite: () => void }) {
  return (
    <article className="relative flex flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm transition hover:border-blue-200 hover:shadow-md sm:flex-row">
      <Link to={`/properties/${property.id}`} className="block aspect-[16/10] shrink-0 overflow-hidden bg-slate-100 sm:aspect-auto sm:w-60">
        <img src={property.image} alt={property.title} loading="lazy" className={`${PHOTO_CROP} transition duration-500 hover:scale-[1.42]`} />
      </Link>
      <div className="flex min-w-0 flex-1 flex-col gap-2 p-4 sm:p-5">
        <div className="flex items-start justify-between gap-3 pr-8">
          <Link to={`/properties/${property.id}`} className="min-w-0">
            <span className="text-[11px] font-semibold uppercase tracking-wide text-blue-600">{LISTING_KIND_LABEL[property.type]}</span>
            <h2 className="truncate text-base font-bold text-slate-900 hover:text-blue-700">{property.title}</h2>
          </Link>
          <Rating value={property.rating} count={property.reviewsCount} />
        </div>
        <p className="flex items-center gap-1 text-xs text-slate-500">
          <PinIcon />
          <span className="truncate">{property.district}, {property.city}</span>
        </p>
        <p className="text-lg font-bold text-blue-700">
          {formatVnd(property.price)}<span className="text-xs font-medium text-slate-500">{t("/tháng")}</span>
        </p>
        <PropertySpecs property={property} />
        <div className="flex flex-wrap gap-1.5">
          {property.amenities.slice(0, 3).map((a) => (
            <span key={a} className="rounded-md bg-slate-100 px-2 py-0.5 text-[11px] font-medium text-slate-600">{a}</span>
          ))}
        </div>
      </div>
      <button
        type="button"
        onClick={onFavorite}
        aria-pressed={favorite}
        aria-label={favorite ? t("Bỏ lưu") : t("Lưu tin")}
        className={`absolute right-3 top-3 flex h-8 w-8 items-center justify-center rounded-full bg-white/90 shadow-sm sm:right-4 sm:top-4 ${favorite ? "text-rose-500" : "text-slate-400 hover:text-rose-500"}`}
      >
        <svg className="h-4 w-4" viewBox="0 0 24 24" fill={favorite ? "currentColor" : "none"} stroke="currentColor" strokeWidth={2} aria-hidden="true">
          <path d="M20.8 4.6a5.5 5.5 0 00-7.8 0L12 5.7l-1-1.1a5.5 5.5 0 00-7.8 7.8l1 1.1L12 21.2l7.8-7.7 1-1.1a5.5 5.5 0 000-7.8z" />
        </svg>
      </button>
    </article>
  );
}

function PageButton({ children, onClick, active = false, disabled = false, label }: {
  children: ReactNode;
  onClick: () => void;
  active?: boolean;
  disabled?: boolean;
  label: string;
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      disabled={disabled}
      aria-label={label}
      aria-current={active ? "page" : undefined}
      className={`h-9 min-w-9 rounded-lg px-3 text-sm font-semibold transition disabled:cursor-not-allowed disabled:opacity-40 ${
        active ? "bg-blue-600 text-white" : "border border-slate-200 bg-white text-slate-700 hover:border-blue-300"
      }`}
    >
      {children}
    </button>
  );
}
