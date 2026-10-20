import { useEffect, useMemo, useState, type FormEvent, type ReactNode } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useAuth } from "../features/auth";
import {
  fetchPropertyListings,
  formatVnd,
  LISTING_KIND_LABEL,
  PropertyCard,
  type ListingKind,
  type PropertyListingItem,
} from "../features/minihouse";
import { PublicFooter, PublicHeader } from "../shared/ui/PublicChrome";

const PRICE_OPTIONS = [3_000_000, 5_000_000, 8_000_000, 15_000_000];

const SERVICES: { title: string; text: string; to: string; icon: ReactNode }[] = [
  {
    title: "Phòng & Nhà",
    text: "Đa dạng lựa chọn",
    to: "/properties",
    icon: <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5h-15A1.5 1.5 0 013 20zM9.5 21.5v-6h5v6" />,
  },
  {
    title: "Tiện ích",
    text: "Điện nước, internet...",
    to: "/register",
    icon: <path d="M13 2L4 14h7l-1 8 9-12h-7z" />,
  },
  {
    title: "Dịch vụ",
    text: "Sửa chữa, vệ sinh...",
    to: "/register",
    icon: <path d="M14.7 6.3a4 4 0 00-5.4 5.4L3 18l3 3 6.3-6.3a4 4 0 005.4-5.4l-2.6 2.6-2.4-.6-.6-2.4z" />,
  },
  {
    title: "Hợp đồng",
    text: "Minh bạch, rõ ràng",
    to: "/register",
    icon: <path d="M14 2H6a2 2 0 00-2 2v16a2 2 0 002 2h12a2 2 0 002-2V8zM14 2v6h6M8 13h8M8 17h5" />,
  },
  {
    title: "Hỗ trợ 24/7",
    text: "Luôn đồng hành",
    to: "/#contact",
    icon: <path d="M3 18v-6a9 9 0 0118 0v6M21 19a2 2 0 01-2 2h-1v-6h3zM3 19a2 2 0 002 2h1v-6H3z" />,
  },
];

