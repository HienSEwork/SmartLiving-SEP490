import { Link } from "react-router-dom";
import { GroupIcon } from "./GroupIcon";
import type { NavGroup, NavItem } from "./navigation";

type Props = { group: NavGroup; item: NavItem };

/** Placeholder of a feature screen until its owner implements it; shows where it sits in the portal. */
export function FeatureFrame({ group, item }: Props) {
  return (
    <div className="space-y-4">
      <PageHeader group={group} item={item} />
      <section className="rounded-2xl border border-dashed border-slate-300 bg-white p-8 text-slate-500">
        Khung màn hình — logic nghiệp vụ chưa triển khai.
      </section>
    </div>
  );
}

export function PageHeader({ group, item }: Props) {
  return (
    <header className="rounded-2xl border border-slate-200 bg-white p-8">
      <nav className="flex items-center gap-2 text-xs text-slate-500" aria-label="Breadcrumb">
        <Link to="/" className="hover:text-slate-800">Tổng quan</Link>
        <span aria-hidden="true">›</span>
        <span className="flex items-center gap-1.5 font-semibold text-forest-700">
          <GroupIcon id={group.id} className="h-3.5 w-3.5" />
          {group.title}
        </span>
        <span aria-hidden="true">›</span>
        <span className="text-slate-700">{item.label}</span>
      </nav>
      <p className="mt-4 text-xs font-bold tracking-[0.16em] text-forest-700">{item.code}</p>
      <h2 className="mt-1 text-2xl font-semibold text-slate-900">{item.label}</h2>
      <p className="mt-2 text-slate-500">{item.summary}</p>
    </header>
  );
}
