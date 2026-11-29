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
  return (
    <svg viewBox="0 0 60 30" className={className} aria-hidden="true">
      <clipPath id="sl-uk-clip">
        <path d="M30,15 h30 v15 z v15 h-30 z h-30 v-15 z v-15 h30 z" />
      </clipPath>
      <path d="M0,0 v30 h60 v-30 z" fill="#012169" />
      <path d="M0,0 L60,30 M60,0 L0,30" stroke="#fff" strokeWidth="6" />
      <path d="M0,0 L60,30 M60,0 L0,30" clipPath="url(#sl-uk-clip)" stroke="#C8102E" strokeWidth="4" />
      <path d="M30,0 v30 M0,15 h60" stroke="#fff" strokeWidth="10" />
      <path d="M30,0 v30 M0,15 h60" stroke="#C8102E" strokeWidth="6" />
    </svg>
  );
}

const OPTIONS: Array<{ value: Language; label: string; Flag: typeof VietnamFlag }> = [
  { value: "vi", label: "Tiếng Việt", Flag: VietnamFlag },
  { value: "en", label: "English", Flag: UkFlag },
];

type Props = { className?: string };

/**
 * Two flag buttons, the current language highlighted. Each button is labelled in its own language so a reader of
 * either language finds theirs. Place it in the top bar and on the public pages.
 */
export function LanguageSwitcher({ className = "" }: Props) {
  return (
    <div role="group" aria-label={language === "en" ? "Language" : "Ngôn ngữ"}
      className={`inline-flex items-center gap-1 rounded-full border border-slate-200 bg-white p-1 shadow-sm ${className}`}>
      {OPTIONS.map(({ value, label, Flag }) => {
        const active = value === language;
        return (
          <button key={value} type="button" title={label} aria-label={label} aria-pressed={active}
            onClick={() => setLanguage(value)}
            className={`flex h-7 w-9 items-center justify-center rounded-full transition focus:outline-none focus-visible:ring-2 focus-visible:ring-brand-500 ${
              active ? "bg-brand-50 ring-1 ring-brand-300" : "opacity-60 hover:opacity-100"}`}>
            <Flag className="h-4 w-6 rounded-[2px] shadow-[0_0_0_1px_rgba(15,23,42,0.12)]" />
          </button>
        );
      })}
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
      <LanguageSwitcher />
    </div>
  );
}
