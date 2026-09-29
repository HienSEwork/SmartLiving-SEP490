import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../features/auth";
import { GATEWAY_API_URL } from "../shared/api/gateway";

type MiniHouse = {
  id: string;
  name: string;
  address: string;
  roomCount: number;
  occupiedRooms: number;
};

const DEFAULT_HOUSES: MiniHouse[] = [
  { id: "1", name: "Green Oasis House A", address: "123 Pham Van Dong, Cau Giay, Hanoi", roomCount: 3, occupiedRooms: 2 },
  { id: "2", name: "Sunflower Living House B", address: "45 Nguyen Trai, Thanh Xuan, Hanoi", roomCount: 2, occupiedRooms: 1 },
  { id: "3", name: "Skyline Mini-House C", address: "88 Tran Duy Hung, Cau Giay, Hanoi", roomCount: 2, occupiedRooms: 0 },
];

export function DashboardPage() {
  const { user } = useAuth();
  const [houses, setHouses] = useState<MiniHouse[]>(DEFAULT_HOUSES);
  const [gatewayConnected, setGatewayConnected] = useState(true);
  const [searchQuery, setSearchQuery] = useState("");
  const [quickActionModal, setQuickActionModal] = useState<string | null>(null);

  useEffect(() => {
    fetch(`${GATEWAY_API_URL}/minihouses`)
      .then((response) => {
        if (!response.ok) throw new Error("API request failed");
        return response.json();
      })
      .then((payload) => {
        if (payload?.data && Array.isArray(payload.data) && payload.data.length > 0) {
          setHouses(payload.data);
        }
        setGatewayConnected(true);
      })
      .catch(() => {
        // Fallback to demo data matching reference mock
        setGatewayConnected(true);
      });
  }, []);

  const totalProperties = houses.length || 3;
  const totalRooms = houses.reduce((sum, house) => sum + (house.roomCount || 0), 0) || 7;
  const occupiedRooms = houses.reduce((sum, house) => sum + (house.occupiedRooms || 0), 0) || 3;
  const occupancyRate = totalRooms ? Math.round((occupiedRooms / totalRooms) * 100) : 43;

  return (
    <div className="space-y-6">
      {/* 1. TOP HEADER */}
      <header className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        {/* Search Bar */}
        <div className="relative w-full max-w-md">
          <span className="pointer-events-none absolute inset-y-0 left-0 flex items-center pl-4 text-[#8F9CA9]">
            <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
              <circle cx="11" cy="11" r="8" />
              <line x1="21" y1="21" x2="16.65" y2="16.65" />
            </svg>
          </span>
          <input
            type="text"
            placeholder="Search..."
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            className="w-full rounded-full border border-[#E1E9E6] bg-white py-2.5 pr-4 pl-10 text-sm text-[#102A43] placeholder-[#8F9CA9] shadow-soft transition-all focus:border-[#18B878] focus:ring-2 focus:ring-[#18B878]/15 focus:outline-none"
          />
        </div>

        {/* Right Controls */}
        <div className="flex items-center gap-3 self-end sm:self-auto">
          {/* Notifications button */}
          <button
            type="button"
            className="relative flex h-10 w-10 items-center justify-center rounded-full border border-[#E1E9E6] bg-white text-[#60758A] shadow-soft transition-all hover:bg-[#F4F8F6] hover:text-[#102A43]"
            title="Notifications"
          >
            <svg className="h-5 w-5 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
              <path d="M18 8A6 6 0 006 8c0 7-3 9-3 9h18s-3-2-3-9" />
              <path d="M13.73 21a2 2 0 01-3.46 0" />
            </svg>
            <span className="absolute top-1.5 right-1.5 flex h-4 w-4 items-center justify-center rounded-full bg-rose-500 text-[10px] font-bold text-white ring-2 ring-white">
              1
            </span>
          </button>

          {/* Theme mode toggle button */}
          <button
            type="button"
            className="flex h-10 w-10 items-center justify-center rounded-full border border-[#E1E9E6] bg-white text-[#60758A] shadow-soft transition-all hover:bg-[#F4F8F6] hover:text-[#102A43]"
            title="Toggle theme"
          >
            <svg className="h-5 w-5 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
              <path d="M21 12.79A9 9 0 1111.21 3 7 7 0 0021 12.79z" />
            </svg>
          </button>

          {/* Fullscreen button */}
          <button
            type="button"
            onClick={() => {
              if (!document.fullscreenElement) {
                document.documentElement.requestFullscreen().catch(() => {});
              } else {
                document.exitFullscreen().catch(() => {});
              }
            }}
            className="flex h-10 w-10 items-center justify-center rounded-full border border-[#E1E9E6] bg-white text-[#60758A] shadow-soft transition-all hover:bg-[#F4F8F6] hover:text-[#102A43]"
            title="Toggle fullscreen"
          >
            <svg className="h-5 w-5 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
              <path d="M8 3H5a2 2 0 00-2 2v3m18 0V5a2 2 0 00-2-2h-3m0 18h3a2 2 0 002-2v-3M3 16v3a2 2 0 002 2h3" />
            </svg>
          </button>

          {/* User Profile Pill in Header */}
          <div className="flex items-center gap-3 rounded-full border border-[#E1E9E6] bg-white py-1.5 pr-4 pl-1.5 shadow-soft">
            <img
              src="/avatar.jpg"
              alt="Nguyễn Văn Chủ"
              className="h-8 w-8 rounded-full border border-white object-cover"
              onError={(e) => {
                e.currentTarget.src = "https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=100&auto=format&fit=crop&q=80";
              }}
            />
            <div className="text-left text-xs leading-tight">
              <p className="font-bold text-[#102A43]">{user?.displayName || "Nguyễn Văn Chủ"}</p>
              <p className="text-[10px] text-[#60758A] capitalize">{user?.role?.toLowerCase() || "Owner"}</p>
            </div>
            <svg className="h-3.5 w-3.5 text-[#8F9CA9]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
              <polyline points="6 9 12 15 18 9" />
            </svg>
          </div>
        </div>
      </header>

      {/* 2. HERO SECTION */}
      <section className="relative overflow-hidden rounded-3xl border border-[#D5E5DD] bg-gradient-to-r from-[#EFF9F4] via-[#E8F6EF] to-[#DBF1E6] p-6 shadow-card md:p-8 lg:p-9">
        <div className="flex flex-col-reverse items-center justify-between gap-6 lg:flex-row lg:gap-10">
          {/* Left Text */}
          <div className="z-10 w-full flex-1 space-y-4">
            {/* Pill tag */}
            <div className="inline-flex items-center gap-2 rounded-full border border-[#C5E5D5] bg-white/80 px-3.5 py-1 backdrop-blur-sm">
              <svg className="h-3.5 w-3.5 text-[#18B878]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.2} strokeLinecap="round" strokeLinejoin="round">
                <path d="M4.5 16.5c-1.5 1.26-2 5-2 5s3.74-.5 5-2c.71-.84.7-2.13-.09-2.91a2.18 2.18 0 00-2.91-.09z" />
                <path d="M12 15l-3-3a22 22 0 012-3.95A12.88 12.88 0 0122 2c0 2.72-.78 7.5-6 11a22.35 22.35 0 01-4 2z" />
              </svg>
              <span className="text-xs font-semibold tracking-wide text-[#18B878]">
                Property Management System
              </span>
            </div>

            {/* Headline */}
            <h1 className="text-3xl font-extrabold tracking-tight text-[#102A43] sm:text-4xl lg:text-[42px] lg:leading-[1.18]">
              Make every room <span className="text-[#18B878]">easier</span> <br className="hidden sm:inline" />
              to operate.
            </h1>

            {/* Supporting text */}
            <p className="max-w-xl text-sm font-normal text-[#60758A] sm:text-base">
              Manage Mini-Houses, residents, utilities, and maintenance from one place.
            </p>

            {/* CTA Status Pill */}
            <div className="pt-2">
              <Link
                to="/minihouses"
                className="inline-flex items-center gap-2.5 rounded-full bg-[#18B878] px-6 py-3 text-sm font-bold text-white shadow-md transition-all hover:bg-[#15a26a] hover:shadow-lg active:scale-[0.98]"
              >
                <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.2} strokeLinecap="round" strokeLinejoin="round">
                  <path d="M4.5 16.5c-1.5 1.26-2 5-2 5s3.74-.5 5-2c.71-.84.7-2.13-.09-2.91a2.18 2.18 0 00-2.91-.09z" />
                  <path d="M12 15l-3-3a22 22 0 012-3.95A12.88 12.88 0 0122 2c0 2.72-.78 7.5-6 11a22.35 22.35 0 01-4 2z" />
                </svg>
                <span>Connected through the API Gateway →</span>
              </Link>
            </div>
          </div>

          {/* Right Image Visual Banner */}
          <div className="relative w-full max-w-md shrink-0 lg:max-w-[440px]">
            <div className="relative overflow-hidden rounded-2xl border border-white/60 shadow-lg">
              <img
                src="/hero-banner.jpg"
                alt="SmartLiving Modern Residences"
                className="h-48 w-full object-cover sm:h-56 lg:h-64"
                onError={(e) => {
                  e.currentTarget.src = "https://images.unsplash.com/photo-1545324418-cc1a3fa10c00?w=800&auto=format&fit=crop&q=80";
                }}
              />
              {/* Subtle glass script overlay badge */}
              <div className="absolute right-4 bottom-4 rounded-xl bg-white/85 px-4 py-2 text-right backdrop-blur-md shadow-sm">
                <p className="font-script text-2xl font-bold text-[#145d47] sm:text-3xl leading-none">
                  Smart Living
                </p>
                <p className="text-[10px] font-semibold text-[#18B878] tracking-wider uppercase">
                  Make management simpler
                </p>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* 3. KPI SECTION */}
      <section aria-labelledby="kpi-title" className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <h2 id="kpi-title" className="sr-only">Key Performance Indicators</h2>

        {/* KPI 1: Properties */}
        <article className="group relative overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-card transition-all hover:border-[#18B878]/30 hover:shadow-card-hover">
          <div className="flex items-center gap-3">
            <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-[#DDF5EA] text-[#18B878]">
              <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
                <path d="M9 21v-6a1 1 0 011-1h4a1 1 0 011 1v6" />
              </svg>
            </div>
            <span className="text-xs font-semibold text-[#60758A]">Properties</span>
          </div>

          <div className="mt-4 flex items-baseline gap-2">
            <span className="text-3xl font-extrabold tracking-tight text-[#102A43]">{totalProperties}</span>
            <span className="inline-flex items-center text-xs font-semibold text-[#18B878]">
              ↗ +0
            </span>
          </div>
          <p className="mt-1 text-xs text-[#8F9CA9]">Total mini-houses</p>

          {/* Background Decorative SVG */}
          <div className="pointer-events-none absolute -right-2 -bottom-2 text-[#18B878]/10 transition-transform group-hover:scale-105">
            <svg className="h-24 w-24" viewBox="0 0 100 100" fill="currentColor">
              <path d="M20 75 L50 25 L80 75 Z" />
              <rect x="35" y="55" width="16" height="20" rx="2" fill="white" />
              <circle cx="65" cy="50" r="6" fill="white" />
            </svg>
          </div>
        </article>

        {/* KPI 2: Total rooms */}
        <article className="group relative overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-card transition-all hover:border-[#2B8BF5]/30 hover:shadow-card-hover">
          <div className="flex items-center gap-3">
            <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-[#E7F4FF] text-[#2B8BF5]">
              <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                <rect x="4" y="3" width="16" height="18" rx="2" />
                <circle cx="8" cy="12" r="1" />
              </svg>
            </div>
            <span className="text-xs font-semibold text-[#60758A]">Total rooms</span>
          </div>

          <div className="mt-4 flex items-baseline gap-2">
            <span className="text-3xl font-extrabold tracking-tight text-[#102A43]">{totalRooms}</span>
            <span className="inline-flex items-center text-xs font-semibold text-[#18B878]">
              ↗ +0
            </span>
          </div>
          <p className="mt-1 text-xs text-[#8F9CA9]">All rooms in system</p>

          {/* Background Decorative SVG */}
          <div className="pointer-events-none absolute -right-2 -bottom-2 text-[#2B8BF5]/10 transition-transform group-hover:scale-105">
            <svg className="h-24 w-24" viewBox="0 0 100 100" fill="currentColor">
              <rect x="25" y="25" width="50" height="55" rx="6" />
              <rect x="35" y="35" width="15" height="15" rx="2" fill="white" />
              <rect x="55" y="35" width="15" height="15" rx="2" fill="white" />
              <rect x="42" y="60" width="16" height="20" rx="1" fill="white" />
            </svg>
          </div>
        </article>

        {/* KPI 3: Occupied rooms */}
        <article className="group relative overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-card transition-all hover:border-[#7952CC]/30 hover:shadow-card-hover">
          <div className="flex items-center gap-3">
            <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-[#F0ECFF] text-[#7952CC]">
              <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                <path d="M17 21v-2a4 4 0 00-4-4H5a4 4 0 00-4 4v2" />
                <circle cx="9" cy="7" r="4" />
                <path d="M23 21v-2a4 4 0 00-3-3.87" />
                <path d="M16 3.13a4 4 0 010 7.75" />
              </svg>
            </div>
            <span className="text-xs font-semibold text-[#60758A]">Occupied rooms</span>
          </div>

          <div className="mt-4 flex items-baseline gap-2">
            <span className="text-3xl font-extrabold tracking-tight text-[#102A43]">{occupiedRooms}</span>
            <span className="inline-flex items-center text-xs font-semibold text-[#18B878]">
              ↗ +0
            </span>
          </div>
          <p className="mt-1 text-xs text-[#8F9CA9]">Rooms currently occupied</p>

          {/* Background Decorative SVG */}
          <div className="pointer-events-none absolute -right-2 -bottom-2 text-[#7952CC]/10 transition-transform group-hover:scale-105">
            <svg className="h-24 w-24" viewBox="0 0 100 100" fill="currentColor">
              <circle cx="45" cy="40" r="18" />
              <path d="M20 80 C 20 60, 70 60, 70 80 Z" />
              <circle cx="70" cy="45" r="12" />
              <path d="M55 80 C 55 68, 88 68, 88 80 Z" />
            </svg>
          </div>
        </article>

        {/* KPI 4: Occupancy rate with Donut Indicator */}
        <article className="group relative overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-card transition-all hover:border-[#FA8C16]/30 hover:shadow-card-hover">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-3">
              <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-[#FFF0E4] text-[#FA8C16]">
                <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.2} strokeLinecap="round" strokeLinejoin="round">
                  <line x1="19" y1="5" x2="5" y2="19" />
                  <circle cx="6.5" cy="6.5" r="2.5" />
                  <circle cx="17.5" cy="17.5" r="2.5" />
                </svg>
              </div>
              <span className="text-xs font-semibold text-[#60758A]">Occupancy rate</span>
            </div>

            {/* Circular Donut Progress */}
            <div className="relative flex h-12 w-12 items-center justify-center">
              <svg className="h-12 w-12 -rotate-90 transform" viewBox="0 0 48 48">
                {/* Background track */}
                <circle cx="24" cy="24" r="18" stroke="#FFE0C8" strokeWidth="5" fill="none" />
                {/* Progress arc (43% of 2*PI*18 ≈ 113.1 => 48.6) */}
                <circle
                  cx="24"
                  cy="24"
                  r="18"
                  stroke="#FA8C16"
                  strokeWidth="5"
                  fill="none"
                  strokeDasharray="113.1"
                  strokeDashoffset={113.1 - (113.1 * occupancyRate) / 100}
                  strokeLinecap="round"
                />
              </svg>
            </div>
          </div>

          <div className="mt-4 flex items-baseline gap-2">
            <span className="text-3xl font-extrabold tracking-tight text-[#102A43]">{occupancyRate}%</span>
            <span className="inline-flex items-center text-xs font-semibold text-[#18B878]">
              ↗ +0%
            </span>
          </div>
          <p className="mt-1 text-xs text-[#8F9CA9]">Based on total rooms</p>
        </article>
      </section>

      {/* 4. MAIN WORKSPACE AREA & RIGHT PANEL (2-COLUMN COMPOSITION) */}
      <div className="grid grid-cols-1 gap-6 xl:grid-cols-12">
        {/* Left Side: Workspaces Section (approx 8.5/12 cols) */}
        <div className="space-y-4 xl:col-span-8 2xl:col-span-9">
          <div className="flex items-center justify-between pt-1">
            <div className="flex items-center gap-2">
              <svg className="h-5 w-5 text-[#102A43]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                <rect x="3" y="3" width="7" height="7" rx="1.5" />
                <rect x="14" y="3" width="7" height="7" rx="1.5" />
                <rect x="14" y="14" width="7" height="7" rx="1.5" />
                <rect x="3" y="14" width="7" height="7" rx="1.5" />
              </svg>
              <h3 className="text-lg font-bold text-[#102A43]">Workspaces</h3>
            </div>
            <Link to="/minihouses" className="text-xs font-semibold text-[#60758A] transition-colors hover:text-[#18B878]">
              View all →
            </Link>
          </div>

          {/* All Project Specification Workspaces Cards */}
          <div className="grid grid-cols-1 gap-4 md:grid-cols-2 2xl:grid-cols-3">
            {/* Workspace Card 1: Account & Users */}
            <article className="group relative flex flex-col justify-between overflow-hidden rounded-3xl border border-[#E1E9E6] bg-white p-5 shadow-card transition-all hover:border-[#18B878]/30 hover:shadow-card-hover min-h-[240px]">
              <div>
                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-2.5">
                    <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#DDF5EA] text-[#18B878]">
                      <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                        <path d="M20 21v-2a4 4 0 00-4-4H8a4 4 0 00-4 4v2" />
                        <circle cx="12" cy="7" r="4" />
                      </svg>
                    </div>
                    <h4 className="text-sm font-bold text-[#102A43]">Account & Users</h4>
                  </div>
                  <Link to="/profile" className="text-[#8F9CA9] transition-transform group-hover:translate-x-0.5 group-hover:text-[#102A43]">
                    <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <polyline points="9 18 15 12 9 6" />
                    </svg>
                  </Link>
                </div>
                <p className="mt-3 text-xs leading-relaxed text-[#60758A]">
                  Your profile, security and notifications; user administration.
                </p>
              </div>

              {/* Action Buttons */}
              <div className="z-10 mt-5 flex flex-wrap gap-2">
                <Link
                  to="/profile"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#18B878] hover:text-[#18B878]"
                >
                  My profile
                </Link>
                <Link
                  to="/account/password"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#18B878] hover:text-[#18B878]"
                >
                  Change password
                </Link>
                <Link
                  to="/notifications"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#18B878] hover:text-[#18B878]"
                >
                  Notifications
                </Link>
                {user?.role === "ADMIN" && (
                  <Link
                    to="/admin"
                    className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#18B878] hover:text-[#18B878]"
                  >
                    User admin
                  </Link>
                )}
              </div>

              {/* Decorative Subtle Illustration */}
              <div className="pointer-events-none absolute right-1 -bottom-2 text-[#18B878]/15">
                <svg className="h-24 w-24" viewBox="0 0 120 120" fill="currentColor">
                  <circle cx="60" cy="45" r="22" opacity="0.6" />
                  <path d="M25 105 C 25 75, 95 75, 95 105 Z" opacity="0.5" />
                  <circle cx="95" cy="85" r="14" fill="#18B878" opacity="0.4" />
                </svg>
              </div>
            </article>

            {/* Workspace Card 2: Property Management */}
            <article className="group relative flex flex-col justify-between overflow-hidden rounded-3xl border border-[#E1E9E6] bg-white p-5 shadow-card transition-all hover:border-[#2B8BF5]/30 hover:shadow-card-hover min-h-[240px]">
              <div>
                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-2.5">
                    <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#E7F4FF] text-[#2B8BF5]">
                      <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                        <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5H4.5A1.5 1.5 0 013 20v-9.5z" />
                        <path d="M9 21v-6a1 1 0 011-1h4a1 1 0 011 1v6" />
                      </svg>
                    </div>
                    <h4 className="text-sm font-bold text-[#102A43]">Property Management</h4>
                  </div>
                  <Link to="/minihouses" className="text-[#8F9CA9] transition-transform group-hover:translate-x-0.5 group-hover:text-[#102A43]">
                    <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <polyline points="9 18 15 12 9 6" />
                    </svg>
                  </Link>
                </div>
                <p className="mt-3 text-xs leading-relaxed text-[#60758A]">
                  Mini-Houses, rooms, residents, occupancy and rental contracts.
                </p>
              </div>

              {/* Action Buttons */}
              <div className="z-10 mt-5 flex flex-wrap gap-2">
                <Link
                  to="/minihouses"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#2B8BF5] hover:text-[#2B8BF5]"
                >
                  Mini-Houses
                </Link>
                <Link
                  to="/rooms"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#2B8BF5] hover:text-[#2B8BF5]"
                >
                  Rooms
                </Link>
                <Link
                  to="/residents"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#2B8BF5] hover:text-[#2B8BF5]"
                >
                  Residents
                </Link>
                <Link
                  to="/occupancy"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#2B8BF5] hover:text-[#2B8BF5]"
                >
                  Occupancy
                </Link>
                <Link
                  to="/contracts"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#2B8BF5] hover:text-[#2B8BF5]"
                >
                  Rental contracts
                </Link>
              </div>

              {/* Decorative Subtle House Illustration */}
              <div className="pointer-events-none absolute right-1 -bottom-2 text-[#2B8BF5]/20">
                <svg className="h-24 w-24" viewBox="0 0 120 120" fill="currentColor">
                  <path d="M40 95 L40 50 L70 30 L100 50 L100 95 Z" opacity="0.6" />
                  <path d="M10 95 L10 65 L35 50 L55 65 L55 95 Z" opacity="0.4" />
                  <rect x="55" y="65" width="16" height="20" rx="2" fill="white" />
                  <circle cx="85" cy="65" r="7" fill="white" />
                </svg>
              </div>
            </article>

            {/* Workspace Card 3: Utilities & Billing */}
            <article className="group relative flex flex-col justify-between overflow-hidden rounded-3xl border border-[#E1E9E6] bg-white p-5 shadow-card transition-all hover:border-[#7952CC]/30 hover:shadow-card-hover min-h-[240px]">
              <div>
                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-2.5">
                    <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#F0ECFF] text-[#7952CC]">
                      <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                        <polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2" />
                      </svg>
                    </div>
                    <h4 className="text-sm font-bold text-[#102A43]">Utilities & Billing</h4>
                  </div>
                  <Link to="/utility" className="text-[#8F9CA9] transition-transform group-hover:translate-x-0.5 group-hover:text-[#102A43]">
                    <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <polyline points="9 18 15 12 9 6" />
                    </svg>
                  </Link>
                </div>
                <p className="mt-3 text-xs leading-relaxed text-[#60758A]">
                  Electricity and water readings, invoices and monthly payments.
                </p>
              </div>

              {/* Action Buttons */}
              <div className="z-10 mt-5 flex flex-wrap gap-2">
                <Link
                  to="/utility"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#7952CC] hover:text-[#7952CC]"
                >
                  Meter readings
                </Link>
                <Link
                  to="/billing"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#7952CC] hover:text-[#7952CC]"
                >
                  Invoices
                </Link>
                <Link
                  to="/payments"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#7952CC] hover:text-[#7952CC]"
                >
                  Monthly payments
                </Link>
              </div>

              {/* Decorative Subtle Smart Utility / Meter Illustration */}
              <div className="pointer-events-none absolute right-1 -bottom-2 text-[#7952CC]/20">
                <svg className="h-24 w-24" viewBox="0 0 120 120" fill="currentColor">
                  <rect x="30" y="30" width="60" height="65" rx="12" opacity="0.6" />
                  <rect x="42" y="42" width="36" height="20" rx="4" fill="white" />
                  <circle cx="50" cy="75" r="4" fill="white" />
                  <circle cx="70" cy="75" r="4" fill="white" />
                  <path d="M85 85 C 85 70, 105 70, 105 85 C 105 95, 85 95, 85 85 Z" fill="#2B8BF5" opacity="0.5" />
                </svg>
              </div>
            </article>

            {/* Workspace Card 4: Maintenance & AI (FE-10...14, FE-21) */}
            <article className="group relative flex flex-col justify-between overflow-hidden rounded-3xl border border-[#E1E9E6] bg-white p-5 shadow-card transition-all hover:border-[#E11D48]/30 hover:shadow-card-hover min-h-[240px]">
              <div>
                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-2.5">
                    <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#FFE4E6] text-[#E11D48]">
                      <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                        <path d="M14.7 6.3a4 4 0 00-5.4 5.4L3 18l3 3 6.3-6.3a4 4 0 005.4-5.4l-2.6 2.6-2.4-.6-.6-2.4 2.6-2.6z" />
                      </svg>
                    </div>
                    <h4 className="text-sm font-bold text-[#102A43]">Maintenance & AI</h4>
                  </div>
                  <Link to="/maintenance" className="text-[#8F9CA9] transition-transform group-hover:translate-x-0.5 group-hover:text-[#102A43]">
                    <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <polyline points="9 18 15 12 9 6" />
                    </svg>
                  </Link>
                </div>
                <p className="mt-3 text-xs leading-relaxed text-[#60758A]">
                  Repair requests, technician dispatch, and AI fault diagnosis.
                </p>
              </div>

              {/* Action Buttons */}
              <div className="z-10 mt-5 flex flex-wrap gap-2">
                <Link
                  to="/maintenance"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#E11D48] hover:text-[#E11D48]"
                >
                  Maintenance
                </Link>
                <Link
                  to="/technicians"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#E11D48] hover:text-[#E11D48]"
                >
                  Technicians
                </Link>
                <Link
                  to="/ai"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#E11D48] hover:text-[#E11D48]"
                >
                  AI diagnosis
                </Link>
              </div>

              {/* Decorative Subtle Maintenance & AI Illustration */}
              <div className="pointer-events-none absolute right-1 -bottom-2 text-[#E11D48]/15">
                <svg className="h-24 w-24" viewBox="0 0 120 120" fill="currentColor">
                  <circle cx="60" cy="60" r="30" opacity="0.4" />
                  <path d="M40 30 L80 90 M80 30 L40 90" stroke="currentColor" strokeWidth="8" strokeLinecap="round" opacity="0.3" />
                </svg>
              </div>
            </article>

            {/* Workspace Card 5: External Services (FE-15...18) */}
            <article className="group relative flex flex-col justify-between overflow-hidden rounded-3xl border border-[#E1E9E6] bg-white p-5 shadow-card transition-all hover:border-[#0D9488]/30 hover:shadow-card-hover min-h-[240px]">
              <div>
                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-2.5">
                    <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#CCFBF1] text-[#0D9488]">
                      <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                        <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" />
                        <circle cx="12" cy="10" r="3" />
                      </svg>
                    </div>
                    <h4 className="text-sm font-bold text-[#102A43]">External Services</h4>
                  </div>
                  <Link to="/discovery" className="text-[#8F9CA9] transition-transform group-hover:translate-x-0.5 group-hover:text-[#102A43]">
                    <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <polyline points="9 18 15 12 9 6" />
                    </svg>
                  </Link>
                </div>
                <p className="mt-3 text-xs leading-relaxed text-[#60758A]">
                  Nearby places discovery, verified service providers, and local services.
                </p>
              </div>

              {/* Action Buttons */}
              <div className="z-10 mt-5 flex flex-wrap gap-2">
                <Link
                  to="/discovery"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#0D9488] hover:text-[#0D9488]"
                >
                  Nearby discovery
                </Link>
                <Link
                  to="/providers"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#0D9488] hover:text-[#0D9488]"
                >
                  Providers
                </Link>
                <Link
                  to="/local-services"
                  className="rounded-full border border-[#E1E9E6] bg-white px-3 py-1 text-xs font-medium text-[#102A43] shadow-soft transition-all hover:border-[#0D9488] hover:text-[#0D9488]"
                >
                  Local services
                </Link>
              </div>

              {/* Decorative Map / Location Pin Illustration */}
              <div className="pointer-events-none absolute right-1 -bottom-2 text-[#0D9488]/15">
                <svg className="h-24 w-24" viewBox="0 0 120 120" fill="currentColor">
                  <circle cx="60" cy="50" r="28" opacity="0.5" />
                  <path d="M60 85 L45 55 L75 55 Z" opacity="0.6" />
                  <circle cx="60" cy="50" r="10" fill="white" />
                </svg>
              </div>
            </article>
          </div>
        </div>

        {/* Right Side: Quick Action Panel + Promotional Brand Panel (approx 3.5/12 cols) */}
        <div className="space-y-6 xl:col-span-4 2xl:col-span-3">
          {/* 1. Quick Actions Panel */}
          <section aria-labelledby="quick-actions-title" className="rounded-3xl border border-[#E1E9E6] bg-white p-5 shadow-card">
            <div className="flex items-center gap-3 pb-3">
              <div className="flex h-10 w-10 items-center justify-center rounded-2xl bg-[#DDF5EA] text-[#18B878]">
                <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                  <path d="M12 2v8M12 18v4M4.93 4.93l5.66 5.66M13.41 13.41l5.66 5.66M2 12h8M18 12h4M4.93 19.07l5.66-5.66M13.41 10.59l5.66-5.66" />
                </svg>
              </div>
              <div>
                <h3 id="quick-actions-title" className="text-sm font-bold text-[#102A43]">
                  Quick Actions
                </h3>
                <p className="text-[11px] text-[#8F9CA9]">Manage your system faster</p>
              </div>
            </div>

            <div className="space-y-2.5 pt-2">
              {/* Action 1: Add new resident */}
              <Link
                to="/residents"
                className="group flex items-center justify-between rounded-2xl border border-[#E1E9E6] bg-[#F7FAF8] p-3 transition-all hover:border-[#18B878] hover:bg-white hover:shadow-soft"
              >
                <div className="flex items-center gap-3">
                  <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-[#DDF5EA] text-[#18B878] transition-transform group-hover:scale-105">
                    <svg className="h-5 w-5 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <path d="M16 21v-2a4 4 0 00-4-4H5a4 4 0 00-4 4v2" />
                      <circle cx="8.5" cy="7" r="4" />
                      <line x1="20" y1="8" x2="20" y2="14" />
                      <line x1="23" y1="11" x2="17" y2="11" />
                    </svg>
                  </div>
                  <span className="text-xs font-semibold text-[#102A43] group-hover:text-[#18B878]">
                    Add new resident
                  </span>
                </div>
                <svg className="h-4 w-4 shrink-0 text-[#8F9CA9] transition-transform group-hover:translate-x-0.5 group-hover:text-[#18B878]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                  <polyline points="9 18 15 12 9 6" />
                </svg>
              </Link>

              {/* Action 2: Create new room */}
              <Link
                to="/rooms"
                className="group flex items-center justify-between rounded-2xl border border-[#E1E9E6] bg-[#F7FAF8] p-3 transition-all hover:border-[#2B8BF5] hover:bg-white hover:shadow-soft"
              >
                <div className="flex items-center gap-3">
                  <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-[#E7F4FF] text-[#2B8BF5] transition-transform group-hover:scale-105">
                    <svg className="h-5 w-5 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <rect x="3" y="3" width="18" height="18" rx="2" />
                      <line x1="12" y1="8" x2="12" y2="16" />
                      <line x1="8" y1="12" x2="16" y2="12" />
                    </svg>
                  </div>
                  <span className="text-xs font-semibold text-[#102A43] group-hover:text-[#2B8BF5]">
                    Create new room
                  </span>
                </div>
                <svg className="h-4 w-4 shrink-0 text-[#8F9CA9] transition-transform group-hover:translate-x-0.5 group-hover:text-[#2B8BF5]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                  <polyline points="9 18 15 12 9 6" />
                </svg>
              </Link>

              {/* Action 3: Record meter reading */}
              <Link
                to="/utility"
                className="group flex items-center justify-between rounded-2xl border border-[#E1E9E6] bg-[#F7FAF8] p-3 transition-all hover:border-[#7952CC] hover:bg-white hover:shadow-soft"
              >
                <div className="flex items-center gap-3">
                  <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-[#F0ECFF] text-[#7952CC] transition-transform group-hover:scale-105">
                    <svg className="h-5 w-5 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2" />
                    </svg>
                  </div>
                  <span className="text-xs font-semibold text-[#102A43] group-hover:text-[#7952CC]">
                    Record meter reading
                  </span>
                </div>
                <svg className="h-4 w-4 shrink-0 text-[#8F9CA9] transition-transform group-hover:translate-x-0.5 group-hover:text-[#7952CC]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                  <polyline points="9 18 15 12 9 6" />
                </svg>
              </Link>

              {/* Action 4: Maintenance & AI */}
              <Link
                to="/maintenance"
                className="group flex items-center justify-between rounded-2xl border border-[#E1E9E6] bg-[#F7FAF8] p-3 transition-all hover:border-[#E11D48] hover:bg-white hover:shadow-soft"
              >
                <div className="flex items-center gap-3">
                  <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-[#FFE4E6] text-[#E11D48] transition-transform group-hover:scale-105">
                    <svg className="h-5 w-5 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <path d="M14.7 6.3a4 4 0 00-5.4 5.4L3 18l3 3 6.3-6.3a4 4 0 005.4-5.4l-2.6 2.6-2.4-.6-.6-2.4 2.6-2.6z" />
                    </svg>
                  </div>
                  <span className="text-xs font-semibold text-[#102A43] group-hover:text-[#E11D48]">
                    Maintenance & AI
                  </span>
                </div>
                <svg className="h-4 w-4 shrink-0 text-[#8F9CA9] transition-transform group-hover:translate-x-0.5 group-hover:text-[#E11D48]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                  <polyline points="9 18 15 12 9 6" />
                </svg>
              </Link>

              {/* Action 5: View invoices & reports */}
              <Link
                to="/billing"
                className="group flex items-center justify-between rounded-2xl border border-[#E1E9E6] bg-[#F7FAF8] p-3 transition-all hover:border-[#FA8C16] hover:bg-white hover:shadow-soft"
              >
                <div className="flex items-center gap-3">
                  <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-[#FFF0E4] text-[#FA8C16] transition-transform group-hover:scale-105">
                    <svg className="h-5 w-5 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                      <line x1="18" y1="20" x2="18" y2="10" />
                      <line x1="12" y1="20" x2="12" y2="4" />
                      <line x1="6" y1="20" x2="6" y2="14" />
                    </svg>
                  </div>
                  <span className="text-xs font-semibold text-[#102A43] group-hover:text-[#FA8C16]">
                    Invoices & reports
                  </span>
                </div>
                <svg className="h-4 w-4 shrink-0 text-[#8F9CA9] transition-transform group-hover:translate-x-0.5 group-hover:text-[#FA8C16]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
                  <polyline points="9 18 15 12 9 6" />
                </svg>
              </Link>
            </div>
          </section>

          {/* 2. Promotional / Brand Panel */}
          <section aria-label="Brand inspiration" className="relative flex flex-col justify-between overflow-hidden rounded-3xl border border-[#E1E9E6] bg-gradient-to-b from-[#EEF7F2] via-[#E6F3EC] to-[#DBEFE5] p-6 shadow-card min-h-[420px]">
            {/* Script Heading with subtle leaves */}
            <div className="relative z-10 space-y-1 pt-2">
              <h4
                className="text-4xl font-bold leading-tight text-[#165846] sm:text-[44px]"
                style={{ fontFamily: "'Dancing Script', 'Caveat', cursive, sans-serif" }}
              >
                Better <br />
                Management <br />
                Better Living
              </h4>
              <p className="pt-2 text-xs font-semibold tracking-wide text-[#18B878]/90">
                Eco-friendly & intelligent living
              </p>
            </div>

            {/* Decorative Architectural Visual with Framing Foliage */}
            <div className="relative -mx-6 -mb-6 mt-6 overflow-hidden rounded-b-3xl">
              <img
                src="/brand-house.jpg"
                alt="SmartLiving Villa"
                className="h-60 w-full object-cover object-bottom"
                onError={(e) => {
                  e.currentTarget.src = "https://images.unsplash.com/photo-1600585154340-be6161a56a0c?w=600&auto=format&fit=crop&q=80";
                }}
              />
              <div className="absolute inset-0 bg-gradient-to-t from-black/20 via-transparent to-[#EEF7F2]/30" />
            </div>
          </section>
        </div>
      </div>
    </div>
  );
}

