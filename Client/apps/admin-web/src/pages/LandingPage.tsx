import { useState } from "react";
import { Link } from "react-router-dom";

type Property = {
  id: string;
  type: "Mini-house" | "Room";
  title: string;
  location: string;
  beds: number;
  baths: number;
  area: number;
  price: number;
  image: string;
};

const FEATURED_PROPERTIES: Property[] = [
  {
    id: "p1",
    type: "Mini-house",
    title: "Garden View Mini-House",
    location: "Da Nang",
    beds: 2,
    baths: 1,
    area: 60,
    price: 450,
    image: "/assets/properties/garden-mini-house.jpg",
  },
  {
    id: "p2",
    type: "Room",
    title: "Cozy Room with Balcony",
    location: "Ho Chi Minh City",
    beds: 1,
    baths: 1,
    area: 25,
    price: 280,
    image: "/assets/properties/cozy-room-balcony.jpg",
  },
  {
    id: "p3",
    type: "Mini-house",
    title: "Modern Mini-House",
    location: "Hanoi",
    beds: 3,
    baths: 2,
    area: 90,
    price: 720,
    image: "/assets/properties/modern-mini-house.jpg",
  },
  {
    id: "p4",
    type: "Room",
    title: "Bright Room Near Campus",
    location: "Da Nang",
    beds: 1,
    baths: 1,
    area: 20,
    price: 260,
    image: "/assets/properties/bright-room-campus.jpg",
  },
];

