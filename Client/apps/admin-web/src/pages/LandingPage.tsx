import { useEffect, useRef, useState } from "react";
import { Link, useLocation } from "react-router-dom";
import { Check, Receipt } from "lucide-react";
import { useAuth } from "../features/auth";
import { portalHome } from "../shared/ui/PublicChrome";
import { LandingTrace } from "./LandingTrace";
import { t } from "../shared/i18n/language";

const UNIT_PRICE = 3500;
const number = new Intl.NumberFormat("vi-VN");
const currency = new Intl.NumberFormat("vi-VN", {
  style: "currency",
  currency: "VND",
  maximumFractionDigits: 0,
});
const formatMoney = (value: number) => currency.format(value);
const LEDGER = [
  { room: "P.101", old: 1240, next: 1318 },
  { room: "P.102", old: 2051, next: 2163 },
  { room: "P.103", old: 876, next: 931 },
  { room: "P.104", old: 1502, next: 1588 },
  { room: "P.105", old: 333, next: 401 },
];
const previousReading = 1260;
const legacySections: Record<string, string> = {
  home: "dau-trang",
  about: "chu-tro",
  features: "man-hinh",
  how: "chu-tro",
  faq: "hoi-dap",
  contact: "lien-he",
};

const screens = [
  {
    label: t("Kiểm tra phòng trống"),
    image: "/loi-ve/quan-ly-phong.webp",
    description: t("Thấy ngay 5 phòng còn trống ở ba nhà và danh sách cư dân vừa nhận phòng trong tháng."),
    alt: t("Tổng quan chủ trọ hiển thị 25 trên 30 phòng đang thuê và 5 phòng còn trống."),
  },
  {
    label: t("Sắp lịch sửa chữa"),
    image: "/loi-ve/quan-ly-bao-tri.webp",
    description:
      t("Hai yêu cầu đang chờ phân công. Chủ trọ đối chiếu với lịch kỹ thuật để xếp người tới kiểm tra."),
    alt: t("Màn hình bảo trì có yêu cầu rò nước, công việc đang sửa và lịch kỹ thuật viên."),
  },
  {
    label: t("Đối chiếu tiền đã thu"),
    image: "/loi-ve/quan-ly-dien-nuoc.webp",
    description:
      t("Trong kỳ mẫu, một hóa đơn đã thu và hai hóa đơn còn chờ. Chủ trọ có thể đối chiếu số tiền theo từng phòng."),
    alt: t("Màn hình tiền điện nước có 262.500 đồng đã thu và 609.000 đồng cần thu."),
  },
];
const stages = [
  {
    label: t("Báo sự cố"),
    role: t("Cư dân"),
    title: t("Gửi ảnh chỗ rò nước"),
    copy: t("Cư dân chọn phòng, mô tả sự cố và đính kèm ảnh để chủ trọ biết vị trí cần kiểm tra."),
  },
  {
    label: t("Giao việc"),
    role: t("Chủ trọ và kỹ thuật viên"),
    title: t("Giao đúng người đến sửa"),
    copy: t("Chủ trọ xem yêu cầu và phân công kỹ thuật viên. Người được giao tiếp nhận việc và cập nhật tiến độ tại phòng A102."),
  },
  {
    label: t("Hoàn tất"),
    role: t("Kỹ thuật viên và chủ trọ"),
    title: t("Kiểm tra lại rồi đóng yêu cầu"),
    copy: t("Kỹ thuật viên ghi kết quả sau khi sửa. Chủ trọ kiểm tra, đóng yêu cầu và tra lại lịch sử bảo trì khi cần."),
  },
];

function Arrow({ up = false }: { up?: boolean }) {
  return (
    <svg aria-hidden="true">
      <use href={up ? "#up" : "#arrow"} />
    </svg>
  );
}

