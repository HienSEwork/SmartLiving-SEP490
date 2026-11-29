import { useEffect, useRef, useState, type CSSProperties, type ReactNode } from "react";
import { Link } from "react-router-dom";
import {
  Building2,
  Check,
  Monitor,
  Plus,
  Receipt,
  ShieldCheck,
  Smartphone,
  Sparkles,
  Users,
  Wallet,
  Wrench,
  Zap,
  type LucideIcon,
} from "lucide-react";
import { useAuth } from "../features/auth";
import { portalHome, PublicFooter, PublicHeader } from "../shared/ui/PublicChrome";
import { formatMoney } from "../shared/lib/format";

// Public company site for property owners (chủ trọ). It explains the product and leads to sign-in / sign-up only:
// there is no room search, listing or booking here on purpose.
//
// Design: modern-lifestyle, in the brand blue. Glass is used in three places only (header, the hero ledger and the
// panels laid over photos); everything else is flat so the glass reads as depth. The hero's centrepiece is the
// owner's month-end electricity ledger, made live: type a reading, units and totals follow. Type is Lexend.

const UNIT_PRICE = 3_500; // đ per kWh, a common boarding-house rate

const LEDGER = [
  { room: "P.101", old: 1240, next: 1318 },
  { room: "P.102", old: 2051, next: 2163 },
  { room: "P.103", old: 876, next: 931 },
  { room: "P.104", old: 1502, next: 1588 },
  { room: "P.105", old: 333, next: 401 },
];

const FACTS: { icon: LucideIcon; title: string; text: string }[] = [
  { icon: Monitor, title: "Web cho chủ trọ", text: "Mọi nhà trọ trên một tài khoản" },
  { icon: Smartphone, title: "Cổng cho cư dân", text: "Xem hoá đơn, báo sửa chữa" },
  { icon: ShieldCheck, title: "Phân quyền theo vai trò", text: "Ai cũng chỉ thấy dữ liệu của mình" },
];

const FOR_OWNERS = [
  "Quản lý nhà trọ, phòng, cư dân và hợp đồng",
  "Chốt số điện nước, lập hoá đơn, xác nhận thanh toán",
  "Phân công kỹ thuật viên và theo dõi sửa chữa",
  "Nhận cảnh báo khi điện nước một phòng tăng bất thường",
];

const FOR_RESIDENTS = [
  "Cư dân xem hoá đơn và lịch sử thanh toán",
  "Gửi yêu cầu sửa chữa kèm ảnh, theo dõi đến khi xong",
  "Kỹ thuật viên nhận việc và cập nhật tiến độ",
];

// Bento: "wide" spans two columns, "dark" closes the grid as a full-width band (3 rows of 3, or 4 rows of 2).
const FEATURES: { icon: LucideIcon; title: string; text: string; wide?: boolean; dark?: boolean }[] = [
  {
    icon: Zap,
    title: "Điện nước và hoá đơn",
    text: "Nhập chỉ số theo kỳ, hệ thống tính số dùng và tiền theo đơn giá bạn cài đặt, rồi lập hoá đơn cho từng phòng.",
    wide: true,
  },
  { icon: Building2, title: "Nhà trọ và phòng", text: "Mã phòng, giá thuê, sức chứa và trạng thái trống hay đang thuê." },
  { icon: Users, title: "Cư dân và hợp đồng", text: "Nhận phòng, trả phòng, chuyển phòng. Hợp đồng và tiền cọc lưu theo từng phòng." },
  { icon: Wallet, title: "Thu tiền hằng tháng", text: "Tiền phòng và điện nước gộp một khoản. Biết ngay phòng nào còn nợ." },
  { icon: Wrench, title: "Bảo trì", text: "Yêu cầu, người nhận việc, tiến độ và chi phí nằm trong một lịch sử." },
  {
    icon: Sparkles,
    title: "Trợ lý AI",
    text: "Gợi ý chẩn đoán sự cố thiết bị và cảnh báo tiêu thụ điện nước bất thường.",
    dark: true,
  },
];

