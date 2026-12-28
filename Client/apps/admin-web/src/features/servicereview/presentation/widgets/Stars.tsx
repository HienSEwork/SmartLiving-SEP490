export function Stars({ value, label }: { value: number; label?: string }) {
  return <span role="img" aria-label={label ?? `${value}/5`} className="whitespace-nowrap text-amber-500">
    {"★".repeat(Math.round(value))}<span className="text-slate-300">{"★".repeat(5 - Math.round(value))}</span>
  </span>;
}
