import type { ReactNode } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../features/auth";
import { portalHome, PublicFooter, PublicHeader } from "../shared/ui/PublicChrome";

// Public company site. It introduces SmartLiving to property owners (chủ trọ) and only leads to sign-in / sign-up:
// there is no room search, listing or booking here on purpose.

const PAIN_POINTS = [
  { title: "Chốt số điện nước thủ công", text: "Ghi sổ từng phòng, cộng trừ bằng tay, dễ nhầm và mất thời gian mỗi cuối tháng." },
  { title: "Hoá đơn trễ, thu tiền chậm", text: "Gửi tin nhắn từng người, khó biết phòng nào đã đóng, phòng nào còn nợ." },
  { title: "Hợp đồng, giấy tờ rời rạc", text: "Hợp đồng giấy, tiền cọc, ngày hết hạn nằm rải rác ở nhiều nơi." },
  { title: "Sửa chữa không theo dõi được", text: "Cư dân báo hỏng qua điện thoại, không rõ ai xử lý, bao giờ xong, tốn bao nhiêu." },
];

const FEATURES: { title: string; text: string; icon: ReactNode }[] = [
  {
    title: "Nhà trọ & phòng",
    text: "Quản lý nhiều nhà trọ trên một tài khoản: mã phòng, giá thuê, sức chứa và trạng thái trống / đang thuê.",
    icon: <path d="M3 10.5L12 3l9 7.5V20a1.5 1.5 0 01-1.5 1.5h-15A1.5 1.5 0 013 20zM9.5 21.5v-6h5v6" />,
  },
  {
    title: "Cư dân & hợp đồng",
    text: "Hồ sơ cư dân, nhận phòng, trả phòng, chuyển phòng. Hợp đồng, tiền cọc, gia hạn và thanh lý được lưu tập trung.",
    icon: <path d="M14 2H6a2 2 0 00-2 2v16a2 2 0 002 2h12a2 2 0 002-2V8zM14 2v6h6M8 13h8M8 17h5" />,
  },
  {
    title: "Điện nước & hoá đơn",
    text: "Nhập chỉ số theo kỳ, hệ thống tự tính tiền theo đơn giá bạn cài đặt và lập hoá đơn cho từng phòng.",
    icon: <path d="M13 2L4 14h7l-1 8 9-12h-7z" />,
  },
  {
    title: "Thu tiền hàng tháng",
    text: "Gộp tiền phòng và tiền điện nước vào một khoản. Xác nhận thanh toán, biết ngay phòng nào còn nợ.",
    icon: <path d="M2 7a2 2 0 012-2h16a2 2 0 012 2v10a2 2 0 01-2 2H4a2 2 0 01-2-2zM2 10h20M6 15h4" />,
  },
  {
    title: "Bảo trì & kỹ thuật viên",
    text: "Cư dân gửi yêu cầu sửa chữa, bạn phân công kỹ thuật viên, theo dõi tiến độ và chi phí trong một lịch sử.",
    icon: <path d="M14.7 6.3a4 4 0 00-5.4 5.4L3 18l3 3 6.3-6.3a4 4 0 005.4-5.4l-2.6 2.6-2.4-.6-.6-2.4z" />,
  },
  {
    title: "Trợ lý AI",
    text: "Gợi ý chẩn đoán sự cố thiết bị và cảnh báo khi điện nước của một phòng tiêu thụ bất thường.",
    icon: <path d="M12 3v2M12 19v2M5 12H3M21 12h-2M6.3 6.3L4.9 4.9M19.1 19.1l-1.4-1.4M6.3 17.7l-1.4 1.4M19.1 4.9l-1.4 1.4M9 12a3 3 0 106 0 3 3 0 00-6 0z" />,
  },
];

const STEPS = [
  { title: "Đăng ký tài khoản", text: "Tạo tài khoản chủ trọ bằng email và xác thực bằng mã OTP." },
  { title: "Khai báo nhà trọ", text: "Thêm nhà trọ, danh sách phòng, giá thuê và đơn giá điện nước." },
  { title: "Thêm cư dân", text: "Nhập cư dân, hợp đồng và tiền cọc cho từng phòng đang cho thuê." },
  { title: "Vận hành hằng tháng", text: "Chốt số, lập hoá đơn, xác nhận thanh toán và xử lý yêu cầu sửa chữa." },
];

const BENEFITS = [
  { value: "1", label: "tài khoản cho mọi nhà trọ của bạn" },
  { value: "24/7", label: "truy cập dữ liệu mọi lúc, mọi nơi" },
  { value: "0", label: "sổ sách giấy cần ghi chép thủ công" },
];

