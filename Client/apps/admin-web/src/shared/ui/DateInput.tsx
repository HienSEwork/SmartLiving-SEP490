// A date field that always reads dd/mm/yyyy (CR11). The browser's own date input follows the browser language,
// so on an English browser it shows mm/dd/yyyy; here the native picker is kept but its text is drawn by us.

import type { InputHTMLAttributes } from "react";
import { formatDate } from "../lib/format";

type Props = Omit<InputHTMLAttributes<HTMLInputElement>, "type" | "value" | "onChange"> & {
  /** yyyy-mm-dd or "" */
  value: string;
  onChange: (value: string) => void;
  /** Tailwind text size of the shown date, to match the field it sits among */
  textSize?: string;
};

export function DateInput({ value, onChange, className = "", textSize = "text-sm", ...rest }: Props) {
  return (
    <span className="relative block w-full">
      <input
        {...rest}
        type="date"
        value={value}
        onChange={(e) => onChange(e.target.value)}
        onClick={(e) => {
          try {
            e.currentTarget.showPicker?.();
          } catch {
            // older browsers open the picker from the calendar icon only
          }
        }}
        className={`${className} text-transparent [&::-webkit-datetime-edit]:opacity-0`}
      />
      <span className={`pointer-events-none absolute bottom-0 left-3 top-0 flex items-center ${textSize} ${className.includes("mt-1") ? "pt-1" : ""} ${value ? "text-slate-700" : "text-slate-400"}`}>
        {value ? formatDate(value) : "dd/mm/yyyy"}
      </span>
    </span>
  );
}