function Header({ account }: { account?: { name: string; path: string } }) {
  const [open, setOpen] = useState(false);
  const header = useRef<HTMLElement>(null);
  const toggle = useRef<HTMLButtonElement>(null);
  useEffect(() => {
    if (!open) return;
    const compact = window.matchMedia("(max-width: 1000px)");
    const onBreakpoint = () => setOpen(false);
    const onOutside = (event: PointerEvent) => {
      if (event.target instanceof Node && !header.current?.contains(event.target)) setOpen(false);
    };
    const onEscape = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        setOpen(false);
        toggle.current?.focus();
      }
    };
    compact.addEventListener("change", onBreakpoint);
    document.addEventListener("pointerdown", onOutside);
    document.addEventListener("keydown", onEscape);
    return () => {
      compact.removeEventListener("change", onBreakpoint);
      document.removeEventListener("pointerdown", onOutside);
      document.removeEventListener("keydown", onEscape);
    };
  }, [open]);
  return (
    <header ref={header} className="top wrap">
      <a
        className="brand"
        href="#dau-trang"
        aria-label={t("SmartLiving, đầu trang")}
        onClick={() => setOpen(false)}
      >
        <img src="/brand/logo-mark.png" alt="" width="43" height="43" />
        <span>SmartLiving</span>
      </a>
      <button
        ref={toggle}
        id="menu-button"
        className="menu-button"
        aria-expanded={open}
        aria-controls="main-navigation"
        type="button"
        onClick={() => setOpen(!open)}
      >
        Menu <span aria-hidden="true">☰</span>
      </button>
      <nav
        id="main-navigation"
        className={open ? "main-nav is-open" : "main-nav"}
        aria-label={t("Điều hướng chính")}
      >
        {[
          ["chu-tro", t("Dành cho chủ trọ")],
          ["nha-cung-cap", t("Các nhà cung cấp dịch vụ")],
          ["hoi-dap", t("Hỏi đáp")],
        ].map(([id, label]) => (
          <a
            key={id}
            href={"#" + id}
            onClick={() => {
              if (open) {
                setOpen(false);
                document.getElementById(id)?.focus({ preventScroll: true });
              }
            }}
          >
            {label}
          </a>
        ))}
        {account ? (
          <Link
            className="button ghost account-link"
            to={account.path}
            aria-label={t("Vào trang quản lý của ") + account.name}
          >
            {account.name}
          </Link>
        ) : (
          <>
            <Link className="login" to="/login">
              {t("Đăng nhập")}
            </Link>
            <Link className="button ghost" to="/register">
              {t("Tạo tài khoản")}
            </Link>
          </>
        )}
      </nav>
    </header>
  );
}