const FAQ = [
  {
    q: "SmartLiving có phải trang tìm phòng hay đặt phòng không?",
    a: "Không. SmartLiving là phần mềm quản lý dành cho chủ trọ và người quản lý nhà trọ. Chúng tôi không đăng tin cho thuê, không nhận đặt phòng và không mua bán bất động sản.",
  },
  {
    q: "Ai có thể đăng ký tài khoản trên website?",
    a: "Website dành cho chủ trọ. Khi đăng ký, bạn nhận tài khoản Chủ nhà và có thể bắt đầu khai báo nhà trọ của mình ngay sau khi xác thực email.",
  },
  {
    q: "Cư dân và kỹ thuật viên dùng SmartLiving thế nào?",
    a: "Cư dân và kỹ thuật viên dùng ứng dụng di động SmartLiving để xem hoá đơn, gửi yêu cầu sửa chữa và nhận công việc. Tài khoản của họ được liên kết với nhà trọ do bạn quản lý.",
  },
  {
    q: "Dữ liệu nhà trọ của tôi có được bảo mật không?",
    a: "Mỗi tài khoản chỉ xem được dữ liệu của chính mình theo vai trò. Mật khẩu được mã hoá, phiên đăng nhập có thời hạn và mọi truy cập đều đi qua cổng API có xác thực.",
  },
];