const MONTH = [
  { day: "Ngày 1", title: "Chốt số điện nước", text: "Nhập chỉ số mới của từng phòng, tiền tự tính." },
  { day: "Ngày 2", title: "Gửi hoá đơn", text: "Cư dân xem hoá đơn gộp ngay trên điện thoại." },
  { day: "Ngày 5", title: "Xác nhận thanh toán", text: "Đánh dấu phòng đã đóng, danh sách còn nợ luôn đúng." },
  { day: "Trong tháng", title: "Xử lý sửa chữa", text: "Giao kỹ thuật viên và theo dõi đến khi xong." },
];

const FAQ = [
  {
    q: "SmartLiving có phải trang tìm phòng hay đặt phòng không?",
    a: "Không. SmartLiving là phần mềm quản lý dành cho chủ trọ và người quản lý nhà trọ. Chúng tôi không đăng tin cho thuê, không nhận đặt phòng và không mua bán bất động sản.",
  },
  {
    q: "Ai có thể đăng ký tài khoản trên website?",
    a: "Website dành cho chủ trọ. Khi đăng ký, bạn nhận tài khoản Chủ nhà và có thể khai báo nhà trọ của mình ngay sau khi xác thực email.",
  },
  {
    q: "Cư dân và kỹ thuật viên dùng SmartLiving thế nào?",
    a: "Cư dân và kỹ thuật viên đăng nhập cùng trang web này, trên điện thoại hoặc máy tính, để xem hoá đơn, gửi yêu cầu sửa chữa và nhận công việc. Tài khoản của họ được liên kết với nhà trọ do bạn quản lý.",
  },
  {
    q: "Dữ liệu nhà trọ của tôi có được bảo mật không?",
    a: "Mỗi tài khoản chỉ xem được dữ liệu của chính mình theo vai trò. Mật khẩu được mã hoá, phiên đăng nhập có thời hạn và mọi truy cập đều đi qua cổng API có xác thực.",
  },
];

const SIGN_UP_STEPS = ["Đăng ký bằng email của bạn", "Nhập mã xác thực gửi về email", "Khai báo nhà trọ và phòng đầu tiên"];

const vnd = (value: number) => formatMoney(value);
const rise = (ms: number) => ({ "--sl-delay": `${ms}ms` }) as CSSProperties;