function ScreenGallery() {
  const [selected, setSelected] = useState(0);
  const [zoomed, setZoomed] = useState(false);
  const dialog = useRef<HTMLDialogElement>(null);
  const trigger = useRef<HTMLAnchorElement>(null);
  const canvas = useRef<HTMLDivElement>(null);
  const screen = screens[selected];
  function setZoom(value: boolean) {
    setZoomed(value);
    canvas.current?.scroll(0, 0);
  }
  return (
    <section className="showcase section wrap" id="man-hinh" aria-labelledby="screen-title">
      <p className="kicker">
        <span aria-hidden="true" />
        {t("Bên trong SmartLiving")}
      </p>
      <h2 id="screen-title">
        {t("Cả dãy trọ")} <em>{t("trong một màn hình.")}</em>
      </h2>
      <div className="show-grid">
        <figure>
          <div className="app-board">
            <img
              id="screen-image"
              src={screen.image}
              width="2160"
              height="1536"
              alt={screen.alt}
              loading="lazy"
            />
          </div>
          <figcaption className="screen-label">{t("Cổng chủ trọ · Dữ liệu minh họa")}</figcaption>
        </figure>
        <div className="screen-info">
          <div className="screen-tools" role="group" aria-label={t("Chọn màn hình tổng quan")}>
            {screens.map((item, index) => (
              <button
                key={item.image}
                type="button"
                data-screen={index}
                aria-pressed={selected === index}
                onClick={() => setSelected(index)}
              >
                {item.label}
                <Arrow />
              </button>
            ))}
          </div>
          <p id="screen-note" className="screen-note" aria-live="polite">
            {screen.description}
          </p>
          <a
            id="screen-enlarge"
            ref={trigger}
            className="textlink"
            href={screen.image}
            target="_blank"
            rel="noopener"
            onClick={(event) => {
              if (
                event.metaKey ||
                event.ctrlKey ||
                event.shiftKey ||
                event.altKey ||
                typeof dialog.current?.showModal !== "function"
              )
                return;
              event.preventDefault();
              setZoom(false);
              dialog.current.showModal();
              dialog.current.querySelector<HTMLButtonElement>("#viewer-close")?.focus();
            }}
          >
            {t("Mở ảnh kích thước lớn")} <Arrow up />
          </a>
        </div>
      </div>
      <dialog
        id="screen-dialog"
        ref={dialog}
        aria-labelledby="viewer-title"
        onClose={() => trigger.current?.focus({ preventScroll: true })}
      >
        <div className="viewer-toolbar">
          <h2 id="viewer-title">{screen.label}</h2>
          <button id="viewer-zoom" type="button" aria-pressed={zoomed} onClick={() => setZoom(!zoomed)}>
            {zoomed ? t("Vừa màn hình") : "Xem 100%"}
          </button>
          <button id="viewer-close" type="button" onClick={() => dialog.current?.close()}>
            {t("Đóng")}
          </button>
        </div>
        <div ref={canvas} className={zoomed ? "viewer-canvas zoomed" : "viewer-canvas"}>
          <img
            id="viewer-image"
            src={screen.image}
            width="2160"
            height="1536"
            alt={screen.alt}
            loading="lazy"
          />
        </div>
      </dialog>
    </section>
  );
}

function Electricity() {
  const [reading, setReading] = useState("1343");
  const entered = reading.trim();
  const value = Number(entered.replaceAll(".", ""));
  let error = "";
  if (!entered) error = t("Nhập chỉ số mới để tính tiền điện.");
  else if (!/^(?:\d{1,7}|\d{1,3}(?:\.\d{3})+)$/.test(entered) || value > 9999999)
    error = t("Nhập chỉ số nguyên từ 0 đến 9.999.999 kWh.");
  else if (value < previousReading) error = t("Chỉ số mới phải từ 1.260 kWh trở lên.");
  const usage = value - previousReading;
  return (
    <section className="section wrap case-grid billing" id="dien-nuoc" aria-labelledby="electric-title">
      <div className="case-copy">
        <p className="kicker">
          <span aria-hidden="true" />
          {t("Điện nước và hóa đơn")}
        </p>
        <h2 id="electric-title">
          {t("Chốt chỉ số.")}
          <br />
          <em>{t("Rõ khoản thu.")}</em>
        </h2>
        <p>
          {t("Cuối kỳ, chủ trọ ghi chỉ số từng phòng và lập hóa đơn theo đơn giá của nhà. Cư dân xem số tiền cần đóng. Chủ trọ đối chiếu thanh toán để biết phòng nào còn nợ.")}
        </p>
        <p className="try-note">{t("Thử đổi chỉ số mới để xem tiền điện của phòng A102.")}</p>
      </div>

      <div className="receipt">
        <header className="receipt-head">
          <span className="mini-logo">
            <img src="/brand/logo-mark.png" alt="" width="23" height="23" /> SmartLiving
          </span>
          <span>{t("Phiếu minh họa")}</span>
        </header>
        <div className="receipt-room">
          <h3>{t("Phòng A102")}</h3>
          <span>{t("Điện sinh hoạt · Kỳ 11/2026")}</span>
        </div>
        <dl className="reading">
          <div>
            <dt>{t("Chỉ số cũ")}</dt>
            <dd>
              {number.format(previousReading)} <small>kWh</small>
            </dd>
          </div>
          <div>
            <dt>
              <label htmlFor="new-reading">{t("Chỉ số mới")}</label>
            </dt>
            <dd className="input-value">
              <input
                id="new-reading"
                type="text"
                inputMode="numeric"
                value={reading}
                onChange={(e) => setReading(e.target.value)}
                aria-invalid={Boolean(error)}
                aria-describedby="read-unit reading-error"
                autoComplete="off"
                spellCheck={false}
              />
              <small id="read-unit">kWh</small>
            </dd>
          </div>
          <div>
            <dt>{t("Đơn giá minh họa")}</dt>
            <dd>
              {number.format(UNIT_PRICE)} <small>{t("đ/kWh")}</small>
            </dd>
          </div>
        </dl>
        <p className="error" id="reading-error" hidden={!error}>
          {error}
        </p>
        <div className="receipt-total" aria-live="polite" aria-atomic="true">
          <div>
            <span>{t("Tiền điện trong kỳ")}</span>
            <small id="equation">
              {error ? t("Chờ chỉ số hợp lệ") : number.format(usage) + t(" kWh × 3.500 đ")}
            </small>
          </div>
          <strong id="bill-total">
            {error ? (
              "—"
            ) : (
              <>
                {number.format(usage * UNIT_PRICE)} <small>{t("đ")}</small>
              </>
            )}
          </strong>
        </div>
      </div>
      <details id="ledger" className="ledger-extra">
        <summary>
          {t("Thử bảng tính cho 5 phòng")}{" "}
          <svg aria-hidden="true">
            <use href="#plus" />
          </svg>
        </summary>
        <MeterLedger />
      </details>
    </section>
  );
}

