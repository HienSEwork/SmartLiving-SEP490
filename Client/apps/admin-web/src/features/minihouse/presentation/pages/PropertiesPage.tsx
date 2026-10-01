import { useEffect, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { fetchPropertyListings } from "../../data/datasources/minihouseApi";
import type { PropertyListingItem, PropertyType } from "../../domain/entities/minihouse";

export function PropertiesPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const [properties, setProperties] = useState<PropertyListingItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [favorites, setFavorites] = useState<Record<string, boolean>>({});
  const [selectedProperty, setSelectedProperty] = useState<PropertyListingItem | null>(null);
  const [tourBookedSuccess, setTourBookedSuccess] = useState(false);

  // Filter states initialized from URL query params
  const [keyword, setKeyword] = useState(searchParams.get("location") ?? "");
  const [cityFilter, setCityFilter] = useState("all");
  const [typeFilter, setTypeFilter] = useState<PropertyType>(
    (searchParams.get("type") as PropertyType) ?? "all"
  );
  const [priceTier, setPriceTier] = useState<"all" | "under300" | "300to500" | "above500">("all");
  const [bedsFilter, setBedsFilter] = useState(searchParams.get("guests") ?? "all");
  const [selectedAmenities, setSelectedAmenities] = useState<string[]>([]);
  const [sortBy, setSortBy] = useState<"recommended" | "price-asc" | "price-desc" | "eco">("recommended");

  // Load properties
  useEffect(() => {
    let mounted = true;
    setLoading(true);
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

  const toggleFavorite = (id: string, e?: React.MouseEvent) => {
    if (e) e.stopPropagation();
    setFavorites((prev) => ({ ...prev, [id]: !prev[id] }));
  };

  const favoriteCount = Object.values(favorites).filter(Boolean).length;

  const toggleAmenity = (amenity: string) => {
    setSelectedAmenities((prev) =>
      prev.includes(amenity) ? prev.filter((a) => a !== amenity) : [...prev, amenity]
    );
  };

  // Filtered and sorted listings
  const filteredProperties = useMemo(() => {
    return properties
      .filter((p) => {
        // Keyword / location
        if (keyword.trim()) {
          const q = keyword.toLowerCase();
          const matchTitle = p.title.toLowerCase().includes(q);
          const matchAddress = p.address.toLowerCase().includes(q);
          const matchCity = p.city.toLowerCase().includes(q);
          const matchDistrict = p.district.toLowerCase().includes(q);
          if (!matchTitle && !matchAddress && !matchCity && !matchDistrict) return false;
        }

        // City filter
        if (cityFilter !== "all" && p.city.toLowerCase() !== cityFilter.toLowerCase()) {
          return false;
        }

        // Type filter
        if (typeFilter !== "all") {
          if (typeFilter === "minihouse" && p.type !== "Mini-house") return false;
          if (typeFilter === "room" && p.type !== "Room") return false;
          if (typeFilter === "apartment" && p.type !== "Apartment") return false;
        }

        // Price tier
        if (priceTier === "under300" && p.price >= 300) return false;
        if (priceTier === "300to500" && (p.price < 300 || p.price > 500)) return false;
        if (priceTier === "above500" && p.price <= 500) return false;

        // Beds filter
        if (bedsFilter !== "all" && bedsFilter !== "1") {
          const numBeds = parseInt(bedsFilter, 10);
          if (!isNaN(numBeds) && p.beds < numBeds) return false;
        }

        // Amenities
        if (selectedAmenities.length > 0) {
          const hasAllAmenities = selectedAmenities.every((a) => p.amenities.includes(a));
          if (!hasAllAmenities) return false;
        }

        return true;
      })
      .sort((a, b) => {
        if (sortBy === "price-asc") return a.price - b.price;
        if (sortBy === "price-desc") return b.price - a.price;
        if (sortBy === "eco") return b.ecoScore - a.ecoScore;
        return b.rating - a.rating;
      });
  }, [properties, keyword, cityFilter, typeFilter, priceTier, bedsFilter, selectedAmenities, sortBy]);

  const allAmenitiesList = [
    "Solar Power",
    "Green Balcony",
    "Air Conditioning",
    "High-speed Wifi",
    "Swimming Pool",
    "Smart Lock",
    "Kitchenette",
    "Dedicated Workspace",
  ];

  return (
    <div className="min-h-screen bg-[#F8FBF9] text-[#123B35] font-sans antialiased selection:bg-[#DDF3E9] selection:text-[#123B35]">
      {/* ━━━━━━━━━━━━━━━━━━━━
          HEADER / NAVIGATION
          ━━━━━━━━━━━━━━━━━━━━ */}
      <header className="sticky top-0 z-40 h-[72px] sm:h-[76px] w-full border-b border-[#EAEFEA] bg-white transition-all shadow-[0_1px_3px_rgba(0,0,0,0.02)]">
        <div className="mx-auto flex h-full max-w-[1360px] items-center justify-between px-6 sm:px-10 lg:px-12">
          {/* Logo */}
          <Link to="/" className="flex items-center gap-2.5 group">
            <div className="text-[#126B57] transition-transform duration-300 group-hover:scale-105">
              <svg className="h-7 w-7" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
                <path d="M12 9c-2 2-2 4 0 6 2-2 2-4 0-6z" fill="#20B982" stroke="none" />
              </svg>
            </div>
            <div>
              <span className="text-[21px] font-extrabold tracking-tight text-[#123B35]">SmartLiving</span>
              <p className="text-[9px] font-bold tracking-[0.2em] text-[#8F9CA9] uppercase -mt-0.5">
                BETTER HOMES. BRIGHTER LIVES.
              </p>
            </div>
          </Link>

          {/* Navigation */}
          <nav className="hidden items-center gap-9 md:flex text-[14px]">
            <Link to="/" className="font-medium text-[#60758A] transition-colors hover:text-[#126B57]">
              Home
            </Link>
            <Link to="/properties" className="relative font-semibold text-[#126B57] py-1">
              Properties
              <span className="absolute -bottom-1 left-0 h-[2.5px] w-full bg-[#126B57] rounded-full" />
            </Link>
            <a href="/#lifestyle" className="font-medium text-[#60758A] transition-colors hover:text-[#126B57]">
              About Us
            </a>
            <a href="/#contact" className="font-medium text-[#60758A] transition-colors hover:text-[#126B57]">
              Contact
            </a>
          </nav>

          {/* Actions */}
          <div className="flex items-center gap-3 sm:gap-4">
            {/* Wishlist Heart */}
            <div className="relative flex h-9 w-9 items-center justify-center rounded-full text-[#4B6358] hover:bg-[#F4F8F2] hover:text-rose-500 transition-colors cursor-pointer" title="Saved properties">
              <svg className="h-[18px] w-[18px]" viewBox="0 0 24 24" fill={favoriteCount > 0 ? "#e11d48" : "none"} stroke={favoriteCount > 0 ? "#e11d48" : "currentColor"} strokeWidth={2}>
                <path d="M20.84 4.61a5.5 5.5 0 00-7.78 0L12 5.67l-1.06-1.06a5.5 5.5 0 00-7.78 7.78l1.06 1.06L12 21.23l7.78-7.78 1.06-1.06a5.5 5.5 0 000-7.78z" />
              </svg>
              {favoriteCount > 0 && (
                <span className="absolute top-1.5 right-1.5 flex h-3.5 w-3.5 items-center justify-center rounded-full bg-rose-500 text-[9px] font-bold text-white ring-2 ring-white">
                  {favoriteCount}
                </span>
              )}
            </div>

            {/* Login & Register */}
            <Link
              to="/login"
              className="rounded-full border border-slate-300 px-5 py-2 text-xs font-semibold text-[#123B35] transition-all hover:border-[#126B57] hover:text-[#126B57]"
            >
              Login
            </Link>
            <Link
              to="/register"
              className="rounded-full bg-[#126B57] px-6 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#0e5a49] hover:shadow active:scale-[0.98]"
            >
              Get Started
            </Link>
          </div>
        </div>
      </header>

      {/* ━━━━━━━━━━━━━━━━━━━━
          DISCOVERY HERO & FILTER TOOLBAR
          ━━━━━━━━━━━━━━━━━━━━ */}
      <section className="border-b border-[#E1E9E6] bg-white py-10 shadow-sm">
        <div className="mx-auto max-w-[1360px] px-6 sm:px-10 lg:px-12">
          {/* Header Title */}
          <div className="max-w-2xl mb-8">
            <span className="text-xs font-bold uppercase tracking-widest text-[#126B57]">
              Verified Eco-Living Catalog
            </span>
            <h1 className="font-serif text-3xl sm:text-4xl font-bold tracking-tight text-[#123B35] mt-1">
              Find Your Sustainable Sanctuary
            </h1>
            <p className="mt-2 text-sm text-[#60758A] leading-relaxed">
              Explore handpicked mini-houses, sunlit rooms and green apartments verified for energy efficiency, comfort and transparent pricing.
            </p>
          </div>

          {/* Filter Bar Pills Container */}
          <div className="rounded-2xl border border-[#E1E9E6] bg-[#F8FBF9] p-4 shadow-soft">
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-5">
              {/* 1. Keyword / Location */}
              <div className="flex items-center gap-2.5 rounded-xl border border-slate-200 bg-white px-3.5 py-2 shadow-xs focus-within:border-[#126B57] focus-within:ring-1 focus-within:ring-[#126B57]">
                <svg className="h-4 w-4 text-[#126B57] shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                  <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" />
                  <circle cx="12" cy="10" r="3" />
                </svg>
                <div className="min-w-0 flex-1">
                  <label className="block text-[10px] font-bold uppercase tracking-wider text-[#8F9CA9]">Location</label>
                  <input
                    type="text"
                    value={keyword}
                    onChange={(e) => setKeyword(e.target.value)}
                    placeholder="Search city, district..."
                    className="w-full border-0 bg-transparent p-0 text-xs font-semibold text-[#123B35] placeholder-slate-400 focus:outline-none focus:ring-0"
                  />
                </div>
              </div>

              {/* 2. City Dropdown */}
              <div className="flex items-center gap-2.5 rounded-xl border border-slate-200 bg-white px-3.5 py-2 shadow-xs">
                <div className="min-w-0 flex-1">
                  <label className="block text-[10px] font-bold uppercase tracking-wider text-[#8F9CA9]">City</label>
                  <select
                    value={cityFilter}
                    onChange={(e) => setCityFilter(e.target.value)}
                    className="w-full border-0 bg-transparent p-0 text-xs font-semibold text-[#123B35] focus:outline-none focus:ring-0 cursor-pointer"
                  >
                    <option value="all">All Cities</option>
                    <option value="da nang">Da Nang</option>
                    <option value="ho chi minh city">Ho Chi Minh City</option>
                    <option value="hanoi">Hanoi</option>
                  </select>
                </div>
              </div>

              {/* 3. Property Type */}
              <div className="flex items-center gap-2.5 rounded-xl border border-slate-200 bg-white px-3.5 py-2 shadow-xs">
                <div className="min-w-0 flex-1">
                  <label className="block text-[10px] font-bold uppercase tracking-wider text-[#8F9CA9]">Property Type</label>
                  <select
                    value={typeFilter}
                    onChange={(e) => setTypeFilter(e.target.value as PropertyType)}
                    className="w-full border-0 bg-transparent p-0 text-xs font-semibold text-[#123B35] focus:outline-none focus:ring-0 cursor-pointer"
                  >
                    <option value="all">All Types</option>
                    <option value="minihouse">Mini-house</option>
                    <option value="room">Room</option>
                    <option value="apartment">Apartment</option>
                  </select>
                </div>
              </div>

              {/* 4. Price Tier */}
              <div className="flex items-center gap-2.5 rounded-xl border border-slate-200 bg-white px-3.5 py-2 shadow-xs">
                <div className="min-w-0 flex-1">
                  <label className="block text-[10px] font-bold uppercase tracking-wider text-[#8F9CA9]">Monthly Rent</label>
                  <select
                    value={priceTier}
                    onChange={(e) => setPriceTier(e.target.value as any)}
                    className="w-full border-0 bg-transparent p-0 text-xs font-semibold text-[#123B35] focus:outline-none focus:ring-0 cursor-pointer"
                  >
                    <option value="all">Any Price</option>
                    <option value="under300">Under $300</option>
                    <option value="300to500">$300 - $500</option>
                    <option value="above500">Above $500</option>
                  </select>
                </div>
              </div>

              {/* 5. Bedrooms / Capacity */}
              <div className="flex items-center gap-2.5 rounded-xl border border-slate-200 bg-white px-3.5 py-2 shadow-xs">
                <div className="min-w-0 flex-1">
                  <label className="block text-[10px] font-bold uppercase tracking-wider text-[#8F9CA9]">Bedrooms</label>
                  <select
                    value={bedsFilter}
                    onChange={(e) => setBedsFilter(e.target.value)}
                    className="w-full border-0 bg-transparent p-0 text-xs font-semibold text-[#123B35] focus:outline-none focus:ring-0 cursor-pointer"
                  >
                    <option value="all">Any Capacity</option>
                    <option value="1">1+ Bedroom</option>
                    <option value="2">2+ Bedrooms</option>
                    <option value="3">3+ Bedrooms</option>
                  </select>
                </div>
              </div>
            </div>

            {/* Quick Amenity Tags */}
            <div className="mt-3.5 flex flex-wrap items-center gap-2 pt-2 border-t border-[#E1E9E6]/60">
              <span className="text-[11px] font-bold text-[#60758A] mr-1">Eco & Living Features:</span>
              {allAmenitiesList.map((amenity) => {
                const active = selectedAmenities.includes(amenity);
                return (
                  <button
                    key={amenity}
                    type="button"
                    onClick={() => toggleAmenity(amenity)}
                    className={`rounded-full px-3 py-1 text-[11px] font-semibold transition-all ${
                      active
                        ? "bg-[#126B57] text-white shadow-xs"
                        : "bg-white text-[#4B6358] border border-slate-200 hover:border-[#126B57]"
                    }`}
                  >
                    {amenity}
                  </button>
                );
              })}
              {selectedAmenities.length > 0 && (
                <button
                  type="button"
                  onClick={() => setSelectedAmenities([])}
                  className="text-[11px] font-semibold text-rose-500 hover:underline ml-2"
                >
                  Clear tags
                </button>
              )}
            </div>
          </div>
        </div>
      </section>

      {/* ━━━━━━━━━━━━━━━━━━━━
          LISTINGS GRID & SORTING
          ━━━━━━━━━━━━━━━━━━━━ */}
      <main className="mx-auto max-w-[1360px] px-6 sm:px-10 lg:px-12 py-10">
        {/* Results Bar */}
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 pb-6 border-b border-[#EAEFEA]">
          <div>
            <h2 className="text-xl font-bold text-[#123B35]">
              {filteredProperties.length}{" "}
              {filteredProperties.length === 1 ? "Property Available" : "Properties Available"}
            </h2>
            <p className="text-xs text-[#60758A] mt-0.5">
              Showing verified listings matching your preferences
            </p>
          </div>

          <div className="flex items-center gap-2.5">
            <label className="text-xs font-bold text-[#60758A]">Sort by:</label>
            <select
              value={sortBy}
              onChange={(e) => setSortBy(e.target.value as any)}
              className="rounded-full border border-slate-200 bg-white px-4 py-1.5 text-xs font-semibold text-[#123B35] shadow-xs focus:border-[#126B57] focus:outline-none cursor-pointer"
            >
              <option value="recommended">Recommended & Rating</option>
              <option value="price-asc">Price: Low to High</option>
              <option value="price-desc">Price: High to Low</option>
              <option value="eco">Highest Eco Score</option>
            </select>
          </div>
        </div>

        {/* Loading State */}
        {loading ? (
          <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3 pt-8">
            {[1, 2, 3, 4, 5, 6].map((i) => (
              <div key={i} className="animate-pulse rounded-2xl border border-slate-200 bg-white p-4">
                <div className="h-48 w-full rounded-xl bg-slate-200" />
                <div className="mt-4 h-5 w-3/4 rounded bg-slate-200" />
                <div className="mt-2 h-4 w-1/2 rounded bg-slate-200" />
              </div>
            ))}
          </div>
        ) : filteredProperties.length === 0 ? (
          /* Empty State */
          <div className="my-16 text-center py-12 rounded-3xl border border-dashed border-slate-300 bg-white">
            <div className="mx-auto flex h-14 w-14 items-center justify-center rounded-full bg-emerald-50 text-[#126B57]">
              <svg className="h-7 w-7" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                <circle cx="11" cy="11" r="8" />
                <line x1="21" y1="21" x2="16.65" y2="16.65" />
              </svg>
            </div>
            <h3 className="mt-4 text-lg font-bold text-[#123B35]">No matching properties found</h3>
            <p className="mt-1 text-xs text-[#60758A]">
              Try adjusting your search criteria, clearing amenity filters or expanding your price range.
            </p>
            <button
              type="button"
              onClick={() => {
                setKeyword("");
                setCityFilter("all");
                setTypeFilter("all");
                setPriceTier("all");
                setBedsFilter("all");
                setSelectedAmenities([]);
              }}
              className="mt-5 rounded-full bg-[#126B57] px-6 py-2.5 text-xs font-bold text-white shadow-sm hover:bg-[#0e5a49]"
            >
              Reset All Filters
            </button>
          </div>
        ) : (
          /* Property Cards Grid */
          <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3 pt-8">
            {filteredProperties.map((property) => {
              const isFav = !!favorites[property.id];
              return (
                <article
                  key={property.id}
                  onClick={() => {
                    setSelectedProperty(property);
                    setTourBookedSuccess(false);
                  }}
                  className="group flex flex-col justify-between overflow-hidden rounded-[20px] border border-[#E1E9E6] bg-white shadow-soft transition-all duration-300 hover:-translate-y-1 hover:border-[#126B57]/30 hover:shadow-card-hover cursor-pointer"
                >
                  {/* Photo with aspect ratio */}
                  <div className="relative aspect-[16/10] w-full overflow-hidden bg-slate-100 rounded-t-[20px]">
                    <img
                      src={property.image}
                      alt={property.title}
                      className="h-full w-full object-cover transition-transform duration-700 ease-out group-hover:scale-105"
                      loading="lazy"
                    />

                    {/* Badge */}
                    <div className="absolute top-3 left-3 flex items-center gap-1.5">
                      <span
                        className={`inline-block rounded-full px-3 py-1 text-[11px] font-bold tracking-wide shadow-sm text-white ${
                          property.type === "Mini-house"
                            ? "bg-[#126B57]"
                            : property.type === "Apartment"
                            ? "bg-purple-700"
                            : "bg-[#2563EB]"
                        }`}
                      >
                        {property.type}
                      </span>
                      <span className="inline-flex items-center gap-1 rounded-full bg-white/95 px-2.5 py-1 text-[10px] font-bold text-[#123B35] shadow-sm backdrop-blur-xs">
                        🍃 {property.ecoScore}/100
                      </span>
                    </div>

                    {/* Heart button */}
                    <button
                      type="button"
                      onClick={(e) => toggleFavorite(property.id, e)}
                      className={`absolute top-3 right-3 flex h-8 w-8 items-center justify-center rounded-full bg-white/90 backdrop-blur-sm shadow-sm transition-all duration-200 hover:scale-110 ${
                        isFav ? "text-rose-500" : "text-slate-400 hover:text-rose-500"
                      }`}
                      title={isFav ? "Remove from wishlist" : "Save to wishlist"}
                    >
                      <svg className="h-4 w-4" viewBox="0 0 24 24" fill={isFav ? "currentColor" : "none"} stroke="currentColor" strokeWidth={2}>
                        <path d="M20.84 4.61a5.5 5.5 0 00-7.78 0L12 5.67l-1.06-1.06a5.5 5.5 0 00-7.78 7.78l1.06 1.06L12 21.23l7.78-7.78 1.06-1.06a5.5 5.5 0 000-7.78z" />
                      </svg>
                    </button>
                  </div>

                  {/* Body Content */}
                  <div className="p-5 flex-1 flex flex-col justify-between">
                    <div>
                      <div className="flex items-center justify-between text-xs text-[#8F9CA9] mb-1">
                        <span>{property.miniHouseName ?? "SmartLiving Property"}</span>
                        <span className="flex items-center gap-1 font-semibold text-amber-500">
                          ★ {property.rating} <span className="text-[#8F9CA9] font-normal">({property.reviewsCount})</span>
                        </span>
                      </div>
                      <h3 className="text-[17px] font-bold text-[#123B35] group-hover:text-[#126B57] transition-colors leading-snug">
                        {property.title}
                      </h3>
                      <div className="mt-1.5 flex items-center gap-1.5 text-xs text-[#60758A]">
                        <svg className="h-3.5 w-3.5 text-[#126B57] shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                          <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" />
                          <circle cx="12" cy="10" r="3" />
                        </svg>
                        <span className="truncate">{property.address}, {property.city}</span>
                      </div>
                    </div>

                    {/* Amenities & Price Footer */}
                    <div className="mt-5 border-t border-[#E1E9E6] pt-3 flex items-center justify-between">
                      <div className="flex items-center gap-3 text-xs text-[#60758A]">
                        <span className="flex items-center gap-1">
                          <svg className="h-3.5 w-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8}>
                            <path d="M2 19h20M2 4v15M22 9v10M2 11h18a2 2 0 002-2V9a2 2 0 00-2-2H4a2 2 0 00-2 2v2zM6 8a2 2 0 100-4 2 2 0 000 4z" />
                          </svg>
                          <span>{property.beds} {property.beds > 1 ? "beds" : "bed"}</span>
                        </span>
                        <span>•</span>
                        <span className="flex items-center gap-1">
                          <svg className="h-3.5 w-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8}>
                            <path d="M4 12h16a1 1 0 011 1v3a4 4 0 01-4 4H7a4 4 0 01-4-4v-3a1 1 0 011-1zM6 12V5a2 2 0 012-2h1a2 2 0 012 2v1" />
                          </svg>
                          <span>{property.baths} bath</span>
                        </span>
                        <span>•</span>
                        <span>{property.area} m²</span>
                      </div>

                      <div className="text-right">
                        <span className="text-base font-extrabold text-[#126B57]">${property.price}</span>
                        <span className="text-[11px] text-[#8F9CA9] font-normal"> /mo</span>
                      </div>
                    </div>
                  </div>
                </article>
              );
            })}
          </div>
        )}
      </main>

      {/* ━━━━━━━━━━━━━━━━━━━━
          PROPERTY DETAIL & TOUR BOOKING MODAL
          ━━━━━━━━━━━━━━━━━━━━ */}
      {selectedProperty && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-xs p-4 sm:p-6 overflow-y-auto">
          <div className="relative w-full max-w-4xl overflow-hidden rounded-3xl bg-white shadow-2xl transition-all my-8 animate-in fade-in zoom-in-95 duration-200">
            {/* Close Button */}
            <button
              type="button"
              onClick={() => setSelectedProperty(null)}
              className="absolute top-4 right-4 z-20 flex h-10 w-10 items-center justify-center rounded-full bg-white/90 text-slate-600 hover:bg-white hover:text-black shadow-md transition-all"
            >
              <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                <line x1="18" y1="6" x2="6" y2="18" />
                <line x1="6" y1="6" x2="18" y2="18" />
              </svg>
            </button>

            {/* Modal Body */}
            <div className="max-h-[85vh] overflow-y-auto p-6 sm:p-8">
              {/* Image Gallery Header */}
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 rounded-2xl overflow-hidden">
                <div className="sm:col-span-2 h-64 sm:h-80 overflow-hidden">
                  <img
                    src={selectedProperty.image}
                    alt={selectedProperty.title}
                    className="h-full w-full object-cover"
                  />
                </div>
                <div className="hidden sm:flex flex-col gap-3 h-80">
                  {selectedProperty.gallery.slice(1, 3).map((imgUrl, i) => (
                    <div key={i} className="h-1/2 overflow-hidden rounded-xl bg-slate-100">
                      <img src={imgUrl} alt="Room preview" className="h-full w-full object-cover hover:scale-105 transition-transform" />
                    </div>
                  ))}
                </div>
              </div>

              {/* Title & Price Header */}
              <div className="mt-6 flex flex-col sm:flex-row sm:items-start justify-between gap-4 pb-6 border-b border-slate-100">
                <div>
                  <div className="flex items-center gap-2">
                    <span className="rounded-full bg-emerald-100 px-3 py-0.5 text-xs font-bold text-emerald-800">
                      {selectedProperty.type}
                    </span>
                    <span className="rounded-full bg-teal-50 px-2.5 py-0.5 text-xs font-bold text-teal-700">
                      🍃 Eco Living Score: {selectedProperty.ecoScore}/100
                    </span>
                  </div>
                  <h2 className="mt-2 text-2xl sm:text-3xl font-bold text-[#123B35]">
                    {selectedProperty.title}
                  </h2>
                  <p className="mt-1 text-sm text-[#60758A] flex items-center gap-1.5">
                    <svg className="h-4 w-4 text-[#126B57]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                      <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" />
                      <circle cx="12" cy="10" r="3" />
                    </svg>
                    <span>{selectedProperty.address}, {selectedProperty.district}, {selectedProperty.city}</span>
                  </p>
                </div>

                <div className="sm:text-right shrink-0">
                  <div className="text-3xl font-extrabold text-[#126B57]">${selectedProperty.price}</div>
                  <p className="text-xs text-[#8F9CA9]">per month • Deposit: ${selectedProperty.deposit}</p>
                </div>
              </div>

              {/* Key Specs Bar */}
              <div className="grid grid-cols-2 sm:grid-cols-4 gap-4 py-5 bg-[#F4F8F6] rounded-2xl px-6 my-6 text-center">
                <div>
                  <span className="block text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Bedrooms</span>
                  <span className="text-base font-extrabold text-[#123B35]">{selectedProperty.beds} Rooms</span>
                </div>
                <div>
                  <span className="block text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Bathrooms</span>
                  <span className="text-base font-extrabold text-[#123B35]">{selectedProperty.baths} Bath</span>
                </div>
                <div>
                  <span className="block text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Floor Space</span>
                  <span className="text-base font-extrabold text-[#123B35]">{selectedProperty.area} m²</span>
                </div>
                <div>
                  <span className="block text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Rating</span>
                  <span className="text-base font-extrabold text-amber-500">★ {selectedProperty.rating} / 5.0</span>
                </div>
              </div>

              {/* Description */}
              <div className="space-y-4">
                <h4 className="text-base font-bold text-[#123B35]">About this property</h4>
                <p className="text-sm text-[#4B6358] leading-relaxed">
                  {selectedProperty.description}
                </p>
              </div>

              {/* Amenities Grid */}
              <div className="mt-8 space-y-3">
                <h4 className="text-base font-bold text-[#123B35]">What this place offers</h4>
                <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 pt-2">
                  {selectedProperty.amenities.map((amenity) => (
                    <div key={amenity} className="flex items-center gap-2.5 text-xs font-semibold text-[#123B35] bg-[#F8FBF9] p-3 rounded-xl border border-slate-100">
                      <div className="h-2 w-2 rounded-full bg-[#126B57]" />
                      <span>{amenity}</span>
                    </div>
                  ))}
                </div>
              </div>

              {/* Schedule Tour / Booking Form */}
              <div className="mt-10 rounded-2xl border border-[#D5EAE0] bg-[#EEF7F2] p-6">
                <div className="flex items-center justify-between mb-4">
                  <div>
                    <h4 className="text-base font-bold text-[#123B35]">Schedule an In-Person or 360° Virtual Tour</h4>
                    <p className="text-xs text-[#4B6358] mt-0.5">Free booking with our property host • No obligation</p>
                  </div>
                </div>

                {tourBookedSuccess ? (
                  <div className="rounded-xl bg-white p-6 text-center shadow-xs border border-emerald-200">
                    <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-full bg-emerald-100 text-[#126B57] mb-2">
                      <svg className="h-6 w-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5}>
                        <polyline points="20 6 9 17 4 12" />
                      </svg>
                    </div>
                    <h5 className="text-base font-bold text-[#123B35]">Tour Request Confirmed!</h5>
                    <p className="text-xs text-[#60758A] mt-1 max-w-md mx-auto">
                      Our community host will contact you within 2 business hours via phone or WhatsApp to finalize your visit to {selectedProperty.title}.
                    </p>
                  </div>
                ) : (
                  <form
                    onSubmit={(e) => {
                      e.preventDefault();
                      setTourBookedSuccess(true);
                    }}
                    className="grid grid-cols-1 sm:grid-cols-3 gap-3"
                  >
                    <div>
                      <label className="block text-[11px] font-bold text-[#123B35] mb-1">Your Full Name</label>
                      <input
                        required
                        type="text"
                        placeholder="e.g. Hoai An"
                        className="w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                      />
                    </div>
                    <div>
                      <label className="block text-[11px] font-bold text-[#123B35] mb-1">Phone Number</label>
                      <input
                        required
                        type="tel"
                        placeholder="0901 234 567"
                        className="w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                      />
                    </div>
                    <div>
                      <label className="block text-[11px] font-bold text-[#123B35] mb-1">Preferred Date</label>
                      <input
                        required
                        type="date"
                        defaultValue={new Date().toISOString().split("T")[0]}
                        className="w-full rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                      />
                    </div>
                    <div className="sm:col-span-3 flex justify-end gap-3 mt-2">
                      <button
                        type="button"
                        onClick={() => setSelectedProperty(null)}
                        className="rounded-full border border-slate-300 bg-white px-5 py-2 text-xs font-bold text-[#123B35] hover:bg-slate-50"
                      >
                        Cancel
                      </button>
                      <button
                        type="submit"
                        className="rounded-full bg-[#126B57] px-6 py-2 text-xs font-bold text-white shadow-sm hover:bg-[#0e5a49]"
                      >
                        Confirm Tour Request →
                      </button>
                    </div>
                  </form>
                )}
              </div>
            </div>
          </div>
        </div>
      )}

      {/* ━━━━━━━━━━━━━━━━━━━━
          FOOTER
          ━━━━━━━━━━━━━━━━━━━━ */}
      <footer className="border-t border-[#D5EAE0] bg-white py-12">
        <div className="mx-auto max-w-[1360px] px-6 sm:px-10 lg:px-12 flex flex-col sm:flex-row items-center justify-between gap-4">
          <div className="flex items-center gap-2">
            <svg className="h-6 w-6 text-[#126B57]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
              <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
            </svg>
            <span className="font-bold text-[#123B35]">SmartLiving Platform</span>
            <span className="text-xs text-[#8F9CA9] ml-2">© 2026 Better Homes. Brighter Lives.</span>
          </div>
          <div className="flex items-center gap-6 text-xs font-semibold text-[#60758A]">
            <Link to="/" className="hover:text-[#126B57]">Homepage</Link>
            <Link to="/properties" className="hover:text-[#126B57]">Properties</Link>
            <Link to="/dashboard" className="text-[#126B57] hover:underline font-bold">Admin Dashboard</Link>
          </div>
        </div>
      </footer>
    </div>
  );
}