export function LandingPage() {
  const { user } = useAuth();
  const account = user ? { name: user.displayName, role: user.role } : undefined;

  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      <PublicHeader active="home" account={account} />

      {/* Hero */}
      <section className="relative overflow-hidden bg-[#0B1B3F]">
        <img src="/assets/editorial-villa.jpg" alt="" className="absolute inset-0 h-full w-full object-cover opacity-30" />
        <div className="absolute inset-0 bg-gradient-to-r from-[#0B1B3F] via-[#0B1B3F]/90 to-blue-900/40" />
        <div className="relative mx-auto grid max-w-7xl items-center gap-12 px-4 pb-20 pt-14 sm:px-6 lg:grid-cols-[minmax(0,1.1fr)_minmax(0,1fr)] lg:px-8 lg:pb-28 lg:pt-20">
          <div>
            <span className="inline-block rounded-full bg-white/10 px-3 py-1 text-xs font-semibold text-blue-100 ring-1 ring-white/20">
              Phần mềm quản lý nhà trọ dành cho chủ trọ
            </span>
            <h1 className="mt-4 max-w-xl text-3xl font-extrabold leading-tight text-white sm:text-4xl lg:text-5xl">
              Quản lý nhà trọ nhàn hơn, thu tiền đúng hạn hơn
            </h1>
            <p className="mt-4 max-w-lg text-sm leading-relaxed text-blue-100/90 sm:text-base">
              SmartLiving gom phòng, cư dân, hợp đồng, điện nước, hoá đơn và sửa chữa về một nơi, để bạn dành ít thời gian cho sổ sách và nhiều thời gian hơn cho việc kinh doanh.
            </p>
            <div className="mt-8 flex flex-wrap gap-3">
              {account ? (
                <Link to={portalHome(account.role)} className="rounded-xl bg-blue-600 px-6 py-3 text-sm font-semibold text-white shadow-lg shadow-blue-900/30 hover:bg-blue-700">
                  Vào trang quản lý →
                </Link>
              ) : (
                <>
                  <Link to="/register" className="rounded-xl bg-blue-600 px-6 py-3 text-sm font-semibold text-white shadow-lg shadow-blue-900/30 hover:bg-blue-700">
                    Đăng ký tài khoản chủ trọ
                  </Link>
                  <Link to="/login" className="rounded-xl border border-white/30 px-6 py-3 text-sm font-semibold text-white hover:bg-white/10">
                    Đăng nhập
                  </Link>
                </>
              )}
            </div>
          </div>

          <DashboardPreview />
        </div>
      </section>

      {/* About */}
      <section id="about" className="mx-auto max-w-7xl scroll-mt-24 px-4 py-16 sm:px-6 lg:px-8">
        <div className="grid items-center gap-10 lg:grid-cols-2">
          <div>
            <SectionLabel>Về SmartLiving</SectionLabel>
            <h2 className="mt-2 text-2xl font-bold sm:text-3xl">Đồng hành cùng chủ trọ trong vận hành mỗi ngày</h2>
            <p className="mt-4 text-sm leading-relaxed text-slate-600 sm:text-base">
              SmartLiving được xây dựng cho những người đang tự tay quản lý nhà trọ, căn hộ mini và khu phòng cho thuê. Chúng tôi số hoá các việc lặp lại hằng tháng — chốt số, tính tiền, nhắc nợ, theo dõi sửa chữa — thành một quy trình rõ ràng trên một nền tảng duy nhất.
            </p>
            <p className="mt-3 text-sm leading-relaxed text-slate-600 sm:text-base">
              Mục tiêu của chúng tôi: chủ trọ nắm được tình hình mọi phòng chỉ trong vài phút, và cư dân được phục vụ nhanh, minh bạch hơn.
            </p>
          </div>
          <div className="grid gap-4 sm:grid-cols-2">
            {PAIN_POINTS.map((p) => (
              <div key={p.title} className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
                <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-amber-50 text-amber-500">
                  <Icon><path d="M12 9v4m0 4h.01M10.3 3.9L1.8 18a2 2 0 001.7 3h17a2 2 0 001.7-3L13.7 3.9a2 2 0 00-3.4 0z" /></Icon>
                </span>
                <h3 className="mt-3 text-sm font-bold">{p.title}</h3>
                <p className="mt-1 text-sm leading-relaxed text-slate-500">{p.text}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* Features */}
      <section id="features" className="scroll-mt-24 border-y border-slate-200 bg-white py-16">
        <div className="mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
          <div className="mx-auto max-w-2xl text-center">
            <SectionLabel>Tính năng</SectionLabel>
            <h2 className="mt-2 text-2xl font-bold sm:text-3xl">Mọi công việc của chủ trọ, trên một nền tảng</h2>
            <p className="mt-3 text-sm text-slate-500 sm:text-base">Từ lúc khai báo phòng đến lúc thu tiền cuối tháng.</p>
          </div>
          <div className="mt-10 grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {FEATURES.map((f) => (
              <div key={f.title} className="rounded-2xl border border-slate-200 p-6 transition hover:border-blue-200 hover:shadow-md">
                <span className="flex h-11 w-11 items-center justify-center rounded-xl bg-blue-50 text-blue-600">
                  <Icon>{f.icon}</Icon>
                </span>
                <h3 className="mt-4 text-base font-bold">{f.title}</h3>
                <p className="mt-2 text-sm leading-relaxed text-slate-500">{f.text}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* How it works */}
      <section id="how" className="mx-auto max-w-7xl scroll-mt-24 px-4 py-16 sm:px-6 lg:px-8">
        <div className="mx-auto max-w-2xl text-center">
          <SectionLabel>Bắt đầu</SectionLabel>
          <h2 className="mt-2 text-2xl font-bold sm:text-3xl">Bắt đầu trong 4 bước</h2>
        </div>
        <ol className="mt-10 grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
          {STEPS.map((s, i) => (
            <li key={s.title} className="relative rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
              <span className="flex h-9 w-9 items-center justify-center rounded-full bg-blue-600 text-sm font-bold text-white">{i + 1}</span>
              <h3 className="mt-4 text-base font-bold">{s.title}</h3>
              <p className="mt-2 text-sm leading-relaxed text-slate-500">{s.text}</p>
            </li>
          ))}
        </ol>
      </section>

      {/* Benefits banner */}
      <section className="mx-auto max-w-7xl px-4 pb-16 sm:px-6 lg:px-8">
        <div className="relative overflow-hidden rounded-3xl bg-gradient-to-r from-blue-800 to-blue-600 px-6 py-10 sm:px-10">
          <img src="/assets/editorial-villa.jpg" alt="" className="absolute inset-y-0 right-0 hidden h-full w-1/2 object-cover opacity-20 md:block" />
          <div className="relative grid items-center gap-8 md:grid-cols-[minmax(0,1fr)_auto]">
            <div>
              <h2 className="text-2xl font-bold text-white sm:text-3xl">Cư dân của bạn cũng được kết nối</h2>
              <p className="mt-2 max-w-md text-sm leading-relaxed text-blue-100">
                Cư dân xem hoá đơn và gửi yêu cầu sửa chữa qua ứng dụng di động; kỹ thuật viên nhận việc và cập nhật tiến độ. Bạn chỉ cần theo dõi và xác nhận.
              </p>
            </div>
            <dl className="grid grid-cols-3 gap-6 text-white">
              {BENEFITS.map((b) => (
                <div key={b.label} className="max-w-[8rem] text-center">
                  <dt className="sr-only">{b.label}</dt>
                  <dd className="text-2xl font-extrabold sm:text-3xl">{b.value}</dd>
                  <dd className="mt-1 text-xs leading-snug text-blue-100">{b.label}</dd>
                </div>
              ))}
            </dl>
          </div>
        </div>
      </section>

      {/* FAQ */}
      <section id="faq" className="scroll-mt-24 border-t border-slate-200 bg-white py-16">
        <div className="mx-auto max-w-3xl px-4 sm:px-6 lg:px-8">
          <div className="text-center">
            <SectionLabel>Câu hỏi thường gặp</SectionLabel>
            <h2 className="mt-2 text-2xl font-bold sm:text-3xl">Bạn còn thắc mắc?</h2>
          </div>
          <div className="mt-8 space-y-3">
            {FAQ.map((item) => (
              <details key={item.q} className="group rounded-2xl border border-slate-200 bg-slate-50 px-5 py-4 open:bg-white open:shadow-sm">
                <summary className="flex cursor-pointer list-none items-center justify-between gap-4 text-sm font-bold sm:text-base">
                  {item.q}
                  <svg className="h-4 w-4 shrink-0 text-slate-400 transition group-open:rotate-180" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.2} aria-hidden="true">
                    <path d="M6 9l6 6 6-6" />
                  </svg>
                </summary>
                <p className="mt-3 text-sm leading-relaxed text-slate-600">{item.a}</p>
              </details>
            ))}
          </div>
        </div>
      </section>

      {/* Final call to action */}
      {!account && (
        <section className="mx-auto max-w-7xl px-4 py-16 text-center sm:px-6 lg:px-8">
          <h2 className="text-2xl font-bold sm:text-3xl">Sẵn sàng số hoá nhà trọ của bạn?</h2>
          <p className="mx-auto mt-3 max-w-xl text-sm text-slate-500 sm:text-base">
            Tạo tài khoản chủ trọ chỉ trong vài phút. Xác thực email là có thể bắt đầu.
          </p>
          <div className="mt-6 flex flex-wrap justify-center gap-3">
            <Link to="/register" className="rounded-xl bg-blue-600 px-6 py-3 text-sm font-semibold text-white shadow-sm hover:bg-blue-700">
              Đăng ký ngay
            </Link>
            <Link to="/login" className="rounded-xl border border-slate-300 bg-white px-6 py-3 text-sm font-semibold text-slate-700 hover:border-blue-300 hover:text-blue-700">
              Tôi đã có tài khoản
            </Link>
          </div>
        </section>
      )}

      <PublicFooter />
    </div>
  );
}