export function LandingPage() {
  const { user } = useAuth();
  const account = user ? { name: user.displayName, role: user.role } : undefined;

  return (
    <div className="min-h-screen bg-brand-50 font-['Lexend',system-ui,sans-serif] font-light text-navy-900 antialiased">
      <PublicHeader active="home" account={account} />

      {/* Hero: house at dusk, frosted ledger */}
      <section className="px-3 pt-3 sm:px-5">
        <div className="relative isolate overflow-hidden rounded-[28px] bg-navy-950">
          <img src="/assets/lifestyle-garden.jpg" alt="" className="absolute inset-0 -z-10 h-full w-full object-cover object-[70%_center]" />
          <div className="absolute inset-0 -z-10 bg-gradient-to-r from-navy-950 via-navy-950/70 to-transparent" />
          <div className="absolute inset-x-0 bottom-0 -z-10 h-1/3 bg-gradient-to-t from-navy-950/80 to-transparent" />

          <div className="mx-auto grid max-w-7xl items-center gap-12 px-5 pb-10 pt-14 sm:px-8 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.02fr)] lg:gap-16 lg:px-10 lg:pt-20">
            <div className="max-w-xl text-white">
              <p className="sl-rise inline-flex items-center gap-2 rounded-full bg-white/10 px-3.5 py-1.5 text-sm font-normal text-blue-50 ring-1 ring-inset ring-white/20 backdrop-blur-md" style={rise(0)}>
                <span className="h-1.5 w-1.5 rounded-full bg-teal-500" aria-hidden="true" />
                Phần mềm quản lý nhà trọ cho chủ trọ
              </p>
              <h1 className="sl-rise mt-6 text-[2.6rem] font-semibold leading-[1.06] tracking-[-0.035em] sm:text-6xl lg:text-[4.25rem]" style={rise(90)}>
                Nhập số điện, hoá đơn tự ra.
              </h1>
              <p className="sl-rise mt-6 max-w-[34rem] text-lg leading-[1.7] text-blue-100/90" style={rise(180)}>
                Phòng, cư dân, hợp đồng, điện nước, thu tiền và sửa chữa trên một tài khoản, để cuối tháng nhẹ nhàng hơn.
                Thử gõ số mới cho một phòng trong bảng bên cạnh.
              </p>
              <div className="sl-rise mt-9 flex flex-wrap gap-3" style={rise(270)}>
                {account ? (
                  <ButtonLink to={portalHome(account.role)} tone="primary">Vào trang quản lý</ButtonLink>
                ) : (
                  <>
                    <ButtonLink to="/register" tone="primary">Đăng ký tài khoản chủ trọ</ButtonLink>
                    <ButtonLink to="/login" tone="glass">Đăng nhập</ButtonLink>
                  </>
                )}
              </div>
            </div>

            <div className="sl-rise" style={rise(360)}>
              <MeterLedger />
            </div>
          </div>

          <ul className="sl-rise mx-5 mb-5 grid gap-px overflow-hidden rounded-2xl bg-white/10 ring-1 ring-inset ring-white/15 backdrop-blur-xl sm:mx-8 sm:grid-cols-3 lg:mx-10 lg:mb-8" style={rise(450)}>
            {FACTS.map(({ icon: Icon, title, text }) => (
              <li key={title} className="flex items-center gap-3.5 bg-navy-950/20 px-5 py-4 text-white">
                <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-white/10 ring-1 ring-inset ring-white/20">
                  <Icon className="h-5 w-5 text-blue-100" strokeWidth={1.6} aria-hidden="true" />
                </span>
                <span>
                  <span className="block text-[15px] font-medium">{title}</span>
                  <span className="block text-sm text-blue-100/75">{text}</span>
                </span>
              </li>
            ))}
          </ul>
        </div>
      </section>

      {/* Who it is for */}
      <section id="about" className="scroll-mt-20">
        <div className="mx-auto max-w-7xl px-4 pb-8 pt-24 sm:px-6 lg:px-8">
          <SectionHeading title="Một nền tảng, hai cách dùng" text="Cùng một website: chủ trọ quản lý trên máy tính, cư dân và kỹ thuật viên dùng trên điện thoại với tài khoản liên kết nhà trọ của bạn." />
          <div className="mt-12 grid gap-5 lg:grid-cols-2">
            <article className="rounded-[28px] bg-white p-8 ring-1 ring-slate-200 sm:p-10">
              <IconBadge icon={Monitor} />
              <h3 className="mt-6 text-2xl font-medium tracking-[-0.015em]">Cho chủ trọ, trên website</h3>
              <CheckList items={FOR_OWNERS} />
              {!account && (
                <div className="mt-8">
                  <ButtonLink to="/register" tone="primary">Đăng ký tài khoản chủ trọ</ButtonLink>
                </div>
              )}
            </article>

            <article className="relative isolate flex min-h-[26rem] flex-col justify-end overflow-hidden rounded-[28px] p-3 sm:p-4">
              <img src="/assets/houses/green-tower.jpg" alt="" className="absolute inset-0 -z-10 h-full w-full object-cover" />
              <div className="rounded-[22px] bg-white/70 p-6 ring-1 ring-inset ring-white/70 backdrop-blur-xl sm:p-8">
                <div className="flex items-center gap-4">
                  <IconBadge icon={Smartphone} />
                  <h3 className="text-2xl font-medium tracking-[-0.015em]">Cho cư dân và kỹ thuật viên, trên điện thoại</h3>
                </div>
                <CheckList items={FOR_RESIDENTS} />
              </div>
            </article>
          </div>
        </div>
      </section>

      {/* Features bento + month */}
      <section id="features" className="scroll-mt-20">
        <div className="mx-auto max-w-7xl px-4 py-20 sm:px-6 lg:px-8">
          <SectionHeading title="Mọi việc của nhà trọ, ở một nơi" text="Từ lúc khai báo phòng đến lúc thu tiền cuối tháng." />
          <div className="mt-12 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {FEATURES.map(({ icon: Icon, title, text, wide, dark }) => (
              <article
                key={title}
                className={`rounded-[24px] p-7 ${wide ? "sm:col-span-2" : ""} ${dark ? "sm:col-span-2 lg:col-span-3 lg:flex lg:items-center lg:gap-6" : ""} ${
                  dark ? "bg-navy-950 text-white" : "bg-white ring-1 ring-slate-200"
                }`}
              >
                <span className={`flex h-11 w-11 items-center justify-center rounded-2xl ${dark ? "bg-white/10 text-teal-500" : "bg-brand-50 text-brand-600"}`}>
                  <Icon className="h-5 w-5" strokeWidth={1.7} aria-hidden="true" />
                </span>
                <div className={dark ? "lg:flex lg:flex-1 lg:items-baseline lg:gap-6" : ""}>
                  <h3 className={`mt-5 text-lg font-medium tracking-[-0.01em] ${dark ? "lg:mt-0 lg:shrink-0" : ""}`}>{title}</h3>
                  <p className={`mt-2 max-w-md text-[15px] leading-[1.7] ${dark ? "text-blue-100/80 lg:mt-0 lg:max-w-none" : "text-slate-600"}`}>{text}</p>
                </div>
                {wide && (
                  <p className="mt-6 inline-flex flex-wrap items-baseline gap-x-2 rounded-2xl bg-brand-50 px-4 py-3 text-[15px] tabular-nums text-slate-600">
                    <span className="sr-only">Ví dụ:</span>
                    78 kWh × {vnd(UNIT_PRICE)} =<span className="text-xl font-semibold text-brand-600">{vnd(78 * UNIT_PRICE)}</span>
                  </p>
                )}
              </article>
            ))}
          </div>

          <div className="mt-5 rounded-[28px] bg-white p-8 ring-1 ring-slate-200 sm:p-10">
            <div className="flex flex-wrap items-baseline justify-between gap-3">
              <h3 className="text-2xl font-medium tracking-[-0.015em]">Một tháng vận hành nhà trọ</h3>
              <p className="text-sm text-slate-600">Lịch ví dụ, ngày chốt số và thu tiền do bạn đặt.</p>
            </div>
            <ol className="mt-10 grid gap-8 sm:grid-cols-2 lg:grid-cols-4 lg:gap-0">
              {MONTH.map((step, i) => (
                <li key={step.title} className="lg:pr-8">
                  <div className="flex items-center gap-3" aria-hidden="true">
                    <span className={`h-3 w-3 shrink-0 rounded-full ${i === 0 ? "bg-brand-600 ring-4 ring-brand-600/15" : "border-2 border-brand-600 bg-white"}`} />
                    <span className="hidden h-px flex-1 bg-brand-100 lg:block" />
                  </div>
                  <p className="mt-5 text-sm font-medium text-brand-600">{step.day}</p>
                  <p className="mt-1 text-lg font-medium">{step.title}</p>
                  <p className="mt-1.5 max-w-xs text-[15px] leading-[1.65] text-slate-600">{step.text}</p>
                </li>
              ))}
            </ol>
          </div>
        </div>
      </section>

      {/* FAQ */}
      <section id="faq" className="scroll-mt-20">
        <div className="mx-auto grid max-w-7xl gap-10 px-4 py-16 sm:px-6 lg:grid-cols-[minmax(0,0.8fr)_minmax(0,2fr)] lg:px-8">
          <h2 className="text-3xl font-semibold leading-tight tracking-[-0.03em] sm:text-4xl">Câu hỏi thường gặp</h2>
          <div className="rounded-[28px] bg-white px-6 ring-1 ring-slate-200 sm:px-8">
            {FAQ.map((item, i) => (
              <details key={item.q} className={`group ${i > 0 ? "border-t border-slate-200" : ""}`}>
                <summary className="flex cursor-pointer list-none items-center justify-between gap-6 rounded-lg py-6 text-[17px] font-medium focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600">
                  {item.q}
                  <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-brand-50 text-brand-600 transition-transform duration-300 group-open:rotate-45 motion-reduce:transition-none">
                    <Plus className="h-4 w-4" strokeWidth={2} aria-hidden="true" />
                  </span>
                </summary>
                <p className="max-w-[62ch] pb-6 text-base leading-[1.75] text-slate-600">{item.a}</p>
              </details>
            ))}
          </div>
        </div>
      </section>

      {/* Getting started */}
      <section id="how" className="scroll-mt-20 px-3 pb-16 pt-4 sm:px-5">
        <div className="relative isolate mx-auto max-w-7xl overflow-hidden rounded-[28px] bg-brand-600 px-6 py-14 sm:px-10 lg:px-14 lg:py-16">
          <img src="/assets/houses/green-tower.jpg" alt="" className="absolute inset-y-0 right-0 -z-10 hidden h-full w-3/5 object-cover opacity-50 mix-blend-luminosity lg:block" />
          <div className="absolute inset-0 -z-10 bg-gradient-to-r from-brand-600 via-brand-600/90 to-brand-800/40" />
          <div className="grid items-center gap-10 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.1fr)]">
            <div className="text-white">
              <h2 className="text-3xl font-semibold leading-tight tracking-[-0.03em] sm:text-[2.75rem]">Bắt đầu trong ba bước</h2>
              <p className="mt-4 max-w-md text-lg leading-[1.7] text-blue-50/90">Tạo tài khoản chủ trọ trong vài phút, xác thực email là dùng được ngay.</p>
              <div className="mt-8 flex flex-wrap gap-3">
                {account ? (
                  <ButtonLink to={portalHome(account.role)} tone="light">Vào trang quản lý</ButtonLink>
                ) : (
                  <>
                    <ButtonLink to="/register" tone="light">Đăng ký tài khoản chủ trọ</ButtonLink>
                    <ButtonLink to="/login" tone="glass">Tôi đã có tài khoản</ButtonLink>
                  </>
                )}
              </div>
            </div>
            <ol className="grid gap-3 rounded-[24px] bg-white/15 p-3 ring-1 ring-inset ring-white/25 backdrop-blur-xl">
              {SIGN_UP_STEPS.map((step, i) => (
                <li key={step} className="flex items-center gap-4 rounded-2xl bg-white/10 px-5 py-4 text-white">
                  <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-white text-base font-semibold tabular-nums text-brand-600">
                    {i + 1}
                  </span>
                  <span className="text-[17px] font-normal">{step}</span>
                </li>
              ))}
            </ol>
          </div>
        </div>
      </section>

      <PublicFooter />
    </div>
  );
}

