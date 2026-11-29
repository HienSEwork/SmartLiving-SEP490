import { Link } from "react-router-dom";
import { formatVnd, LISTING_KIND_LABEL, type PropertyListingItem } from "../../domain/entities/minihouse";
import { t } from "../../../../shared/i18n/language";

const icon = {
  className: "h-4 w-4 shrink-0",
  viewBox: "0 0 24 24",
  fill: "none",
  stroke: "currentColor",
  strokeWidth: 1.8,
  strokeLinecap: "round" as const,
  strokeLinejoin: "round" as const,
  "aria-hidden": true,
};

/**
 * The showcase photos in /assets/properties carry a baked-in label and heart icon in their top band;
 * zooming from the bottom edge keeps them out of frame.
 */
export const PHOTO_CROP = "h-full w-full origin-bottom scale-[1.35] object-cover";

export function PinIcon({ className = "h-3.5 w-3.5" }: { className?: string }) {
  return (
    <svg {...icon} className={`${className} shrink-0`}>
      <path d="M12 21s-7-6.2-7-11a7 7 0 1114 0c0 4.8-7 11-7 11z" />
      <circle cx="12" cy="10" r="2.5" />
    </svg>
  );
}

/** Area, bedrooms and bathrooms row: "25m² · 1PN · 1WC". */
export function PropertySpecs({ property, large = false }: { property: PropertyListingItem; large?: boolean }) {
  const item = large
    ? "flex items-center gap-2 rounded-lg border border-slate-200 px-3 py-2 text-sm font-semibold text-slate-700"
    : "flex items-center gap-1.5 text-xs text-slate-500";
  return (
    <div className={`flex flex-wrap items-center ${large ? "gap-2" : "gap-4"}`}>
      <span className={item}>
        <svg {...icon}><rect x="4" y="4" width="16" height="16" rx="2" /><path d="M4 10h16M10 20V10" /></svg>
        {property.area}m²
      </span>
      <span className={item}>
        <svg {...icon}><path d="M3 18v-6a2 2 0 012-2h14a2 2 0 012 2v6M3 15h18M6 10V7a1 1 0 011-1h4a1 1 0 011 1v3" /></svg>
        {property.beds}PN
      </span>
      <span className={item}>
        <svg {...icon}><path d="M4 12h16v3a4 4 0 01-4 4H8a4 4 0 01-4-4v-3zM6 12V6a2 2 0 014 0" /></svg>
        {property.baths}WC
      </span>
    </div>
  );
}

export function Rating({ value, count }: { value: number; count: number }) {
  return (
    <span className="inline-flex items-center gap-1 text-xs font-semibold text-slate-700">
      <svg className="h-3.5 w-3.5 text-amber-400" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
        <path d="M12 2.5l2.9 6 6.6.9-4.8 4.6 1.2 6.5L12 17.4l-5.9 3.1 1.2-6.5L2.5 9.4l6.6-.9z" />
      </svg>
      {value.toFixed(1)} <span className="font-normal text-slate-400">({count})</span>
    </span>
  );
}

/** Vertical card used on the landing page grid. */
export function PropertyCard({ property }: { property: PropertyListingItem }) {
  return (
    <Link
      to={`/properties/${property.id}`}
      className="group flex flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm transition hover:-translate-y-0.5 hover:border-blue-200 hover:shadow-md"
    >
      <div className="relative aspect-[4/3] overflow-hidden bg-slate-100">
        <img src={property.image} alt={property.title} loading="lazy" className={`${PHOTO_CROP} transition duration-500 group-hover:scale-[1.42]`} />
        <span className="absolute left-3 top-3 rounded-md bg-blue-600 px-2 py-0.5 text-[11px] font-semibold text-white">
          {LISTING_KIND_LABEL[property.type]}
        </span>
      </div>
      <div className="flex flex-1 flex-col p-4">
        <h3 className="truncate text-[15px] font-bold text-slate-900 group-hover:text-blue-700">{property.title}</h3>
        <p className="mt-1 flex items-center gap-1 text-xs text-slate-500">
          <PinIcon />
          <span className="truncate">{property.district}, {property.city}</span>
        </p>
        <p className="mb-3 mt-2 text-base font-bold text-blue-700">
          {formatVnd(property.price)}<span className="text-xs font-medium text-slate-500">{t("/tháng")}</span>
        </p>
        <div className="mt-auto border-t border-slate-100 pt-3">
          <PropertySpecs property={property} />
        </div>
      </div>
    </Link>
  );
}
