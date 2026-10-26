import { MANAGEMENT_ROLES, type Role } from "../features/auth";

const EVERY_PORTAL_ROLE: readonly Role[] = ["OWNER", "ADMIN", "RESIDENT", "TECHNICIAN"];

// Single source of the portal's information architecture: the sidebar, the routes, the overview cards and the
// breadcrumbs are all built from NAV_GROUPS. Add a screen here, not in several places.

export type NavGroupId = "account" | "property" | "billing" | "operations" | "external";

export interface NavItem {
  to: string;
  label: string;
  /** Feature code(s) from Report 3. */
  code: string;
  /** One-line purpose shown on the overview card and the page header. */
  summary: string;
  /** Roles that see the item; omitted = the management roles (OWNER, ADMIN). */
  roles?: readonly Role[];
  /** The route renders its own page instead of the generic feature frame. */
  customPage?: boolean;
}

export interface NavGroup {
  id: NavGroupId;
  title: string;
  description: string;
  items: NavItem[];
}

export const NAV_GROUPS: NavGroup[] = [
  {
    id: "account",
    title: "Account & Users",
    description: "Your profile, security and notifications; user administration.",
    items: [
      { to: "/profile", label: "My profile", code: "FE-02", summary: "Personal information, avatar and identity documents.", customPage: true },
      { to: "/account/password", label: "Change password", code: "FE-01", summary: "Update the password of your account.", roles: EVERY_PORTAL_ROLE, customPage: true },
      { to: "/notifications", label: "Notifications", code: "FE-19", summary: "Bills, payments, maintenance and announcements.", roles: EVERY_PORTAL_ROLE, customPage: true },
      { to: "/admin", label: "User administration", code: "FE-20", summary: "Accounts, roles, locks and audit log.", roles: ["ADMIN"], customPage: true },
    ],
  },
  {
    id: "property",
    title: "Property Management",
    description: "Mini-Houses, rooms, residents, occupancy and rental contracts.",
    items: [
      { to: "/minihouses", label: "Mini-Houses", code: "FE-03", summary: "Properties, addresses and verification.", customPage: true },
      { to: "/rooms", label: "Rooms", code: "FE-04", summary: "Room codes, prices, capacity and status.", customPage: true },
      { to: "/residents", label: "Residents", code: "FE-05", summary: "Resident records and contacts.", customPage: true },
      { to: "/occupancy", label: "Occupancy", code: "FE-06", summary: "Check-in, check-out, transfer and representatives.", customPage: true },
      { to: "/contracts", label: "Rental contracts", code: "FE-22", summary: "Contracts, deposits, renewals and termination.", customPage: true },
    ],
  },
  {
    id: "billing",
    title: "Utilities & Billing",
    description: "Electricity and water readings, invoices and monthly payments.",
    items: [
      { to: "/utility", label: "Meter readings", code: "FE-07 / FE-08", summary: "Electricity and water indexes per room and period.", customPage: true },
      { to: "/billing", label: "Invoices", code: "FE-09", summary: "Tariffs and utility bills per room and period.", customPage: true },
      { to: "/payments", label: "Monthly payments", code: "FE-23", summary: "Rent + utility dues and payment confirmation.", customPage: true },
    ],
  },
  {
    id: "operations",
    title: "Maintenance & AI",
    description: "Repair requests, technicians and AI-assisted diagnosis.",
    items: [
      { to: "/maintenance", label: "Maintenance", code: "FE-10 / FE-11", summary: "Repair requests, pending board and technician assignment.", customPage: true },
      { to: "/maintenance/history", label: "Maintenance history", code: "FE-13", summary: "Records, timelines, room history and cost assessment.", customPage: true },
      { to: "/technicians", label: "Technicians", code: "FE-14", summary: "Technician roster, specialty and availability.", customPage: true },
      { to: "/my-maintenance", label: "My repair requests", code: "FE-10 / FE-13", summary: "Report an issue in your room and follow its progress.", roles: ["RESIDENT"], customPage: true },
      { to: "/my-tasks", label: "My tasks", code: "FE-12 / FE-14", summary: "Accept, update and complete the repairs assigned to you.", roles: ["TECHNICIAN"], customPage: true },
      { to: "/ai", label: "AI diagnosis", code: "FE-21", summary: "Fault diagnosis and consumption anomaly alerts.", customPage: true },
    ],
  },
  {
    id: "external",
    title: "External Services",
    description: "Nearby places and local service providers around your properties.",
    items: [
      { to: "/discovery", label: "Dịch vụ gần đây", code: "FE-15", summary: "Find published local services near your selected location.", roles: ["OWNER", "ADMIN", "RESIDENT"], customPage: true },
      { to: "/providers", label: "Service providers", code: "FE-17", summary: "Local businesses and their verification.", roles: ["OWNER", "ADMIN", "PROVIDER"], customPage: true },
      { to: "/local-services", label: "Local services", code: "FE-18", summary: "Published service listings and categories.", roles: ["OWNER", "ADMIN", "PROVIDER"], customPage: true },
    ],
  },
];

/** Groups with only the items the role may see; empty groups are dropped. */
export function navForRole(role: Role | undefined): NavGroup[] {
  return NAV_GROUPS
    .map((group) => ({ ...group, items: group.items
      .filter((item) => role !== undefined && (item.roles ?? MANAGEMENT_ROLES).includes(role))
      .map((item) => role === "PROVIDER" && item.to === "/providers" ? { ...item, label: "Hồ sơ doanh nghiệp" }
        : role === "PROVIDER" && item.to === "/local-services" ? { ...item, label: "Dịch vụ của tôi" } : item) }))
    .filter((group) => group.items.length > 0);
}

/** Group and item of a path, for breadcrumbs. */
export function findNav(pathname: string): { group: NavGroup; item: NavItem } | undefined {
  for (const group of NAV_GROUPS) {
    const item = group.items.find((i) => i.to === pathname);
    if (item) return { group, item };
  }
  return undefined;
}