/**
 * Month-end electricity ledger. Sample rooms with real arithmetic: the visitor can edit any new reading and the
 * units, amounts and total follow. On load the "new reading" column fills once, row by row, after the hero has
 * risen in (instantly when the visitor prefers reduced motion).
 */
function MeterLedger() {
  const [readings, setReadings] = useState<string[]>(() => LEDGER.map(() => ""));
  const [lastFilled, setLastFilled] = useState<number | null>(null);
  const timers = useRef<number[]>([]);

  useEffect(() => {
    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
      setReadings(LEDGER.map((r) => String(r.next)));
      return;
    }
    LEDGER.forEach((row, i) => {
      timers.current.push(
        window.setTimeout(() => {
          setReadings((prev) => prev.map((v, j) => (j === i ? String(row.next) : v)));
          setLastFilled(i);
        }, 1000 + i * 380),
      );
    });
    timers.current.push(window.setTimeout(() => setLastFilled(null), 1000 + LEDGER.length * 380 + 500));
    return () => timers.current.forEach((t) => window.clearTimeout(t));
  }, []);

  /** The visitor takes over: finish the demo fill so every row has a value to edit. */
  function takeOver() {
    timers.current.forEach((t) => window.clearTimeout(t));
    setLastFilled(null);
    setReadings((prev) => prev.map((v, i) => v || String(LEDGER[i].next)));
  }

  const rows = LEDGER.map((r, i) => {
    const value = readings[i];
    const next = value === "" ? null : Number(value);
    const invalid = next !== null && next < r.old;
    const used = next === null || invalid ? null : next - r.old;
    return { ...r, value, invalid, used, amount: used === null ? null : used * UNIT_PRICE };
  });
  const total = rows.reduce((sum, r) => sum + (r.amount ?? 0), 0);
  const ready = rows.filter((r) => r.amount !== null).length;

  return (
    <figure className="rounded-[24px] bg-white/80 p-2 shadow-[0_30px_80px_-30px_rgba(3,12,35,0.7)] ring-1 ring-inset ring-white/60 backdrop-blur-2xl">
      <figcaption className="flex flex-wrap items-center justify-between gap-2 px-4 pb-3 pt-3">
        <span className="flex items-center gap-2.5 text-[17px] font-medium">
          <span className="flex h-8 w-8 items-center justify-center rounded-xl bg-brand-600 text-white">
            <Receipt className="h-4 w-4" strokeWidth={1.8} aria-hidden="true" />
          </span>
          Tiền điện tháng 10
        </span>
        <span className="rounded-full bg-navy-900/[0.06] px-3 py-1 text-sm text-slate-600">{vnd(UNIT_PRICE)}/kWh</span>
      </figcaption>

      <div className="overflow-hidden rounded-[18px] bg-white ring-1 ring-slate-200">
        <table className="w-full text-left text-[15px] tabular-nums">
          <caption className="sr-only">Bảng chốt số điện mẫu, có thể sửa cột số mới</caption>
          <thead>
            <tr className="bg-slate-50 text-[13px] text-slate-500">
              <th scope="col" className="py-2.5 pl-4 font-normal">Phòng</th>
              <th scope="col" className="py-2.5 pl-3 text-right font-normal">Số cũ</th>
              <th scope="col" className="py-2.5 pl-3 text-right font-normal">Số mới</th>
              <th scope="col" className="py-2.5 pl-3 text-right font-normal">kWh</th>
              <th scope="col" className="py-2.5 pl-3 pr-4 text-right font-normal">Thành tiền</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((r, i) => (
              <tr
                key={r.room}
                className={`border-t border-slate-100 transition-colors duration-500 motion-reduce:transition-none ${lastFilled === i ? "bg-brand-50" : ""}`}
              >
                <th scope="row" className="py-2 pl-4 text-sm font-medium">{r.room}</th>
                <td className="py-2 pl-3 text-right text-slate-400">{r.old}</td>
                <td className="py-2 pl-3 text-right">
                  <input
                    value={r.value}
                    onFocus={takeOver}
                    onChange={(e) => {
                      const digits = e.target.value.replace(/\D/g, "").slice(0, 5);
                      setReadings((prev) => prev.map((v, j) => (j === i ? digits : v)));
                    }}
                    inputMode="numeric"
                    aria-label={`Số mới phòng ${r.room}`}
                    aria-invalid={r.invalid}
                    className={`w-[4.5rem] rounded-lg border bg-transparent px-2 py-1 text-right font-medium tabular-nums outline-none transition duration-200 focus:border-brand-600 focus:bg-slate-50 focus:ring-4 focus:ring-brand-600/15 ${
                      r.invalid ? "border-amber-500 text-amber-700" : "border-transparent hover:border-slate-200"
                    }`}
                  />
                </td>
                <td className="py-2 pl-3 text-right">
                  {r.invalid ? (
                    <span className="text-xs font-medium text-amber-700">Nhỏ hơn số cũ</span>
                  ) : r.used === null ? (
                    <span className="text-slate-300">–</span>
                  ) : (
                    r.used
                  )}
                </td>
                <td className="py-2 pl-3 pr-4 text-right font-medium">
                  {r.amount === null ? <span className="text-slate-300">–</span> : vnd(r.amount)}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="flex flex-wrap items-end justify-between gap-3 px-4 pb-3 pt-4">
        <p className="text-sm text-slate-600" aria-live="polite">
          {ready === LEDGER.length ? (
            <span className="inline-flex items-center gap-1.5 font-medium text-teal-600">
              <Check className="h-4 w-4" strokeWidth={2.4} aria-hidden="true" />
              Sẵn sàng lập hoá đơn cho {ready} phòng
            </span>
          ) : (
            `Đã chốt ${ready}/${LEDGER.length} phòng`
          )}
        </p>
        <p className="ml-auto text-right">
          <span className="block text-[13px] text-slate-500">Tổng tiền điện</span>
          <span className="text-3xl font-semibold tracking-[-0.03em] text-brand-600 sm:text-[2.5rem]">{vnd(total)}</span>
        </p>
      </div>
    </figure>
  );
}

function SectionHeading({ title, text }: { title: string; text: string }) {
  return (
    <div className="max-w-2xl">
      <h2 className="text-3xl font-semibold leading-tight tracking-[-0.03em] sm:text-[2.75rem]">{title}</h2>
      <p className="mt-4 text-lg leading-[1.7] text-slate-600">{text}</p>
    </div>
  );
}

function IconBadge({ icon: Icon }: { icon: LucideIcon }) {
  return (
    <span className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-brand-50 text-brand-600">
      <Icon className="h-6 w-6" strokeWidth={1.6} aria-hidden="true" />
    </span>
  );
}

function CheckList({ items }: { items: string[] }) {
  return (
    <ul className="mt-6 space-y-3.5">
      {items.map((item) => (
        <li key={item} className="flex gap-3 text-base leading-[1.6]">
          <span className="mt-0.5 flex h-5 w-5 shrink-0 items-center justify-center rounded-full bg-teal-500/15 text-teal-600">
            <Check className="h-3.5 w-3.5" strokeWidth={2.6} aria-hidden="true" />
          </span>
          {item}
        </li>
      ))}
    </ul>
  );
}

const BUTTON_TONES = {
  primary: "bg-brand-600 text-white shadow-[0_10px_30px_-10px_rgba(31,94,255,0.8)] hover:bg-brand-700 focus-visible:outline-brand-600",
  light: "bg-white text-brand-600 hover:bg-blue-50 focus-visible:outline-white",
  glass: "bg-white/10 text-white ring-1 ring-inset ring-white/30 backdrop-blur-md hover:bg-white/20 focus-visible:outline-white",
} as const;

function ButtonLink({ to, tone, children }: { to: string; tone: keyof typeof BUTTON_TONES; children: ReactNode }) {
  return (
    <Link
      to={to}
      className={`inline-flex items-center rounded-full px-6 py-3.5 text-[15px] font-medium transition duration-200 ease-out hover:-translate-y-px active:translate-y-0 active:scale-[0.98] motion-reduce:transform-none focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 ${BUTTON_TONES[tone]}`}
    >
      {children}
    </Link>
  );
}