function Repair() {
  const [active, setActive] = useState(0);
  const buttons = useRef<(HTMLButtonElement | null)[]>([]);
  const stage = stages[active];
  return (
    <section className="section wrap repair" id="bao-tri" aria-labelledby="repair-title">
      <div className="section-heading">
        <div>
          <p className="kicker">
            <span aria-hidden="true" />
            {t("Bảo trì nhà trọ")}
          </p>
          <h2 id="repair-title">
            {t("Một lần báo hỏng.")}
            <br />
            <em>{t("Theo đến khi sửa xong.")}</em>
          </h2>
        </div>
        <p>
          {t("Từ bức ảnh đầu tiên của cư dân đến kết quả kiểm tra của chủ trọ, mỗi người biết mình cần làm gì tiếp theo.")}
        </p>
      </div>
      <div className="repair-grid">
        <figure className="pipe-art">
          <svg
            viewBox="0 0 420 215"
            aria-hidden="true"
            fill="none"
            strokeLinecap="round"
            strokeLinejoin="round"
          >
            <g stroke="#b4cbd7" strokeWidth="1">
              <path d="M28 39h321M30 171h336M57 21v172M324 48v146" strokeDasharray="4 6" />
              <path d="M36 45v118m-5-112 10-10m-10 128 10-10M82 182h223m-219 6 10-12m195 12 10-12" />
            </g>
            <g fill="#d7e9ef" stroke="#23527b" strokeWidth="2.3">
              <path d="M57 86h108l17-18h47l18 18h37c22 0 37 15 37 35v12h-24v-10c0-10-7-16-18-16h-34l-16 14h-47l-17-14H57Z" />
              <path d="M55 75h16v43H55zM68 80h12v33H68zM191 68V56h29v12zM201 56V40h8v16z" />
              <path d="M172 28q-6-2-9 4t4 10l28-4 11 4 11-4 28 4q6-2 4-8t-9-6l-24 4-10-4-9 4z" />
              <path d="M294 133h31v10h-31z" />
            </g>
            <g stroke="#507894" strokeWidth="1.1">
              <path d="M85 91h74m-74 11h72m97-11h23m-86-15h27m-26 38h30m71 24h28" />
              <path d="m178 84 5-5m-3 12 11-12m-8 19 17-18m-12 23 16-16m-9 21 14-15m-6 16 11-11m5 12 13-13" />
            </g>
            <g fill="#1953a8">
              <path d="M310 147c-2 5-8 12-8 17a8 8 0 0 0 16 0c0-5-6-12-8-17z" />
              <circle cx="310" cy="186" r="2.3" />
            </g>
          </svg>
          <figcaption>
            <span>{t("Phòng A102")}</span>{t("Rò nước dưới chậu rửa")}
          </figcaption>
        </figure>

        <div className="repair-demo">
          <div className="stage-picker" role="group" aria-label={t("Các bước xử lý sự cố")}>
            {stages.map((item, index) => (
              <button
                type="button"
                key={item.label}
                ref={(el) => {
                  buttons.current[index] = el;
                }}
                data-stage={index}
                aria-pressed={active === index}
                onClick={() => setActive(index)}
                onKeyDown={(event) => {
                  if (event.key !== "ArrowLeft" && event.key !== "ArrowRight") return;
                  event.preventDefault();
                  const next =
                    (index + (event.key === "ArrowRight" ? 1 : -1) + stages.length) % stages.length;
                  buttons.current[next]?.focus();
                  setActive(next);
                }}
              >
                {item.label}
              </button>
            ))}
          </div>
          <div className="stage-panel" aria-live="polite" aria-atomic="true">
            <p id="stage-role">{stage.role}</p>
            <h3 id="stage-title">{stage.title}</h3>
            <p id="stage-copy">{stage.copy}</p>
          </div>
        </div>
      </div>
    </section>
  );
}

