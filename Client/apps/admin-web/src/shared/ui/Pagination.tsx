import { useEffect, useState } from "react";
import { t } from "../i18n/language";

// Client-side paging shared by every list of the portal. Page sizes stay between 10 and 20: compact table rows use
// 20, content-heavy cards fewer.

export interface PageState<T> {
  /** Items of the current page. */
  items: T[];
  page: number;
  pageCount: number;
  pageSize: number;
  total: number;
  setPage: (page: number) => void;
}

export function usePagination<T>(all: readonly T[], pageSize: number): PageState<T> {
  const [page, setPage] = useState(1);
  const total = all.length;
  const pageCount = Math.max(1, Math.ceil(total / pageSize));
  const current = Math.min(page, pageCount);

  // A new filter or search changes the list length: start again from the first page.
  useEffect(() => setPage(1), [total]);

  return {
    items: all.slice((current - 1) * pageSize, current * pageSize),
    page: current,
    pageCount,
    pageSize,
    total,
    setPage,
  };
}

/** "1 … 4 5 6 … 12": first, last and the neighbours of the current page. */
function pageNumbers(page: number, count: number): (number | "gap")[] {
  const wanted = new Set([1, count, page - 1, page, page + 1].filter((n) => n >= 1 && n <= count));
  const sorted = [...wanted].sort((a, b) => a - b);
  return sorted.flatMap((n, i) => (i > 0 && n - sorted[i - 1] > 1 ? (["gap", n] as const) : [n]));
}

/** Pager under a list. Hidden when everything fits on one page. `unit` names the items, e.g. "nhà trọ". */
export function Pagination<T>({ state, unit = t("mục"), className = "" }: { state: PageState<T>; unit?: string; className?: string }) {
  const { page, pageCount, pageSize, total, setPage } = state;
  if (pageCount <= 1) return null;

  const from = (page - 1) * pageSize + 1;
  const to = Math.min(page * pageSize, total);
  const go = (n: number) => {
    setPage(n);
  };
  const btn = "flex h-8 min-w-8 items-center justify-center rounded-lg px-2.5 text-sm font-semibold transition-colors disabled:cursor-not-allowed disabled:opacity-40";

  return (
    <nav aria-label={t("Phân trang")} className={`flex flex-wrap items-center justify-between gap-3 px-1 py-3 text-sm text-slate-600 ${className}`}>
      <span>
        {t("Hiển thị")} <b className="text-slate-900">{from}–{to}</b> / {total} {unit}
      </span>
      <div className="flex max-w-full flex-wrap items-center gap-1">
        <button type="button" className={`${btn} border border-slate-200 bg-white text-slate-700 hover:border-blue-300`} disabled={page <= 1} onClick={() => go(page - 1)}>
          {t("Trước")}
        </button>
        {pageNumbers(page, pageCount).map((n, i) =>
          n === "gap" ? (
            <span key={`gap-${i}`} className="px-1 text-slate-400">…</span>
          ) : (
            <button
              key={n}
              type="button"
              aria-current={n === page ? "page" : undefined}
              className={`${btn} ${n === page ? "bg-blue-600 text-white" : "text-slate-700 hover:bg-slate-100"}`}
              onClick={() => go(n)}
            >
              {n}
            </button>
          ),
        )}
        <button type="button" className={`${btn} border border-slate-200 bg-white text-slate-700 hover:border-blue-300`} disabled={page >= pageCount} onClick={() => go(page + 1)}>
          Sau
        </button>
      </div>
    </nav>
  );
}
