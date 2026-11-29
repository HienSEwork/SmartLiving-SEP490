// Web language: Vietnamese (default) or English, chosen with the flag switch and kept in localStorage.
//
// The language is fixed for the life of the page: switching saves the choice and reloads, so every label —
// including the ones built when a module loads (menus, status maps) — is read again in the new language.
// Every fetch() also sends Accept-Language, so the API answers its messages in the same language.

import { EN } from "./en";

/** Languages the web offers. Adding one means a dictionary like en.ts, an entry here and one in LanguageSwitcher. */
export const LANGUAGES = ["vi", "en"] as const;
export type Language = (typeof LANGUAGES)[number];

const STORAGE_KEY = "smartliving.language";

function readLanguage(): Language {
  try {
    const saved = localStorage.getItem(STORAGE_KEY);
    return (LANGUAGES as readonly string[]).includes(saved ?? "") ? (saved as Language) : "vi";
  } catch {
    return "vi";
  }
}

export const language: Language = readLanguage();

/** BCP 47 locale for Intl formatting of numbers and dates. */
export const locale = language === "en" ? "en-GB" : "vi-VN";

export function setLanguage(next: Language) {
  if (next === language) return;
  try {
    localStorage.setItem(STORAGE_KEY, next);
  } catch {
    return;
  }
  window.location.reload();
}

/**
 * The text in the current language. Source texts are the Vietnamese strings themselves, so a screen stays readable
 * when a translation is missing. Values are inserted at {0}, {1}, …: t("Phòng {0} đã đủ {1} người.", code, n).
 */
export function t(vietnamese: string, ...values: Array<string | number | null | undefined>): string {
  const text = language === "en" ? EN[vietnamese] ?? vietnamese : vietnamese;
  return values.length === 0 ? text : text.replace(/\{(\d+)\}/g, (hole, index: string) => {
    const value = values[Number(index)];
    return value === null || value === undefined ? "" : String(value);
  });
}

if (typeof document !== "undefined") {
  document.documentElement.lang = language;
}

// Accept-Language on every request, unless the caller set one. "en"/"vi" are CORS-safelisted values.
if (typeof window !== "undefined" && typeof window.fetch === "function" && !("__smartlivingLanguage" in window)) {
  const original = window.fetch.bind(window);
  Object.defineProperty(window, "__smartlivingLanguage", { value: true });
  window.fetch = (input: RequestInfo | URL, init?: RequestInit) => {
    const headers = new Headers(init?.headers ?? (input instanceof Request ? input.headers : undefined));
    if (!headers.has("Accept-Language")) headers.set("Accept-Language", language);
    return original(input, { ...init, headers });
  };
}