export function LandingPage() {
  const { user } = useAuth();
  const { hash } = useLocation();
  const startPath = user ? portalHome(user.role) : "/register";
  const startLabel = user ? t("Vào trang quản lý") : t("Tạo tài khoản chủ trọ");
  useEffect(() => {
    const id = hash.slice(1);
    if (!id) return;
    const section = document.getElementById(legacySections[id] || id);
    if (section instanceof HTMLDetailsElement) section.open = true;
    section?.scrollIntoView();
  }, [hash]);

  return (
    <div className="loi-ve">
      <a className="skip" href="#noi-dung">
        {t("Đến nội dung chính")}
      </a>
      <svg xmlns="http://www.w3.org/2000/svg" className="symbols" aria-hidden="true">
        <defs>
          <symbol id="arrow" viewBox="0 0 24 24">
            <path d="M4 12h15m-6-6 6 6-6 6" />
          </symbol>
          <symbol id="up" viewBox="0 0 24 24">
            <path d="M6 18 18 6M7 6h11v11" />
          </symbol>
          <symbol id="down" viewBox="0 0 24 24">
            <path d="M5 9l7 7 7-7" />
          </symbol>
          <symbol id="plus" viewBox="0 0 24 24">
            <path d="M12 4v16M4 12h16" />
          </symbol>
        </defs>
      </svg>

      <div className="site" id="dau-trang">
        <Header account={user ? { name: user.displayName, path: startPath } : undefined} />
        <main id="noi-dung" tabIndex={-1}>
          <div className="opening">
            <section className="hero" aria-labelledby="hero-title">
              <div className="hero-art">
                <img
                  id="corridor"
                  src="/loi-ve/hanh-lang.webp"
                  width="970"
                  height="714"
                  alt={t("Hành lang một dãy trọ, cánh cửa mở ra ban công sáng.")}
                  {...{ fetchpriority: "high" }}
                />
              </div>
              <div className="hero-copy wrap">
                <p className="kicker">
                  <span aria-hidden="true" />
                  {t("Phần mềm quản lý nhà trọ")}
                </p>
                <h1 id="hero-title">
                  {t("Một phòng trống.")}
                  <br />
                  <em>{t("Một người mới.")}</em>
                </h1>
                <p className="intro">
                  {t("Từ ngày trao chìa khóa đến kỳ thu điện nước, chủ trọ theo dõi từng phòng, từng khoản thu và từng việc cần sửa trên SmartLiving.")}
                </p>
                <div className="actions">
                  <Link className="button primary" to={startPath}>
                    {startLabel}
                  </Link>
                  <a className="textlink" href="#chu-tro">
                    {t("Xem cách hoạt động")}{" "}
                    <svg aria-hidden="true">
                      <use href="#arrow" />
                    </svg>
                  </a>
                </div>
              </div>
            </section>
            <section
              className="handover wrap section"
              tabIndex={-1}
              id="chu-tro"
              aria-labelledby="handover-title"
            >
              <h2 id="handover-title">
                {t("Bàn giao phòng")} <em>{t("theo từng bước.")}</em>
              </h2>
              <p className="section-lead">
                {t("Một lần nhận phòng tại nhà trọ, từ lúc kiểm tra phòng trống đến khi ghi nhận ngày vào ở.")}
              </p>
              <div className="handover-grid">
                <figure className="courtyard">
                  <img
                    src="/loi-ve/san-chung.webp"
                    alt={t("Khoảng sân chung và cầu thang dẫn lên các phòng trọ.")}
                    width="565"
                    height="457"
                  />
                  <svg className="plan-key" viewBox="0 0 400 110" aria-hidden="true">
                    <g fill="none" stroke="currentColor">
                      <path strokeWidth="3" fill="#e1edf4" d="M25 18h132v80h-36m-36 0H25Z" />
                      <path
                        d="M25 8h132M21 12l8-9m125 9 8-9M86 98V66a34 34 0 0 1 34 32M95 18v31h62M35 27h36v48H35zm2 3h32v12H37z"
                        strokeWidth="1.6"
                      />
                    </g>
                    <g transform="translate(215 40) rotate(-13)" fill="currentColor">
                      <path
                        fillRule="evenodd"
                        d="M4 27a19 19 0 1 1 34-10h69v7h-8v7h-8v-7h-7v6h-7v-8H38A19 19 0 0 1 4 27Zm4-11a7 7 0 1 0 14 0 7 7 0 1 0-14 0Z"
                      />
                      <path d="M36 15h72v2H36z" />
                    </g>
                  </svg>
                </figure>
                <ol className="steps">
                  <li>
                    <span className="step-number">1</span>
                    <h3>{t("Chọn phòng còn trống")}</h3>
                    <p>{t("Kiểm tra tình trạng, giá thuê và sức chứa của từng phòng trong nhà trọ.")}</p>
                  </li>
                  <li>
                    <span className="step-number">2</span>
                    <h3>{t("Ghi nhận người ở")}</h3>
                    <p>
                      {t("Gắn hồ sơ cư dân với phòng và ngày bắt đầu lưu trú. Khi cần, chủ trọ tra lại được người ở từng phòng.")}
                    </p>
                  </li>
                  <li>
                    <span className="step-number">3</span>
                    <h3>{t("Trao chìa khóa")}</h3>
                    <p>
                      {t("Đối chiếu thông tin người nhận, theo dõi hợp đồng và tiền cọc. Sau này, việc chuyển hoặc trả phòng cũng có hồ sơ để tra cứu.")}
                    </p>
                  </li>
                </ol>
              </div>
            </section>
            <LandingTrace />
          </div>

          <ScreenGallery />
          <Electricity />
          <Repair />
          <section
            className="section wrap providers"
            tabIndex={-1}
            id="nha-cung-cap"
            aria-labelledby="provider-title"
          >
            <div className="provider-top">
              <p className="kicker">
                <span aria-hidden="true" />
                {t("Dành cho nhà cung cấp dịch vụ")}
              </p>
              <h2 id="provider-title">
                {t("Từ tiệm quen đầu ngõ")}
                <br />
                <em>{t("đến cư dân quanh nhà.")}</em>
              </h2>
            </div>
            <div className="provider-grid">
              <figure className="shop">
                <img
                  src="/loi-ve/tiem-giat.webp"
                  width="1100"
                  height="760"
                  alt={t("Minh họa một tiệm giặt ủi trong khu dân cư.")}
                  loading="lazy"
                />
              </figure>
              <div className="provider-copy">
                <p>
                  {t("Tiệm giặt ủi, cửa hàng sửa điện hay cơ sở dịch vụ trong khu phố có thể giới thiệu dịch vụ để cư dân gần đó tìm thấy và liên hệ.")}
                </p>
                <ol className="provider-steps">
                  <li>
                    <strong>{t("Tạo tài khoản nhà cung cấp")}</strong>
                    <span>
                      {t("Chọn vai trò Nhà cung cấp dịch vụ khi đăng ký và xác thực email.")}
                    </span>
                  </li>
                  <li>
                    <strong>{t("Gửi hồ sơ nhà cung cấp")}</strong>
                    <span>
                      {t("Đăng nhập bằng tài khoản nhà cung cấp và gửi thông tin cơ sở để quản trị viên xét duyệt.")}
                    </span>
                  </li>
                  <li>
                    <strong>{t("Công khai dịch vụ")}</strong>
                    <span>
                      {t("Khi hồ sơ nhà cung cấp và dịch vụ đều được duyệt, bạn có thể bật hiển thị cho cư dân trong khu vực.")}
                    </span>
                  </li>
                </ol>
                <Link className="button ghost" to={user ? startPath : "/register?role=provider"}>
                  {user ? startLabel : t("Đăng ký nhà cung cấp dịch vụ")} <Arrow />
                </Link>
              </div>
            </div>
          </section>

          <section className="section wrap faq" tabIndex={-1} id="hoi-dap" aria-labelledby="faq-title">
            <div>
              <p className="kicker">
                <span aria-hidden="true" />
                {t("Hỏi đáp")}
              </p>
              <h2 id="faq-title">
                {t("Trước khi")}
                <br />
                <em>{t("bắt đầu.")}</em>
              </h2>
            </div>
            <div className="faq-items">
              <details open>
                <summary>
                  {t("Chủ trọ mới bắt đầu từ đâu?")}
                  <svg aria-hidden="true">
                    <use href="#plus" />
                  </svg>
                </summary>
                <p>
                  {t("Tạo tài khoản chủ trọ bằng email, nhập mã xác thực, sau đó khai báo nhà trọ và thêm phòng đầu tiên. Bạn có thể quản lý nhiều nhà trên cùng một tài khoản.")}
                </p>
              </details>
              <details>
                <summary>
                  {t("Cư dân và kỹ thuật viên dùng SmartLiving thế nào?")}
                  <svg aria-hidden="true">
                    <use href="#plus" />
                  </svg>
                </summary>
                <p>
                  {t("Cư dân dùng tài khoản liên kết với nhà trọ để xem hóa đơn, gửi yêu cầu bảo trì và tìm dịch vụ gần nhà. Kỹ thuật viên dùng tài khoản được mời để nhận việc và cập nhật tiến độ sửa chữa.")}
                </p>
              </details>
              <details>
                <summary>
                  {t("Tôi có tiệm dịch vụ, cần chuẩn bị gì?")}
                  <svg aria-hidden="true">
                    <use href="#plus" />
                  </svg>
                </summary>
                <p>
                  {t("Đăng ký tài khoản với vai trò Nhà cung cấp dịch vụ. Chuẩn bị tên cơ sở, số điện thoại, địa chỉ và vị trí để hoàn thiện hồ sơ sau khi đăng nhập; quản trị viên duyệt hồ sơ trước khi cư dân thấy.")}
                </p>
              </details>
            </div>
          </section>

          <section className="wrap closing" aria-labelledby="closing-title">
            <div>
              <h2 id="closing-title">
                {t("Sẵn sàng đón")} <em>{t("cư dân mới?")}</em>
              </h2>
              <p>{t("Bắt đầu từ căn phòng đầu tiên của bạn.")}</p>
            </div>
            <div className="closing-actions">
              <Link className="button primary" to={startPath}>
                {startLabel} <Arrow />
              </Link>
              <a className="textlink" href="#nha-cung-cap">
                {t("Tôi là nhà cung cấp dịch vụ")}
              </a>
            </div>
          </section>
        </main>
        <footer className="wrap footer" id="lien-he">
          <a className="brand" href="#dau-trang" aria-label={t("SmartLiving, về đầu trang")}>
            <img src="/brand/logo-mark.png" width="32" height="32" alt="" />
            SmartLiving
          </a>
          <a href="#chu-tro">{t("Chủ trọ")}</a>
          <a href="#nha-cung-cap">{t("Các nhà cung cấp dịch vụ")}</a>
          <a href="#hoi-dap">{t("Hỏi đáp")}</a>
          <span>smartlivinghome.online</span>
        </footer>
      </div>
    </div>
  );
}