/** Illustrative product mock-up for the hero (static sample values, not live data). */
function DashboardPreview() {
  const rows = [
    { room: "P.101", tenant: "Đã thanh toán", tone: "bg-emerald-100 text-emerald-700" },
    { room: "P.102", tenant: "Chờ thanh toán", tone: "bg-amber-100 text-amber-700" },
    { room: "P.201", tenant: "Đã thanh toán", tone: "bg-emerald-100 text-emerald-700" },
    { room: "P.202", tenant: "Phòng trống", tone: "bg-slate-100 text-slate-600" },
  ];
  return (
    <div className="relative mx-auto w-full max-w-md" aria-hidden="true">
      <div className="rounded-2xl bg-white p-5 shadow-2xl shadow-black/30">
        <div className="flex items-center justify-between">
          <div>
            <p className="text-xs font-semibold uppercase tracking-wide text-slate-400">Nhà trọ mẫu</p>
            <p className="text-base font-bold text-slate-900">Hoá đơn kỳ này</p>
          </div>
          <span className="rounded-full bg-blue-50 px-2.5 py-1 text-xs font-semibold text-blue-700">Tháng 10</span>
        </div>
        <div className="mt-4 grid grid-cols-3 gap-2 text-center">
          {[["12", "Phòng"], ["10", "Đang thuê"], ["2", "Còn nợ"]].map(([v, l]) => (
            <div key={l} className="rounded-xl bg-slate-50 py-3">
              <p className="text-lg font-extrabold text-slate-900">{v}</p>
              <p className="text-[11px] text-slate-500">{l}</p>
            </div>
          ))}
        </div>
        <ul className="mt-4 divide-y divide-slate-100">
          {rows.map((r) => (
            <li key={r.room} className="flex items-center justify-between py-2.5 text-sm">
              <span className="font-semibold text-slate-700">{r.room}</span>
              <span className={`rounded-full px-2.5 py-0.5 text-xs font-semibold ${r.tone}`}>{r.tenant}</span>
            </li>
          ))}
        </ul>
      </div>
      <div className="absolute -bottom-6 -left-4 hidden items-center gap-3 rounded-xl bg-white px-4 py-3 shadow-xl sm:flex">
        <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-blue-50 text-blue-600">
          <Icon><path d="M14.7 6.3a4 4 0 00-5.4 5.4L3 18l3 3 6.3-6.3a4 4 0 005.4-5.4l-2.6 2.6-2.4-.6-.6-2.4z" /></Icon>
        </span>
        <span>
          <span className="block text-xs font-bold text-slate-900">Yêu cầu sửa chữa mới</span>
          <span className="block text-[11px] text-slate-500">P.102 · Vòi nước rò rỉ</span>
        </span>
      </div>
    </div>
  );
}

function SectionLabel({ children }: { children: ReactNode }) {
  return <p className="text-xs font-bold uppercase tracking-widest text-blue-600">{children}</p>;
}

function Icon({ children }: { children: ReactNode }) {
  return (
    <svg className="h-5 w-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      {children}
    </svg>
  );
}
