import { useEffect, useId, useRef, useState, type CSSProperties } from "react";
import { createPortal } from "react-dom";
import { ChevronDown, Check } from "lucide-react";
import { language, setLanguage, type Language } from "./language";

// Flags are drawn inline (no image request, sharp at any size). Vietnam: red with a yellow star.
// English: the United Kingdom flag, simplified.
function VietnamFlag({ className }: { className?: string }) {
  return (
    <svg viewBox="0 0 30 20" className={className} aria-hidden="true">
      <rect width="30" height="20" fill="#DA251D" />
      <polygon fill="#FFFF00" points="15,4 16.76,9.43 22.47,9.43 17.85,12.79 19.62,18.21 15,14.86 10.38,18.21 12.15,12.79 7.53,9.43 13.24,9.43" />
    </svg>
  );
}

function UkFlag({ className }: { className?: string }) {
  const clip = useId();
  return (
    <svg viewBox="0 0 60 30" className={className} aria-hidden="true">
      <clipPath id={clip}>
        <path d="M30,15 h30 v15 z v15 h-30 z h-30 v-15 z v-15 h30 z" />
      </clipPath>
      <path d="M0,0 v30 h60 v-30 z" fill="#012169" />
      <path d="M0,0 L60,30 M60,0 L0,30" stroke="#fff" strokeWidth="6" />
      <path d="M0,0 L60,30 M60,0 L0,30" clipPath={`url(#${clip})`} stroke="#C8102E" strokeWidth="4" />
      <path d="M30,0 v30 M0,15 h60" stroke="#fff" strokeWidth="10" />
      <path d="M30,0 v30 M0,15 h60" stroke="#C8102E" strokeWidth="6" />
    </svg>
  );
}

/** One entry per language; each is named in its own language so a reader of any of them finds theirs. */
const OPTIONS: Array<{ value: Language; label: string; short: string; Flag: typeof VietnamFlag }> = [
  { value: "vi", label: "Tiếng Việt", short: "VI", Flag: VietnamFlag },
  { value: "en", label: "English", short: "EN", Flag: UkFlag },
];

const flagClass = "h-4 w-6 shrink-0 rounded-[2px] shadow-[0_0_0_1px_rgba(15,23,42,0.12)]";

type Props = { className?: string; /** Open the list upwards, for a switch pinned to the bottom of the screen. */ up?: boolean };

/** A dropdown of the languages, the current one shown with its flag. Choosing another reloads the page in it. */
export function LanguageSwitcher({ className = "", up = false }: Props) {
  const [open, setOpen] = useState(false);
  const [place, setPlace] = useState<CSSProperties>({});
  const root = useRef<HTMLDivElement>(null);
  const list = useRef<HTMLUListElement>(null);
  const listId = useId();
  const current = OPTIONS.find((o) => o.value === language) ?? OPTIONS[0];

  useEffect(() => {
    if (!open) return;
    const outside = (event: MouseEvent) => {
      const target = event.target as Node;
      if (!root.current?.contains(target) && !list.current?.contains(target)) setOpen(false);
    };
    const escape = (event: KeyboardEvent) => { if (event.key === "Escape") setOpen(false); };
    const close = () => setOpen(false);
    document.addEventListener("mousedown", outside);
    document.addEventListener("keydown", escape);
    window.addEventListener("resize", close);
    window.addEventListener("scroll", close, true);
    return () => {
      document.removeEventListener("mousedown", outside); document.removeEventListener("keydown", escape);
      window.removeEventListener("resize", close); window.removeEventListener("scroll", close, true);
    };
  }, [open]);

  // The list is drawn on top of the page, not inside the top bar, so toasts and panels never cover it.
  function toggle() {
    const box = root.current?.getBoundingClientRect();
    if (box) {
      setPlace(up
        ? { position: "fixed", left: box.left, bottom: window.innerHeight - box.top + 8 }
        : { position: "fixed", right: window.innerWidth - box.right, top: box.bottom + 8 });
    }
    setOpen((v) => !v);
  }

  return (
    <div ref={root} className={`relative inline-flex ${className}`}>
      <button type="button" aria-haspopup="listbox" aria-expanded={open} aria-controls={listId}
        aria-label={`${language === "vi" ? "Ngôn ngữ" : "Language"}: ${current.label}`}
        onClick={toggle}
        className="flex h-9 items-center gap-2 rounded-full border border-slate-200 bg-white pl-2.5 pr-2 text-xs font-semibold text-slate-700 shadow-sm transition hover:bg-slate-50 focus:outline-none focus-visible:ring-2 focus-visible:ring-brand-500">
        <current.Flag className={flagClass} />
        <span>{current.short}</span>
        <ChevronDown size={14} className={`text-slate-400 transition ${open ? "rotate-180" : ""}`} aria-hidden="true" />
      </button>
      {open && createPortal(
        <ul ref={list} id={listId} role="listbox" aria-label={language === "vi" ? "Ngôn ngữ" : "Language"} style={place}
          className="z-[2000] min-w-[11rem] rounded-xl border border-slate-200 bg-white p-1 shadow-lg">
          {OPTIONS.map(({ value, label, Flag }) => {
            const active = value === language;
            return (
              <li key={value} role="option" aria-selected={active}>
                <button type="button" onClick={() => { setOpen(false); setLanguage(value); }}
                  className={`flex w-full items-center gap-2.5 rounded-lg px-2.5 py-2 text-left text-sm transition hover:bg-slate-50 focus:outline-none focus-visible:bg-slate-100 ${
                    active ? "font-semibold text-brand-700" : "text-slate-700"}`}>
                  <Flag className={flagClass} />
                  <span className="flex-1">{label}</span>
                  {active && <Check size={15} aria-hidden="true" />}
                </button>
              </li>
            );
          })}
        </ul>,
        document.body,
      )}
    </div>
  );
}

/**
 * Fixed in the bottom-left corner of public pages and of the portal on small screens. On desktop the portal shows the
 * switch in its top bar instead, because the account menu sits in that corner of the sidebar (see portal-shell.css).
 */
export function FloatingLanguageSwitcher() {
  return (
    <div className="sl-floating-language fixed bottom-4 left-4 z-[1000] print:hidden">
      <LanguageSwitcher up />
    </div>
  );
}
