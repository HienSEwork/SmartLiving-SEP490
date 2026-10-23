import type { NavGroupId } from "./navigation";

// Minimal stroke icons (24x24 viewBox) so the sidebar needs no icon library.
const PATHS: Record<NavGroupId | "overview", string> = {
  overview: "M3 12l9-8 9 8M5 10v10h14V10",
  account: "M12 12a4 4 0 100-8 4 4 0 000 8zM4 21c0-4 4-6 8-6s8 2 8 6",
  property: "M3 21h18M5 21V8l7-5 7 5v13M9 21v-6h6v6",
  residents: "M16 21v-2a4 4 0 00-4-4H6a4 4 0 00-4 4v2M9 11a4 4 0 100-8 4 4 0 000 8zM22 21v-2a4 4 0 00-3-3.9M16 3.1a4 4 0 010 7.8",
  billing: "M13 2L4 14h7l-1 8 9-12h-7l1-8z",
  operations: "M14.7 6.3a4 4 0 00-5.4 5.4L3 18l3 3 6.3-6.3a4 4 0 005.4-5.4l-2.6 2.6-2.4-.6-.6-2.4 2.6-2.6z",
  system: "M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z",
  external: "M12 21s-7-6.2-7-11a7 7 0 1114 0c0 4.8-7 11-7 11zM12 12.5a2.5 2.5 0 100-5 2.5 2.5 0 000 5z",
};

export function GroupIcon({ id, className = "h-4 w-4" }: { id: NavGroupId | "overview"; className?: string }) {
  return (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round"
         strokeLinejoin="round" className={className} aria-hidden="true">
      <path d={PATHS[id]} />
    </svg>
  );
}