export function LandingPage() {
  const [favorites, setFavorites] = useState<Record<string, boolean>>({});
  const [searchLocation, setSearchLocation] = useState("");
  const [propertyType, setPropertyType] = useState("all");
  const [guests, setGuests] = useState("1");
  const [videoModalOpen, setVideoModalOpen] = useState(false);

  const toggleFavorite = (id: string) => {
    setFavorites((prev) => ({ ...prev, [id]: !prev[id] }));
  };

  const favoriteCount = Object.values(favorites).filter(Boolean).length;

  return (
    <div className="min-h-screen bg-[#F8FBF9] text-[#123B35] font-sans antialiased selection:bg-[#DDF3E9] selection:text-[#123B35]">
      {/* ━━━━━━━━━━━━━━━━━━━━
          HEADER / NAVIGATION
          ━━━━━━━━━━━━━━━━━━━━ */}
      <header className="sticky top-0 z-50 h-[72px] sm:h-[76px] w-full border-b border-[#EAEFEA] bg-white transition-all shadow-[0_1px_3px_rgba(0,0,0,0.02)]">
        <div className="mx-auto flex h-full max-w-[1360px] items-center justify-between px-6 sm:px-10 lg:px-12">
          {/* Left: SmartLiving Logo (Minimal green house + leaf symbol) */}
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

          {/* Center Navigation Links (Active: green underline) */}
          <nav className="hidden items-center gap-9 md:flex text-[14px]">
            <Link to="/" className="relative font-semibold text-[#126B57] py-1">
              Home
              <span className="absolute -bottom-1 left-0 h-[2.5px] w-full bg-[#126B57] rounded-full" />
            </Link>
            <Link to="/properties" className="font-medium text-[#60758A] transition-colors hover:text-[#126B57]">
              Properties
            </Link>
            <a href="#lifestyle" className="font-medium text-[#60758A] transition-colors hover:text-[#126B57]">
              About Us
            </a>
            <a href="#contact" className="font-medium text-[#60758A] transition-colors hover:text-[#126B57]">
              Contact
            </a>
          </nav>

          {/* Right Header Controls: Search icon, Favorite heart, Login button, Get Started button */}
          <div className="flex items-center gap-3 sm:gap-4">
            {/* Search Icon */}
            <button
              type="button"
              className="flex h-9 w-9 items-center justify-center rounded-full text-[#4B6358] hover:bg-[#F4F8F2] hover:text-[#123B35] transition-colors"
              title="Search listings"
            >
              <svg className="h-[18px] w-[18px]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                <circle cx="11" cy="11" r="8" />
                <line x1="21" y1="21" x2="16.65" y2="16.65" />
              </svg>
            </button>

            {/* Favorite / Heart Icon */}
            <button
              type="button"
              className="relative flex h-9 w-9 items-center justify-center rounded-full text-[#4B6358] hover:bg-[#F4F8F2] hover:text-rose-500 transition-colors"
              title="Saved properties"
            >
              <svg className="h-[18px] w-[18px]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                <path d="M20.84 4.61a5.5 5.5 0 00-7.78 0L12 5.67l-1.06-1.06a5.5 5.5 0 00-7.78 7.78l1.06 1.06L12 21.23l7.78-7.78 1.06-1.06a5.5 5.5 0 000-7.78z" />
              </svg>
              {favoriteCount > 0 && (
                <span className="absolute top-1.5 right-1.5 flex h-3.5 w-3.5 items-center justify-center rounded-full bg-rose-500 text-[9px] font-bold text-white ring-2 ring-white">
                  {favoriteCount}
                </span>
              )}
            </button>

            {/* Login button */}
            <Link
              to="/login"
              className="rounded-full border border-slate-300 px-5 py-2 text-xs font-semibold text-[#123B35] transition-all hover:border-[#126B57] hover:text-[#126B57]"
            >
              Login
            </Link>

            {/* Get Started button */}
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
          HERO SECTION (100% Full-Width Edge-to-Edge matching reference design)
          ━━━━━━━━━━━━━━━━━━━━ */}
      <section className="relative w-full overflow-hidden bg-white">
        <div className="relative w-full aspect-[3072/875] max-h-[640px] select-none">
          <img
            src="/assets/hero-banner.jpg"
            alt="Better Living Starts Here - SmartLiving"
            className="w-full h-full object-cover object-center"
          />

          {/* Interactive Search Bar overlay positioned seamlessly over the visual search pill */}
          <form
            onSubmit={(e) => {
              e.preventDefault();
              window.location.href = `/properties?location=${encodeURIComponent(searchLocation)}&type=${propertyType}&guests=${guests}`;
            }}
            className="absolute left-[11.0%] top-[67.4%] w-[42.4%] h-[16.0%] flex items-center justify-between z-20 cursor-default"
          >
            {/* 1. Location Input overlay */}
            <div className="h-full w-[33%] flex items-center px-1">
              <input
                type="text"
                value={searchLocation}
                onChange={(e) => setSearchLocation(e.target.value)}
                placeholder=""
                aria-label="Search location"
                className={`w-full h-[65%] px-2 text-[12px] lg:text-[13px] font-semibold text-[#123B35] rounded-full border-0 focus:outline-none focus:ring-1 focus:ring-[#126B57] transition-colors ${
                  searchLocation ? "bg-white shadow-sm" : "bg-transparent placeholder-transparent"
                }`}
              />
            </div>

            {/* 2. Property Type Select overlay */}
            <div className="h-full w-[28%] flex items-center px-1">
              <select
                value={propertyType}
                onChange={(e) => setPropertyType(e.target.value)}
                aria-label="Property type"
                className={`w-full h-[65%] px-1 text-[11px] lg:text-[12px] font-semibold text-[#123B35] rounded-full border-0 focus:outline-none focus:ring-1 focus:ring-[#126B57] cursor-pointer transition-colors ${
                  propertyType !== "all" ? "bg-white shadow-sm" : "bg-transparent text-transparent"
                }`}
              >
                <option value="all" className="text-gray-900 bg-white">Mini-house, Room…</option>
                <option value="minihouse" className="text-gray-900 bg-white">Mini-house</option>
                <option value="room" className="text-gray-900 bg-white">Room</option>
                <option value="apartment" className="text-gray-900 bg-white">Apartment</option>
              </select>
            </div>

            {/* 3. Guests Select overlay */}
            <div className="h-full w-[19%] flex items-center px-1">
              <select
                value={guests}
                onChange={(e) => setGuests(e.target.value)}
                aria-label="Guests"
                className={`w-full h-[65%] px-1 text-[11px] lg:text-[12px] font-semibold text-[#123B35] rounded-full border-0 focus:outline-none focus:ring-1 focus:ring-[#126B57] cursor-pointer transition-colors ${
                  guests !== "1" ? "bg-white shadow-sm" : "bg-transparent text-transparent"
                }`}
              >
                <option value="1" className="text-gray-900 bg-white">1 guest…</option>
                <option value="2" className="text-gray-900 bg-white">2 guests</option>
                <option value="3" className="text-gray-900 bg-white">3+ guests</option>
              </select>
            </div>

            {/* 4. Search Button overlay */}
            <div className="h-full w-[20%] flex items-center justify-end pr-1">
              <button
                type="submit"
                className="w-[92%] h-[78%] rounded-full bg-[#126B57] hover:bg-[#0E5A49] active:scale-95 text-white font-bold text-[12px] lg:text-[13px] flex items-center justify-center gap-1.5 transition-all shadow-sm"
              >
                <svg className="h-3.5 w-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5}>
                  <circle cx="11" cy="11" r="8" />
                  <line x1="21" y1="21" x2="16.65" y2="16.65" />
                </svg>
                <span>Search</span>
              </button>
            </div>
          </form>
        </div>

        {/* Screen reader text for SEO and accessibility */}
        <div className="sr-only">
          <h1>Better Living Starts Here</h1>
          <p>Find Your Perfect Home</p>
          <p>Discover modern mini-houses, comfortable rooms and quality living spaces. Your next home is just a few clicks away.</p>
        </div>
      </section>

      {/* ━━━━━━━━━━━━━━━━━━━━
          TRUST / BENEFITS STRIP (Soft Mint Green Strip matching reference design)
          ━━━━━━━━━━━━━━━━━━━━ */}
      <section className="w-full border-y border-[#D5EAE0] bg-[#EEF7F2] py-8">
        <div className="mx-auto max-w-[1360px] px-6 sm:px-10 lg:px-12">
          <div className="grid grid-cols-1 divide-y divide-[#D5EAE0] sm:grid-cols-2 sm:divide-y-0 sm:divide-x lg:grid-cols-4">
            {/* Benefit 1: Verified Properties */}
            <div className="flex items-center gap-4 py-3 sm:py-0 px-4">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-white text-[#126B57] shadow-sm">
                <svg className="h-6 w-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round">
                  <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
                </svg>
              </div>
              <div>
                <h4 className="text-sm font-bold text-[#123B35]">Verified Properties</h4>
                <p className="text-xs text-[#4B6358] mt-0.5 leading-snug">
                  All listings are verified for your safety and peace of mind.
                </p>
              </div>
            </div>

            {/* Benefit 2: Secure & Reliable */}
            <div className="flex items-center gap-4 py-3 sm:py-0 px-4">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-white text-[#126B57] shadow-sm">
                <svg className="h-6 w-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round">
                  <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" />
                </svg>
              </div>
              <div>
                <h4 className="text-sm font-bold text-[#123B35]">Secure & Reliable</h4>
                <p className="text-xs text-[#4B6358] mt-0.5 leading-snug">
                  Trusted by thousands of residents and property owners.
                </p>
              </div>
            </div>

            {/* Benefit 3: Eco-Friendly Living */}
            <div className="flex items-center gap-4 py-3 sm:py-0 px-4">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-white text-[#126B57] shadow-sm">
                <svg className="h-6 w-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round">
                  <path d="M12 2C6.5 2 2 6.5 2 12c0 3.5 1.8 6.6 4.6 8.4C6.2 19 6 17.5 6 16c0-4.4 3.6-8 8-8 1.5 0 3 .2 4.4.6C17.6 5.8 14.5 4 12 4z" />
                </svg>
              </div>
              <div>
                <h4 className="text-sm font-bold text-[#123B35]">Eco-Friendly Living</h4>
                <p className="text-xs text-[#4B6358] mt-0.5 leading-snug">
                  Green spaces, sustainable living for a healthier future.
                </p>
              </div>
            </div>

            {/* Benefit 4: 24/7 Support */}
            <div className="flex items-center gap-4 py-3 sm:py-0 px-4">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-white text-[#126B57] shadow-sm">
                <svg className="h-6 w-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round">
                  <path d="M3 18v-6a9 9 0 0118 0v6" />
                  <path d="M21 19a2 2 0 01-2 2h-1a2 2 0 01-2-2v-3a2 2 0 012-2h3zM3 19a2 2 0 002 2h1a2 2 0 002-2v-3a2 2 0 00-2-2H3z" />
                </svg>
              </div>
              <div>
                <h4 className="text-sm font-bold text-[#123B35]">24/7 Support</h4>
                <p className="text-xs text-[#4B6358] mt-0.5 leading-snug">
                  Our team is always here to help you.
                </p>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* ━━━━━━━━━━━━━━━━━━━━
          FEATURED PROPERTIES
          ━━━━━━━━━━━━━━━━━━━━ */}
      <section id="properties" className="w-full py-16 lg:py-20 bg-white">
        <div className="mx-auto max-w-[1360px] px-6 sm:px-10 lg:px-12">
          {/* Section Header */}
          <div className="flex items-end justify-between pb-8">
            <div>
              <h2 className="font-serif text-3xl sm:text-4xl font-bold tracking-tight text-[#123B35]">
                Featured Properties
              </h2>
              <p className="mt-1.5 text-sm text-[#60758A]">Handpicked properties, just for you.</p>
            </div>
            <Link
              to="/properties"
              className="text-sm font-semibold text-[#126B57] transition-colors hover:text-[#0e5a49] hover:underline"
            >
              View all properties →
            </Link>
          </div>

          {/* Grid of 4 Property Cards */}
          <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
            {FEATURED_PROPERTIES.map((property) => {
              const isFav = !!favorites[property.id];
              return (
                <article
                  key={property.id}
                  className="group flex flex-col justify-between overflow-hidden rounded-[20px] border border-[#E1E9E6] bg-white shadow-soft transition-all duration-300 hover:-translate-y-1 hover:border-[#126B57]/30 hover:shadow-card-hover"
                >
                  {/* Property Image (Aspect Ratio 1.96 / 1 matching photo crop) */}
                  <div className="relative aspect-[558/284] w-full overflow-hidden bg-slate-100 rounded-t-[20px]">
                    <img
                      src={property.image}
                      alt={property.title}
                      className="h-full w-full object-cover transition-transform duration-700 ease-out group-hover:scale-105"
                      loading="lazy"
                    />

                    {/* Interactive Heart toggle button placed right over the heart icon in the photo */}
                    <button
                      type="button"
                      onClick={(e) => {
                        e.preventDefault();
                        toggleFavorite(property.id);
                      }}
                      className={`absolute top-2.5 right-2.5 flex h-7 w-7 items-center justify-center rounded-full transition-all duration-200 ${
                        isFav
                          ? "bg-white text-rose-500 shadow-md scale-110"
                          : "bg-transparent text-transparent hover:bg-white/40"
                      }`}
                      title={isFav ? "Remove from favorites" : "Save to favorites"}
                    >
                      <svg
                        className={`h-4 w-4 transition-transform duration-200 ${isFav ? "scale-100" : "scale-0"}`}
                        viewBox="0 0 24 24"
                        fill="currentColor"
                      >
                        <path d="M12 21.35l-1.45-1.32C5.4 15.36 2 12.28 2 8.5 2 5.42 4.42 3 7.5 3c1.74 0 3.41.81 4.5 2.09C13.09 3.81 14.76 3 16.5 3 19.58 3 22 5.42 22 8.5c0 3.78-3.4 6.86-8.55 11.54L12 21.35z" />
                      </svg>
                    </button>
                  </div>

                  {/* Card Content Below Image */}
                  <div className="p-5">
                    {/* Title */}
                    <h3 className="truncate text-[16px] font-bold text-[#123B35] group-hover:text-[#126B57] transition-colors">
                      {property.title}
                    </h3>

                    {/* Location with Pin Icon */}
                    <div className="mt-1 flex items-center gap-1.5 text-xs text-[#8F9CA9]">
                      <svg className="h-3.5 w-3.5 text-[#126B57]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                        <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" />
                        <circle cx="12" cy="10" r="3" />
                      </svg>
                      <span>{property.location}</span>
                    </div>

                    {/* Metadata Row: Clean minimal vector SVG icons for beds, baths, area */}
                    <div className="mt-4 flex items-center justify-between border-t border-[#E1E9E6] pt-3 text-xs text-[#60758A]">
                      <div className="flex items-center gap-3">
                        {/* Bed SVG */}
                        <span className="flex items-center gap-1">
                          <svg className="h-3.5 w-3.5 text-[#60758A]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round">
                            <path d="M2 19h20M2 4v15M22 9v10M2 11h18a2 2 0 002-2V9a2 2 0 00-2-2H4a2 2 0 00-2 2v2zM6 8a2 2 0 100-4 2 2 0 000 4z" />
                          </svg>
                          <span>{property.beds} {property.beds > 1 ? "beds" : "bed"}</span>
                        </span>
                        <span>•</span>

                        {/* Bath SVG */}
                        <span className="flex items-center gap-1">
                          <svg className="h-3.5 w-3.5 text-[#60758A]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round">
                            <path d="M4 12h16a1 1 0 011 1v3a4 4 0 01-4 4H7a4 4 0 01-4-4v-3a1 1 0 011-1zM6 12V5a2 2 0 012-2h1a2 2 0 012 2v1" />
                            <path d="M5 20v2M19 20v2" />
                          </svg>
                          <span>{property.baths} {property.baths > 1 ? "baths" : "bath"}</span>
                        </span>
                        <span>•</span>

                        {/* Floor Area SVG */}
                        <span className="flex items-center gap-1">
                          <svg className="h-3.5 w-3.5 text-[#60758A]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round">
                            <rect x="3" y="3" width="18" height="18" rx="2" />
                            <path d="M3 9h18M9 21V9" />
                          </svg>
                          <span>{property.area} m²</span>
                        </span>
                      </div>

                      {/* Prominent Emerald Price on the Right */}
                      <div className="text-right">
                        <span className="text-base font-extrabold text-[#126B57]">${property.price}</span>
                        <span className="text-[10px] text-[#8F9CA9]">/month</span>
                      </div>
                    </div>
                  </div>
                </article>
              );
            })}
          </div>
        </div>
      </section>

      {/* ━━━━━━━━━━━━━━━━━━━━
          ECO-LIVING PROCESS / ORGANIC WAVE SECTION
          Matching the gentle curved bottom banner in smartliving-home-full.jpg
          ━━━━━━━━━━━━━━━━━━━━ */}
      <section className="relative w-full overflow-hidden bg-gradient-to-b from-white via-[#F4FAF6] to-[#E9F5EF] pt-12 pb-20">
        {/* Subtle decorative background organic leaf shapes */}
        <div className="pointer-events-none absolute -bottom-10 -left-10 h-72 w-72 opacity-25">
          <svg viewBox="0 0 200 200" fill="none" className="h-full w-full text-[#20B982]">
            <path d="M45 150 C20 100 60 40 120 20 C140 70 120 130 45 150 Z" fill="currentColor" />
            <path d="M45 150 C70 110 100 70 120 20" stroke="#126B57" strokeWidth="3" />
          </svg>
        </div>
        <div className="pointer-events-none absolute -top-10 -right-10 h-80 w-80 opacity-20">
          <svg viewBox="0 0 200 200" fill="none" className="h-full w-full text-[#126B57]">
            <path d="M155 50 C180 100 140 160 80 180 C60 130 80 70 155 50 Z" fill="currentColor" />
          </svg>
        </div>

        <div className="relative z-10 mx-auto max-w-[1360px] px-6 sm:px-10 lg:px-12">
          {/* Section Header */}
          <div className="text-center max-w-2xl mx-auto space-y-2 mb-12">
            <p
              className="text-2xl sm:text-3xl text-[#126B57] font-semibold italic"
              style={{ fontFamily: "'Dancing Script', 'Caveat', cursive, sans-serif" }}
            >
              Eco-Renting Discovery
            </p>
            <h2 className="font-serif text-3xl sm:text-4xl font-bold tracking-tight text-[#123B35]">
              Seamless Living Starts in 3 Steps
            </h2>
            <p className="text-sm text-[#4B6358] max-w-lg mx-auto">
              SmartLiving simplifies finding, renting, and enjoying your ideal residential space with complete transparency and care.
            </p>
          </div>

          {/* 3 Step Cards */}
          <div className="grid grid-cols-1 gap-8 md:grid-cols-3">
            {/* Step 1 */}
            <div className="group rounded-[24px] border border-[#D5EAE0] bg-white/80 p-8 shadow-sm backdrop-blur-sm transition-all duration-300 hover:-translate-y-1 hover:border-[#126B57]/40 hover:shadow-md">
              <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-[#E5F4EC] text-[#126B57] font-bold text-base transition-colors group-hover:bg-[#126B57] group-hover:text-white">
                01
              </div>
              <h3 className="mt-6 text-lg font-bold text-[#123B35]">Search & Schedule Tour</h3>
              <p className="mt-2 text-xs leading-relaxed text-[#4B6358]">
                Browse curated, verified mini-houses and rooms with 360° virtual previews and instant booking for in-person visits.
              </p>
            </div>

            {/* Step 2 */}
            <div className="group rounded-[24px] border border-[#D5EAE0] bg-white/80 p-8 shadow-sm backdrop-blur-sm transition-all duration-300 hover:-translate-y-1 hover:border-[#126B57]/40 hover:shadow-md">
              <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-[#E5F4EC] text-[#126B57] font-bold text-base transition-colors group-hover:bg-[#126B57] group-hover:text-white">
                02
              </div>
              <h3 className="mt-6 text-lg font-bold text-[#123B35]">Digital Lease & Deposit</h3>
              <p className="mt-2 text-xs leading-relaxed text-[#4B6358]">
                Sign legally binding electronic rental agreements and submit escrow-protected deposits securely online.
              </p>
            </div>

            {/* Step 3 */}
            <div className="group rounded-[24px] border border-[#D5EAE0] bg-white/80 p-8 shadow-sm backdrop-blur-sm transition-all duration-300 hover:-translate-y-1 hover:border-[#126B57]/40 hover:shadow-md">
              <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-[#E5F4EC] text-[#126B57] font-bold text-base transition-colors group-hover:bg-[#126B57] group-hover:text-white">
                03
              </div>
              <h3 className="mt-6 text-lg font-bold text-[#123B35]">Move In & Smart Care</h3>
              <p className="mt-2 text-xs leading-relaxed text-[#4B6358]">
                Enjoy integrated automated utilities, instant online rent payment, and 24/7 on-demand maintenance assistance.
              </p>
            </div>
          </div>

          {/* Bottom Action Pill */}
          <div className="mt-12 text-center">
            <Link
              to="/properties"
              className="inline-flex items-center gap-2 rounded-full bg-[#126B57] px-8 py-3.5 text-xs font-bold text-white shadow-md transition-all hover:bg-[#0e5a49] active:scale-[0.98]"
            >
              <span>Explore All Verified Properties</span>
              <span>→</span>
            </Link>
          </div>
        </div>
      </section>

      {/* ━━━━━━━━━━━━━━━━━━━━
          CLEAN FOOTER
          ━━━━━━━━━━━━━━━━━━━━ */}
      <footer id="contact" className="w-full border-t border-[#E1E9E6] bg-[#F8FBF9] py-14 text-xs text-[#60758A]">
        <div className="mx-auto max-w-[1360px] px-6 sm:px-10 lg:px-12">
          <div className="grid grid-cols-1 gap-10 md:grid-cols-5">
            {/* Brand column */}
            <div className="space-y-4 md:col-span-2">
              <Link to="/" className="flex items-center gap-2.5">
                <div className="text-[#126B57]">
                  <svg className="h-6 w-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                    <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
                    <path d="M12 9c-2 2-2 4 0 6 2-2 2-4 0-6z" fill="#20B982" stroke="none" />
                  </svg>
                </div>
                <div>
                  <span className="text-lg font-bold tracking-tight text-[#123B35]">SmartLiving</span>
                  <p className="text-[9px] font-bold tracking-[0.16em] text-[#8F9CA9] uppercase">
                    BETTER HOMES. BRIGHTER LIVES.
                  </p>
                </div>
              </Link>
              <p className="text-xs text-[#60758A] max-w-sm leading-relaxed">
                A modern property rental and discovery platform connecting residents with comfortable homes and sustainable living spaces.
              </p>

              {/* Clean SVG icons for contact methods */}
              <div className="flex items-center gap-3 pt-2 text-[#126B57]">
                <span className="flex h-8 w-8 items-center justify-center rounded-full bg-white border border-[#E1E9E6] shadow-sm">
                  <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                    <circle cx="12" cy="12" r="10" />
                    <line x1="2" y1="12" x2="22" y2="12" />
                    <path d="M12 2a15.3 15.3 0 014 10 15.3 15.3 0 01-4 10 15.3 15.3 0 01-4-10 15.3 15.3 0 014-10z" />
                  </svg>
                </span>
                <span className="flex h-8 w-8 items-center justify-center rounded-full bg-white border border-[#E1E9E6] shadow-sm">
                  <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                    <path d="M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z" />
                    <polyline points="22,6 12,13 2,6" />
                  </svg>
                </span>
                <span className="flex h-8 w-8 items-center justify-center rounded-full bg-white border border-[#E1E9E6] shadow-sm">
                  <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                    <path d="M22 16.92v3a2 2 0 01-2.18 2 19.79 19.79 0 01-8.63-3.07 19.5 19.5 0 01-6-6 19.79 19.79 0 01-3.07-8.67A2 2 0 014.11 2h3a2 2 0 012 1.72 12.84 12.84 0 00.7 2.81 2 2 0 01-.45 2.11L8.09 9.91a16 16 0 006 6l1.27-1.27a2 2 0 012.11-.45 12.84 12.84 0 002.81.7A2 2 0 0122 16.92z" />
                  </svg>
                </span>
              </div>
            </div>

            {/* Discover */}
            <div>
              <h4 className="font-bold text-xs uppercase tracking-wider text-[#123B35]">Discover</h4>
              <ul className="mt-4 space-y-2.5">
                <li><a href="#properties" className="hover:text-[#126B57]">Mini-Houses</a></li>
                <li><a href="#properties" className="hover:text-[#126B57]">Rooms for Rent</a></li>
                <li><a href="#properties" className="hover:text-[#126B57]">Apartments</a></li>
                <li><a href="#properties" className="hover:text-[#126B57]">Eco Residences</a></li>
              </ul>
            </div>

            {/* Platform */}
            <div>
              <h4 className="font-bold text-xs uppercase tracking-wider text-[#123B35]">Platform</h4>
              <ul className="mt-4 space-y-2.5">
                <li><Link to="/register" className="hover:text-[#126B57]">List a Property</Link></li>
                <li><Link to="/login" className="hover:text-[#126B57]">Resident Portal</Link></li>
                <li><Link to="/dashboard" className="font-bold text-[#126B57] hover:underline">Admin Dashboard</Link></li>
                <li><a href="#lifestyle" className="hover:text-[#126B57]">Sustainability</a></li>
              </ul>
            </div>

            {/* Support */}
            <div>
              <h4 className="font-bold text-xs uppercase tracking-wider text-[#123B35]">Support</h4>
              <ul className="mt-4 space-y-2.5">
                <li><a href="#contact" className="hover:text-[#126B57]">Help Center</a></li>
                <li><a href="#contact" className="hover:text-[#126B57]">Safety Guidelines</a></li>
                <li><a href="#contact" className="hover:text-[#126B57]">Terms & Privacy</a></li>
                <li><a href="#contact" className="hover:text-[#126B57]">Contact Us</a></li>
              </ul>
            </div>
          </div>

          <div className="mt-12 border-t border-[#E1E9E6] pt-6 flex flex-col sm:flex-row items-center justify-between gap-4 text-[11px] text-[#8F9CA9]">
            <p>© 2026 SmartLiving. Better Homes. Brighter Lives. All rights reserved.</p>
            <div className="flex gap-4">
              <a href="#terms" className="hover:underline">Terms of Service</a>
              <a href="#privacy" className="hover:underline">Privacy Policy</a>
              <a href="#security" className="hover:underline">Security</a>
            </div>
          </div>
        </div>
      </footer>

      {/* Demo Video Modal */}
      {videoModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-sm p-4">
          <div className="w-full max-w-2xl rounded-3xl bg-white p-6 shadow-2xl space-y-4">
            <div className="flex items-center justify-between">
              <h3 className="font-bold text-base text-[#123B35]">SmartLiving Platform Demo</h3>
              <button
                type="button"
                onClick={() => setVideoModalOpen(false)}
                className="flex h-8 w-8 items-center justify-center rounded-full hover:bg-slate-100 text-[#60758A]"
              >
                ✕
              </button>
            </div>
            <div className="aspect-video w-full rounded-2xl overflow-hidden bg-slate-900 flex items-center justify-center text-white/80">
              <div className="text-center p-6 space-y-2">
                <svg className="mx-auto h-12 w-12 text-[#20B982]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.5}>
                  <circle cx="12" cy="12" r="10" />
                  <polygon points="10 8 16 12 10 16 10 8" fill="currentColor" />
                </svg>
                <p className="font-bold text-sm">SmartLiving Showcase Demo</p>
                <p className="text-xs text-white/60">Discover the modern property rental and smart home experience.</p>
              </div>
            </div>
            <div className="flex justify-end">
              <button
                type="button"
                onClick={() => setVideoModalOpen(false)}
                className="rounded-full bg-[#126B57] px-6 py-2 text-xs font-bold text-white hover:bg-[#0e5a49]"
              >
                Close
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