function MeterLedger() {
  const [readings, setReadings] = useState<string[]>(() => LEDGER.map((room) => String(room.next)));
  const rows = LEDGER.map((room, index) => {
    const reading = readings[index];
    const invalid = reading !== "" && Number(reading) < room.old;
    const used = invalid || reading === "" ? null : Number(reading) - room.old;
    return { ...room, reading, invalid, used, amount: used === null ? null : used * UNIT_PRICE };
  });
  const ready = rows.filter((row) => row.amount !== null).length;
  const total = rows.reduce((sum, row) => sum + (row.amount ?? 0), 0);

  return (
    <figure className="sl-ledger">
      <figcaption>
        <span>
          <Receipt size={18} aria-hidden="true" />
          {t("Tiền điện tháng 10")}
        </span>
        <small>{formatMoney(UNIT_PRICE)}/kWh</small>
      </figcaption>
      <div className="sl-ledger-scroll">
        <table>
          <caption className="sr-only">{t("Bảng chốt số điện mẫu, có thể sửa cột số mới")}</caption>
          <thead>
            <tr>
              {[t("Phòng"), t("Số cũ"), t("Số mới"), "kWh", t("Thành tiền")].map((head) => (
                <th key={head} scope="col">
                  {head}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {rows.map((row, index) => (
              <tr key={row.room}>
                <th scope="row">{row.room}</th>
                <td>{row.old}</td>
                <td>
                  <input
                    aria-label={t("Số mới phòng {0}", row.room)}
                    aria-invalid={row.invalid}
                    aria-describedby={row.invalid ? `sl-error-${index}` : undefined}
                    inputMode="numeric"
                    value={row.reading}
                    onChange={(event) => {
                      const digits = event.target.value.replace(/\D/g, "").slice(0, 5);
                      setReadings((previous) => previous.map((value, i) => (i === index ? digits : value)));
                    }}
                  />
                </td>
                <td>
                  {row.invalid ? (
                    <small className="sl-invalid" id={`sl-error-${index}`}>
                      {t("Nhỏ hơn số cũ")}
                    </small>
                  ) : (
                    (row.used ?? "–")
                  )}
                </td>
                <td>{row.amount === null ? "–" : formatMoney(row.amount)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <div className="sl-ledger-total">
        <span aria-live="polite">
          {ready === rows.length && <Check size={16} aria-hidden="true" />}{t("Đã chốt")} {ready}/{rows.length} {t("phòng")}
        </span>
        <p>
          {t("Tổng tiền điện")}<strong>{formatMoney(total)}</strong>
        </p>
      </div>
    </figure>
  );
}