export function LandingPage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [listings, setListings] = useState<PropertyListingItem[]>([]);
  const [district, setDistrict] = useState("");
  const [kind, setKind] = useState("");
  const [maxPrice, setMaxPrice] = useState("");
  const [amenity, setAmenity] = useState("");

  useEffect(() => {
    let mounted = true;
    fetchPropertyListings().then((data) => mounted && setListings(data));
    return () => {
      mounted = false;
    };
  }, []);

  const districts = useMemo(() => [...new Set(listings.map((p) => p.district))].sort(), [listings]);
  const amenities = useMemo(() => [...new Set(listings.flatMap((p) => p.amenities))], [listings]);
  const featured = useMemo(() => [...listings].sort((a, b) => Number(!!b.featured) - Number(!!a.featured)).slice(0, 4), [listings]);

  function onSearch(event: FormEvent) {
    event.preventDefault();
    const params = new URLSearchParams();
    if (district) params.set("district", district);
    if (kind) params.set("type", kind);
    if (maxPrice) params.set("max", maxPrice);
    if (amenity) params.set("amenity", amenity);
    const qs = params.toString();
    navigate(qs ? `/properties?${qs}` : "/properties");
  }

  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      <PublicHeader active="home" account={user ? { name: user.displayName, role: user.role } : undefined} />

      {/* Hero */}
      <section className="relative overflow-hidden bg-[#0B1B3F]">
        <img src="/assets/editorial-villa.jpg" alt="" className="absolute inset-0 h-full w-full object-cover" />
        <div className="absolute inset-0 bg-gradient-to-r from-[#0B1B3F] via-[#0B1B3F]/85 to-blue-900/20" />
        <div className="relative mx-auto max-w-7xl px-4 pb-20 pt-14 sm:px-6 lg:px-8 lg:pb-28 lg:pt-20">
          <span className="inline-block rounded-full bg-white/10 px-3 py-1 text-xs font-semibold text-blue-100 ring-1 ring-white/20">
            Nền tảng quản lý nhà trọ thông minh
          </span>
          <h1 className="mt-4 max-w-xl text-3xl font-extrabold leading-tight text-white sm:text-4xl lg:text-5xl">
            Tìm kiếm phòng trọ, căn hộ phù hợp với bạn
          </h1>
          <p className="mt-4 max-w-lg text-sm leading-relaxed text-blue-100/90 sm:text-base">
            Không chỉ là nơi ở, SmartLiving mang đến cho bạn một cuộc sống tiện nghi và an toàn hơn.
          </p>

          <form
            onSubmit={onSearch}
            className="mt-8 grid max-w-4xl gap-2 rounded-2xl bg-white p-3 shadow-xl sm:grid-cols-2 lg:grid-cols-[repeat(4,minmax(0,1fr))_auto]"
          >
            <SearchSelect label="Khu vực" value={district} onChange={setDistrict} placeholder="Chọn khu vực"
              options={districts.map((d) => [d, d])} />
            <SearchSelect label="Loại hình" value={kind} onChange={setKind} placeholder="Tất cả"
              options={(Object.keys(LISTING_KIND_LABEL) as ListingKind[]).map((k) => [k, LISTING_KIND_LABEL[k]])} />
            <SearchSelect label="Giá thuê" value={maxPrice} onChange={setMaxPrice} placeholder="Tất cả"
              options={PRICE_OPTIONS.map((p) => [String(p), `Dưới ${formatVnd(p)}`])} />
            <SearchSelect label="Tiện ích" value={amenity} onChange={setAmenity} placeholder="Chọn tiện ích"
              options={amenities.map((a) => [a, a])} />
            <button type="submit" className="flex items-center justify-center gap-2 rounded-xl bg-blue-600 px-6 py-3 text-sm font-semibold text-white hover:bg-blue-700 sm:col-span-2 lg:col-span-1">
              <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.2} aria-hidden="true">
                <circle cx="11" cy="11" r="7" />
                <path d="M21 21l-4.3-4.3" />
              </svg>
              Tìm kiếm
            </button>
          </form>
        </div>
      </section>

      {/* Services */}
      <section id="services" className="relative z-10 mx-auto -mt-10 max-w-7xl scroll-mt-24 px-4 sm:px-6 lg:px-8">
        <div className="grid grid-cols-2 gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:grid-cols-3 lg:grid-cols-5">
          {SERVICES.map((s) => (
            <a key={s.title} href={s.to} className="flex items-center gap-3 rounded-xl p-3 transition hover:bg-blue-50">
              <span className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-blue-50 text-blue-600">
                <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                  {s.icon}
                </svg>
              </span>
              <span className="min-w-0">
                <span className="block text-sm font-bold text-slate-900">{s.title}</span>
                <span className="block truncate text-xs text-slate-500">{s.text}</span>
              </span>
            </a>
          ))}
        </div>
      </section>

      {/* Featured */}
      <section className="mx-auto max-w-7xl px-4 py-12 sm:px-6 lg:px-8">
        <div className="mb-5 flex items-end justify-between gap-4">
          <h2 className="text-xl font-bold sm:text-2xl">Nhà & phòng nổi bật</h2>
          <Link to="/properties" className="text-sm font-semibold text-blue-700 hover:underline">
            Xem tất cả →
          </Link>
        </div>
        <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
          {featured.length
            ? featured.map((p) => <PropertyCard key={p.id} property={p} />)
            : [1, 2, 3, 4].map((i) => <div key={i} className="h-80 animate-pulse rounded-2xl border border-slate-200 bg-white" />)}
        </div>
      </section>

      {/* Management banner */}
      <section id="about" className="mx-auto max-w-7xl scroll-mt-24 px-4 pb-14 sm:px-6 lg:px-8">
        <div className="relative overflow-hidden rounded-3xl bg-gradient-to-r from-blue-800 to-blue-600 px-6 py-10 sm:px-10">
          <img src="/assets/editorial-villa.jpg" alt="" className="absolute inset-y-0 right-0 hidden h-full w-1/2 object-cover opacity-25 md:block" />
          <div className="relative grid items-center gap-8 md:grid-cols-[minmax(0,1fr)_auto]">
            <div>
              <h2 className="text-2xl font-bold text-white sm:text-3xl">Dịch vụ quản lý chuyên nghiệp</h2>
              <p className="mt-2 max-w-md text-sm text-blue-100">
                Giải pháp toàn diện cho chủ nhà và cư dân: quản lý toà nhà, phòng, hợp đồng, hoá đơn và bảo trì trên một nền tảng.
              </p>
              <Link to="/register" className="mt-6 inline-flex items-center gap-2 rounded-full bg-white px-5 py-2.5 text-sm font-semibold text-blue-700 hover:bg-blue-50">
                Đăng ký làm chủ nhà →
              </Link>
            </div>
            <dl className="grid grid-cols-3 gap-6 text-white">
              <Stat value={`${listings.length}+`} label="Nhà & phòng" />
              <Stat value={`${districts.length}`} label="Khu vực" />
              <Stat value="24/7" label="Hỗ trợ" />
            </dl>
          </div>
        </div>
      </section>

      <PublicFooter />
    </div>
  );
}

function SearchSelect({ label, value, onChange, placeholder, options }: {
  label: string;
  value: string;
  onChange: (value: string) => void;
  placeholder: string;
  options: [string, string][];
}) {
  return (
    <label className="block rounded-xl px-3 py-2 hover:bg-slate-50 focus-within:bg-slate-50">
      <span className="block text-[11px] font-semibold uppercase tracking-wide text-slate-400">{label}</span>
      <select
        value={value}
        onChange={(e) => onChange(e.target.value)}
        className="mt-0.5 w-full cursor-pointer bg-transparent text-sm font-semibold text-slate-800 focus:outline-none"
      >
        <option value="">{placeholder}</option>
        {options.map(([v, text]) => (
          <option key={v} value={v}>{text}</option>
        ))}
      </select>
    </label>
  );
}

function Stat({ value, label }: { value: string; label: string }) {
  return (
    <div className="text-center">
      <dt className="sr-only">{label}</dt>
      <dd className="text-2xl font-extrabold sm:text-3xl">{value}</dd>
      <dd className="mt-1 text-xs text-blue-100">{label}</dd>
    </div>
  );
}
