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
            <a href="#properties" className="font-medium text-[#60758A] transition-colors hover:text-[#126B57]">
              Properties
            </a>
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
          HERO SECTION (100% Full-Width Edge-to-Edge)
          ━━━━━━━━━━━━━━━━━━━━ */}
      <section className="relative w-full h-[520px] lg:h-[550px] overflow-hidden bg-white">
        {/* Background Image: Panoramic Modern Residential Apartment Complex with Pool and Greenery */}
        <div className="absolute inset-0 h-full w-full">
          <img
            src="/assets/hero-banner.jpg"
            alt="SmartLiving Eco Living Development"
            className="h-full w-full object-cover object-right"
          />
        </div>

        {/* Content Container aligned with main 1360px grid */}
        <div className="relative z-10 mx-auto flex h-full max-w-[1360px] flex-col justify-center px-6 sm:px-10 lg:px-12">
          <div className="max-w-xl space-y-3.5">
            {/* Small script title */}
            <p
              className="text-2xl sm:text-3xl text-[#126B57] font-semibold italic"
              style={{ fontFamily: "'Dancing Script', 'Caveat', cursive, sans-serif" }}
            >
              Find Your Perfect Home
            </p>

            {/* Large editorial serif headline */}
            <h1 className="font-serif text-4xl sm:text-5xl lg:text-[62px] font-bold tracking-tight text-[#123B35] leading-[1.08]">
              Better Living <br />
              Starts Here{" "}
              <svg className="inline-block h-7 w-7 text-[#20B982] align-baseline -mb-1 ml-1" viewBox="0 0 24 24" fill="currentColor">
                <path d="M17 8C8 10 5.9 16.17 3.82 21.34l1.89.66l.95-2.3c.48.17.98.3 1.34.3C19 20 22 3 22 3c-1 2-8 2.25-13 3.75C6.5 7.5 4.5 9.5 4 12c2.5-1.5 6-1.5 9-1.5z"/>
              </svg>
            </h1>

            {/* Supporting description */}
            <p className="max-w-md text-sm sm:text-[15px] text-[#60758A] leading-relaxed">
              Discover modern mini-houses, comfortable rooms and quality living spaces. Your next home is just a few clicks away.
            </p>

            {/* ━━━━━━━━━━━━━━━━━━━━
                FLOATING PROPERTY SEARCH BAR (Pill shape directly below description)
                ━━━━━━━━━━━━━━━━━━━━ */}
            <div className="pt-3">
              <div className="w-full max-w-[690px] rounded-full border border-slate-100 bg-white p-2 shadow-[0_10px_30px_rgba(0,0,0,0.06)]">
                <div className="flex flex-col sm:flex-row items-center justify-between gap-1">
                  {/* 1. Search location */}
                  <div className="flex items-center gap-2.5 px-3 py-1 w-full sm:w-auto flex-1">
                    <div className="text-[#126B57] shrink-0">
                      <svg className="h-4.5 w-4.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                        <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" />
                        <circle cx="12" cy="10" r="3" />
                      </svg>
                    </div>
                    <div className="min-w-0 flex-1">
                      <label className="block text-[11px] font-bold text-[#123B35]">Search location</label>
                      <input
                        type="text"
                        value={searchLocation}
                        onChange={(e) => setSearchLocation(e.target.value)}
                        placeholder="e.g. Da Nang, Ho Chi Minh City…"
                        className="w-full border-0 bg-transparent p-0 text-xs font-medium text-[#123B35] placeholder-[#8F9CA9] focus:outline-none focus:ring-0"
                      />
                    </div>
                  </div>

                  {/* Vertical divider */}
                  <div className="hidden sm:block h-7 w-[1px] bg-slate-200" />

                  {/* 2. Property type */}
                  <div className="flex items-center gap-2.5 px-3 py-1 w-full sm:w-auto">
                    <div className="text-[#126B57] shrink-0">
                      <svg className="h-4.5 w-4.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                        <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
                      </svg>
                    </div>
                    <div className="min-w-0">
                      <label className="block text-[11px] font-bold text-[#123B35]">Property type</label>
                      <select
                        value={propertyType}
                        onChange={(e) => setPropertyType(e.target.value)}
                        className="border-0 bg-transparent p-0 text-xs font-medium text-[#60758A] focus:outline-none focus:ring-0 cursor-pointer pr-4"
                      >
                        <option value="all">Mini-house, Room…</option>
                        <option value="minihouse">Mini-house</option>
                        <option value="room">Room</option>
                        <option value="apartment">Apartment</option>
                      </select>
                    </div>
                  </div>

                  {/* Vertical divider */}
                  <div className="hidden sm:block h-7 w-[1px] bg-slate-200" />

                  {/* 3. Guests */}
                  <div className="flex items-center gap-2.5 px-3 py-1 w-full sm:w-auto">
                    <div className="text-[#126B57] shrink-0">
                      <svg className="h-4.5 w-4.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                        <path d="M17 21v-2a4 4 0 00-4-4H5a4 4 0 00-4 4v2" />
                        <circle cx="9" cy="7" r="4" />
                      </svg>
                    </div>
                    <div className="min-w-0">
                      <label className="block text-[11px] font-bold text-[#123B35]">Guests</label>
                      <select
                        value={guests}
                        onChange={(e) => setGuests(e.target.value)}
                        className="border-0 bg-transparent p-0 text-xs font-medium text-[#60758A] focus:outline-none focus:ring-0 cursor-pointer pr-4"
                      >
                        <option value="1">1 guest…</option>
                        <option value="2">2 guests</option>
                        <option value="3">3+ guests</option>
                      </select>
                    </div>
                  </div>

                  {/* 4. Large Emerald Green Search button */}
                  <div className="w-full sm:w-auto shrink-0 pl-1">
                    <button
                      type="button"
                      className="flex w-full items-center justify-center gap-2 rounded-full bg-[#126B57] py-2.5 px-6 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#0e5a49] active:scale-[0.98]"
                    >
                      <svg className="h-3.5 w-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5}>
                        <circle cx="11" cy="11" r="8" />
                        <line x1="21" y1="21" x2="16.65" y2="16.65" />
                      </svg>
                      <span>Search</span>
                    </button>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* ━━━━━━━━━━━━━━━━━━━━
          TRUST / BENEFITS STRIP (Full-Width White Strip with Vertical Dividers)
          ━━━━━━━━━━━━━━━━━━━━ */}
      <section className="w-full border-y border-[#E1E9E6] bg-white py-8">
        <div className="mx-auto max-w-[1360px] px-6 sm:px-10 lg:px-12">
          <div className="grid grid-cols-1 divide-y divide-[#E1E9E6] sm:grid-cols-2 sm:divide-y-0 sm:divide-x lg:grid-cols-4">
            {/* Benefit 1: Verified Properties */}
            <div className="flex items-center gap-4 py-3 sm:py-0 px-4">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-[#E5F4EC] text-[#126B57]">
                <svg className="h-6 w-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round">
                  <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
                </svg>
              </div>
              <div>
                <h4 className="text-sm font-bold text-[#123B35]">Verified Properties</h4>
                <p className="text-xs text-[#60758A] mt-0.5 leading-snug">
                  All listings are verified for your safety and peace of mind.
                </p>
              </div>
            </div>

            {/* Benefit 2: Secure & Reliable */}
            <div className="flex items-center gap-4 py-3 sm:py-0 px-4">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-[#E5F4EC] text-[#126B57]">
                <svg className="h-6 w-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round">
                  <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" />
                </svg>
              </div>
              <div>
                <h4 className="text-sm font-bold text-[#123B35]">Secure & Reliable</h4>
                <p className="text-xs text-[#60758A] mt-0.5 leading-snug">
                  Trusted by thousands of residents and property owners.
                </p>
              </div>
            </div>

            {/* Benefit 3: Eco-Friendly Living */}
            <div className="flex items-center gap-4 py-3 sm:py-0 px-4">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-[#E5F4EC] text-[#126B57]">
                <svg className="h-6 w-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round">
                  <path d="M12 2C6.5 2 2 6.5 2 12c0 3.5 1.8 6.6 4.6 8.4C6.2 19 6 17.5 6 16c0-4.4 3.6-8 8-8 1.5 0 3 .2 4.4.6C17.6 5.8 14.5 4 12 4z" />
                </svg>
              </div>
              <div>
                <h4 className="text-sm font-bold text-[#123B35]">Eco-Friendly Living</h4>
                <p className="text-xs text-[#60758A] mt-0.5 leading-snug">
                  Green spaces, sustainable living for a healthier future.
                </p>
              </div>
            </div>

            {/* Benefit 4: 24/7 Support */}
            <div className="flex items-center gap-4 py-3 sm:py-0 px-4">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-[#E5F4EC] text-[#126B57]">
                <svg className="h-6 w-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round">
                  <path d="M3 18v-6a9 9 0 0118 0v6" />
                  <path d="M21 19a2 2 0 01-2 2h-1a2 2 0 01-2-2v-3a2 2 0 012-2h3zM3 19a2 2 0 002 2h1a2 2 0 002-2v-3a2 2 0 00-2-2H3z" />
                </svg>
              </div>
              <div>
                <h4 className="text-sm font-bold text-[#123B35]">24/7 Support</h4>
                <p className="text-xs text-[#60758A] mt-0.5 leading-snug">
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
      <section id="properties" className="w-full py-16 lg:py-20 bg-[#F8FBF9]">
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
              to="/minihouses"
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
                  {/* Property Image (Aspect Ratio ~4:3) */}
                  <div className="relative aspect-[4/3] w-full overflow-hidden bg-slate-100 rounded-t-[20px]">
                    <img
                      src={property.image}
                      alt={property.title}
                      className="h-full w-full object-cover transition-transform duration-700 ease-out group-hover:scale-105"
                      loading="lazy"
                    />

                    {/* Property type badge */}
                    <div className="absolute top-3.5 left-3.5">
                      <span
                        className={`rounded-full px-3 py-1 text-[11px] font-bold tracking-wide shadow-sm ${
                          property.type === "Mini-house"
                            ? "bg-[#126B57] text-white"
                            : "bg-[#55AEE8] text-white"
                        }`}
                      >
                        {property.type}
                      </span>
                    </div>

                    {/* Heart / favorite icon inside translucent white circular button */}
                    <button
                      type="button"
                      onClick={() => toggleFavorite(property.id)}
                      className="absolute top-3.5 right-3.5 flex h-8 w-8 items-center justify-center rounded-full bg-white/85 backdrop-blur-sm text-slate-400 hover:text-rose-500 transition-colors shadow-sm"
                      title="Add to favorites"
                    >
                      <svg
                        className="h-4 w-4"
                        viewBox="0 0 24 24"
                        fill={isFav ? "#e11d48" : "none"}
                        stroke={isFav ? "#e11d48" : "currentColor"}
                        strokeWidth={2}
                      >
                        <path d="M20.84 4.61a5.5 5.5 0 00-7.78 0L12 5.67l-1.06-1.06a5.5 5.5 0 00-7.78 7.78l1.06 1.06L12 21.23l7.78-7.78 1.06-1.06a5.5 5.5 0 000-7.78z" />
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
          LIFESTYLE SECTION: "Live Better. Live Smarter."
          ━━━━━━━━━━━━━━━━━━━━ */}
      <section id="lifestyle" className="w-full py-20 lg:py-24 bg-white border-t border-[#E1E9E6]">
        <div className="mx-auto max-w-[1360px] px-6 sm:px-10 lg:px-12">
          <div className="grid grid-cols-1 items-center gap-12 lg:grid-cols-12">
            {/* Left: Large realistic image of green residential garden / mini-house */}
            <div className="relative overflow-hidden rounded-[28px] shadow-xl lg:col-span-6">
              <img
                src="/assets/lifestyle-garden.jpg"
                alt="Green Residential Lifestyle"
                className="h-[440px] w-full object-cover"
                onError={(e) => {
                  e.currentTarget.src = "/brand-house.jpg";
                }}
              />
              <div className="absolute inset-0 bg-gradient-to-t from-[#123B35]/40 via-transparent to-transparent" />
              <div className="absolute bottom-6 left-6 rounded-2xl bg-white/90 px-4 py-2.5 backdrop-blur-md shadow-sm">
                <p className="text-xs font-bold text-[#126B57]">Eco-Conscious Living</p>
                <p className="text-[11px] text-[#60758A]">Sustainable homes integrated with nature</p>
              </div>
            </div>

            {/* Right: Text & 3 Feature Points */}
            <div className="space-y-6 lg:col-span-6">
              <span className="text-xs font-bold tracking-wider uppercase text-[#126B57]">
                Live Better. Live Smarter.
              </span>
              <h2 className="font-serif text-3xl sm:text-4xl font-bold tracking-tight text-[#123B35]">
                More than a place to stay.
              </h2>
              <p className="text-base text-[#60758A] leading-relaxed">
                SmartLiving connects residents with comfortable homes, reliable property services and smarter ways to manage everyday living.
              </p>

              {/* 3 Feature Points with Clean SVG Icons */}
              <div className="space-y-4 pt-2">
                <div className="flex items-start gap-4">
                  <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-[#E5F4EC] text-[#126B57]">
                    <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
                    </svg>
                  </div>
                  <div>
                    <h4 className="text-sm font-bold text-[#123B35]">Smart Property Management</h4>
                    <p className="text-xs text-[#60758A] mt-0.5">Automated utilities, digital contracts, and transparent monthly billing.</p>
                  </div>
                </div>

                <div className="flex items-start gap-4">
                  <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-[#E5F4EC] text-[#126B57]">
                    <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <rect x="4" y="3" width="16" height="18" rx="2" />
                      <circle cx="8" cy="12" r="1" />
                    </svg>
                  </div>
                  <div>
                    <h4 className="text-sm font-bold text-[#123B35]">Comfortable Living Spaces</h4>
                    <p className="text-xs text-[#60758A] mt-0.5">Handpicked rooms and mini-houses designed for tranquility and modern lifestyle.</p>
                  </div>
                </div>

                <div className="flex items-start gap-4">
                  <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-[#E5F4EC] text-[#126B57]">
                    <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <path d="M17 21v-2a4 4 0 00-4-4H5a4 4 0 00-4 4v2" />
                      <circle cx="9" cy="7" r="4" />
                      <path d="M23 21v-2a4 4 0 00-3-3.87" />
                    </svg>
                  </div>
                  <div>
                    <h4 className="text-sm font-bold text-[#123B35]">Connected Community</h4>
                    <p className="text-xs text-[#60758A] mt-0.5">Discover local neighborhood services, trustworthy maintenance, and AI-assisted care.</p>
                  </div>
                </div>
              </div>

              {/* CTA button */}
              <div className="pt-2">
                <Link
                  to="/register"
                  className="inline-flex items-center gap-2 rounded-full bg-[#126B57] px-7 py-3.5 text-xs font-bold text-white shadow transition-all hover:bg-[#0e5a49]"
                >
                  <span>Explore SmartLiving</span>
                  <span>→</span>
                </Link>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* ━━━━━━━━━━━━━━━━━━━━
          WHY SMARTLIVING (Soft pastel-green section)
          ━━━━━━━━━━━━━━━━━━━━ */}
      <section className="w-full py-20 lg:py-24 bg-[#F4F8F2] border-t border-[#E1E9E6]">
        <div className="mx-auto max-w-[1360px] px-6 sm:px-10 lg:px-12">
          <div className="text-center max-w-2xl mx-auto space-y-3">
            <h2 className="font-serif text-3xl sm:text-4xl font-bold tracking-tight text-[#123B35]">
              Everything you need for better living.
            </h2>
            <p className="text-sm text-[#60758A]">
              Thoughtfully crafted features to simplify renting and enhance modern living.
            </p>
          </div>

          <div className="mt-14 grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
            {/* Card 1: Save Time */}
            <div className="rounded-[22px] border border-[#E1E9E6] bg-white p-7 shadow-soft transition-all hover:border-[#126B57]/30 hover:shadow-card-hover">
              <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-[#E5F4EC] text-[#126B57]">
                <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                  <circle cx="12" cy="12" r="10" />
                  <polyline points="12 6 12 12 16 14" />
                </svg>
              </div>
              <h3 className="mt-5 text-base font-bold text-[#123B35]">Save Time</h3>
              <p className="mt-2 text-xs text-[#60758A] leading-relaxed">
                Find and manage your home faster.
              </p>
            </div>

            {/* Card 2: Reduce Costs */}
            <div className="rounded-[22px] border border-[#E1E9E6] bg-white p-7 shadow-soft transition-all hover:border-[#126B57]/30 hover:shadow-card-hover">
              <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-[#E5F4EC] text-[#126B57]">
                <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                  <line x1="12" y1="1" x2="12" y2="23" />
                  <path d="M17 5H9.5a3.5 3.5 0 000 7h5a3.5 3.5 0 010 7H6" />
                </svg>
              </div>
              <h3 className="mt-5 text-base font-bold text-[#123B35]">Reduce Costs</h3>
              <p className="mt-2 text-xs text-[#60758A] leading-relaxed">
                Transparent pricing and efficient services.
              </p>
            </div>

            {/* Card 3: Better Community */}
            <div className="rounded-[22px] border border-[#E1E9E6] bg-white p-7 shadow-soft transition-all hover:border-[#126B57]/30 hover:shadow-card-hover">
              <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-[#E5F4EC] text-[#126B57]">
                <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                  <path d="M17 21v-2a4 4 0 00-4-4H5a4 4 0 00-4 4v2" />
                  <circle cx="9" cy="7" r="4" />
                </svg>
              </div>
              <h3 className="mt-5 text-base font-bold text-[#123B35]">Better Community</h3>
              <p className="mt-2 text-xs text-[#60758A] leading-relaxed">
                Create safer and more connected living spaces.
              </p>
            </div>

            {/* Card 4: Access Anywhere */}
            <div className="rounded-[22px] border border-[#E1E9E6] bg-white p-7 shadow-soft transition-all hover:border-[#126B57]/30 hover:shadow-card-hover">
              <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-[#E5F4EC] text-[#126B57]">
                <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                  <rect x="2" y="3" width="20" height="14" rx="2" />
                  <line x1="8" y1="21" x2="16" y2="21" />
                  <line x1="12" y1="17" x2="12" y2="21" />
                </svg>
              </div>
              <h3 className="mt-5 text-base font-bold text-[#123B35]">Access Anywhere</h3>
              <p className="mt-2 text-xs text-[#60758A] leading-relaxed">
                Manage your property from any device.
              </p>
            </div>
          </div>
        </div>
      </section>

      {/* ━━━━━━━━━━━━━━━━━━━━
          EDITORIAL VISUAL ELEMENT (Magazine Style)
          ━━━━━━━━━━━━━━━━━━━━ */}
      <section className="w-full py-20 lg:py-24 bg-white">
        <div className="mx-auto max-w-[1360px] px-6 sm:px-10 lg:px-12">
          <div className="relative overflow-hidden rounded-[32px] shadow-2xl min-h-[440px] flex items-center p-8 sm:p-14 lg:p-16">
            {/* Realistic photograph of a landscaped modern home surrounded by tropical plants */}
            <img
              src="/assets/editorial-villa.jpg"
              alt="Landscaped Modern Villa"
              className="absolute inset-0 h-full w-full object-cover object-center"
              onError={(e) => {
                e.currentTarget.src = "/brand-house.jpg";
              }}
            />
            {/* Subtle editorial gradient overlay */}
            <div className="absolute inset-0 bg-gradient-to-r from-black/65 via-black/40 to-transparent" />

            {/* Editorial typography */}
            <div className="relative z-10 max-w-lg space-y-4 text-white">
              <h3
                className="text-4xl sm:text-5xl lg:text-6xl font-bold leading-tight"
                style={{ fontFamily: "'Dancing Script', 'Caveat', cursive, sans-serif" }}
              >
                Better <br />
                Management <br />
                Better Living
              </h3>

              <p className="text-sm font-semibold tracking-wider text-[#20B982] uppercase">
                Eco-friendly & intelligent living
              </p>

              <div className="pt-2">
                <Link
                  to="/register"
                  className="inline-flex items-center gap-2 rounded-full bg-white px-7 py-3 text-xs font-bold text-[#123B35] shadow hover:bg-slate-50 transition-colors"
                >
                  Explore Properties →
                </Link>
              </div>
            </div>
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
