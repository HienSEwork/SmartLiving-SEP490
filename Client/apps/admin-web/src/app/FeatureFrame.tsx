type Props = { code: string; title: string };

export function FeatureFrame({ code, title }: Props) {
  return (
    <section className="rounded-2xl border border-slate-200 bg-white p-8">
      <p className="text-xs font-bold tracking-[0.16em] text-forest-700">{code}</p>
      <h2 className="mt-2 text-2xl font-semibold text-slate-900">{title}</h2>
      <p className="mt-2 text-slate-500">Khung màn hình — logic nghiệp vụ chưa triển khai.</p>
    </section>
  );
}
