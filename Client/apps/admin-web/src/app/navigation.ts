import type { Role } from "../features/auth";
import { t } from "../shared/i18n/language";

const EVERY_PORTAL_ROLE: readonly Role[] = ["OWNER", "ADMIN", "RESIDENT", "TECHNICIAN", "PROVIDER"];

// Access follows the Permission Matrix of the backlog. The web app serves property owners and administrators
// (Report 3, UI-2); residents, technicians and service stations use the mobile app, so their web screens stay minimal.
const OWNER: readonly Role[] = ["OWNER"];
const ADMIN: readonly Role[] = ["ADMIN"];
const PROVIDER: readonly Role[] = ["PROVIDER"];
const RESIDENT: readonly Role[] = ["RESIDENT"];
const ADMIN_AND_PROVIDER: readonly Role[] = ["ADMIN", "PROVIDER"];
const OWNER_AND_ADMIN: readonly Role[] = ["OWNER", "ADMIN"];

// Single source of the portal's information architecture: the sidebar, the routes, the overview cards and the
// breadcrumbs are all built from NAV_GROUPS. Add a screen here, not in several places.

export type NavGroupId = "account" | "property" | "residents" | "billing" | "operations" | "external" | "system";

export interface NavItem {
  to: string;
  label: string;
  /** Feature code(s) from Report 3. */
  code: string;
  /** One-line purpose shown on the overview card and the page header. */
  summary: string;
  /** Roles that see the item and may open its route. */
  roles: readonly Role[];
  /** The route renders its own page instead of the generic feature frame. */
  customPage?: boolean;
  /** Personal screen opened from the avatar menu of the top bar, not listed in the sidebar. */
  accountMenu?: boolean;
}

export interface NavGroup {
  id: NavGroupId;
  title: string;
  description: string;
  items: NavItem[];
}

export const NAV_GROUPS: NavGroup[] = [
  {
    id: "account",
    title: t("Tài khoản"),
    description: t("Hồ sơ, bảo mật và thông báo (mở từ menu ảnh đại diện)."),
    items: [
      { to: "/profile", label: t("Hồ sơ của tôi"), code: "FE-02", summary: t("Thông tin cá nhân, ảnh đại diện và giấy tờ tuỳ thân."), roles: EVERY_PORTAL_ROLE, customPage: true, accountMenu: true },
      { to: "/account/password", label: t("Đổi mật khẩu"), code: "FE-01", summary: t("Cập nhật mật khẩu tài khoản."), roles: EVERY_PORTAL_ROLE, customPage: true, accountMenu: true },
      { to: "/notifications", label: t("Thông báo"), code: "FE-19", summary: t("Hoá đơn, thanh toán, bảo trì và thông báo chung."), roles: EVERY_PORTAL_ROLE, customPage: true, accountMenu: true },
    ],
  },
  {
    id: "property",
    title: t("Nhà trọ & phòng"),
    description: t("Nhà trọ (toà nhà) và các phòng trọ bên trong."),
    items: [
      { to: "/minihouses", label: t("Nhà trọ"), code: "FE-03", summary: t("Danh sách nhà trọ, địa chỉ, hồ sơ pháp lý và xác minh."), roles: OWNER_AND_ADMIN, customPage: true },
      { to: "/rooms", label: t("Phòng trọ"), code: "FE-04", summary: t("Phòng của từng nhà trọ: mã phòng, giá thuê, sức chứa, trạng thái."), roles: OWNER, customPage: true },
    ],
  },
  {
    id: "residents",
    title: t("Cư dân & hợp đồng"),
    description: t("Cư dân, nhận/trả phòng và hợp đồng thuê."),
    items: [
      { to: "/my-home", label: t("Phòng của tôi"), code: "FE-05", summary: t("Phòng ở, hợp đồng và khoản còn phải trả."), roles: RESIDENT, customPage: true },
      { to: "/residents", label: t("Cư dân"), code: "FE-05", summary: t("Hồ sơ và liên hệ của cư dân."), roles: OWNER, customPage: true },
      { to: "/identity-reviews", label: t("Xác minh CCCD"), code: "FE-02", summary: t("CCCD cư dân tải lên từ lần thứ 2 cần chủ trọ xác minh."), roles: OWNER, customPage: true },
      { to: "/occupancy", label: t("Lưu trú"), code: "FE-06", summary: t("Nhận phòng, trả phòng, chuyển phòng và người đại diện."), roles: OWNER, customPage: true },
      { to: "/contracts", label: t("Hợp đồng thuê"), code: "FE-22", summary: t("Hợp đồng, tiền cọc, gia hạn và thanh lý."), roles: OWNER, customPage: true },
    ],
  },
  {
    id: "billing",
    title: t("Tài chính"),
    description: t("Chỉ số điện nước, hoá đơn và thanh toán hằng tháng."),
    items: [
      { to: "/my-bills", label: t("Hoá đơn cần thanh toán"), code: "FE-09 / FE-23", summary: t("Tiền phòng và điện nước còn phải trả."), roles: RESIDENT, customPage: true },
      { to: "/my-payments", label: t("Lịch sử thanh toán"), code: "FE-23", summary: t("Các lần đã thanh toán và trạng thái xác nhận."), roles: RESIDENT, customPage: true },
      { to: "/my-utilities", label: t("Điện nước"), code: "FE-07 / FE-08", summary: t("Chỉ số điện, nước và hoá đơn của phòng."), roles: RESIDENT, customPage: true },
      { to: "/utility", label: t("Chỉ số điện nước"), code: "FE-07 / FE-08", summary: t("Chỉ số điện, nước theo phòng và kỳ."), roles: OWNER, customPage: true },
      { to: "/billing", label: t("Hoá đơn"), code: "FE-09", summary: t("Đơn giá và hoá đơn theo phòng, theo kỳ."), roles: OWNER, customPage: true },
      { to: "/payments", label: t("Thanh toán"), code: "FE-23", summary: t("Tiền phòng + điện nước và xác nhận thanh toán."), roles: OWNER, customPage: true },
    ],
  },
  {
    id: "operations",
    title: t("Vận hành"),
    description: t("Yêu cầu sửa chữa, kỹ thuật viên và chẩn đoán AI."),
    items: [
      { to: "/maintenance", label: t("Bảo trì"), code: "FE-10 / FE-11", summary: t("Yêu cầu sửa chữa, bảng chờ xử lý và phân công."), roles: OWNER, customPage: true },
      { to: "/maintenance/history", label: t("Lịch sử bảo trì"), code: "FE-13", summary: t("Hồ sơ, tiến trình, lịch sử phòng và chi phí."), roles: OWNER, customPage: true },
      { to: "/technicians", label: t("Kỹ thuật viên"), code: "FE-14", summary: t("Danh sách, chuyên môn và lịch trống."), roles: OWNER, customPage: true },
      { to: "/my-maintenance", label: t("Yêu cầu sửa chữa"), code: "FE-10 / FE-13", summary: t("Báo sự cố trong phòng và theo dõi tiến độ."), roles: RESIDENT, customPage: true },
      { to: "/my-tasks", label: t("Công việc của tôi"), code: "FE-12 / FE-14", summary: t("Nhận, cập nhật và hoàn thành việc được giao."), roles: ["TECHNICIAN"], customPage: true },
      { to: "/ai", label: t("Trợ lý AI"), code: "FE-21", summary: t("Chẩn đoán sự cố và cảnh báo tiêu thụ bất thường."), roles: ["OWNER", "RESIDENT"], customPage: true },
    ],
  },
  {
    id: "external",
    title: t("Trạm dịch vụ"),
    description: t("Trạm dịch vụ và dịch vụ đăng trên hệ thống."),
    items: [
      { to: "/discovery", label: t("Dịch vụ gần đây"), code: "FE-15", summary: t("Tìm dịch vụ đã công khai quanh địa chỉ hoặc vị trí đã chọn."), roles: RESIDENT, customPage: true },
      { to: "/providers", label: t("Trạm dịch vụ"), code: "FE-17", summary: t("Hồ sơ trạm dịch vụ, xét duyệt và ngừng hoạt động."), roles: ADMIN, customPage: true },
      { to: "/provider-invitations", label: t("Mã mời trạm dịch vụ"), code: "FE-17", summary: t("Tạo mã mời để cơ sở bạn biết rõ đăng ký làm trạm dịch vụ."), roles: OWNER_AND_ADMIN, customPage: true },
      { to: "/sponsored-services", label: t("Xác nhận dịch vụ"), code: "FE-18", summary: t("Xác nhận dịch vụ của các trạm do bạn giới thiệu trước khi quản trị viên duyệt."), roles: OWNER, customPage: true },
      { to: "/provider-profile", label: t("Hồ sơ trạm"), code: "FE-17", summary: t("Thông tin trạm dịch vụ và trạng thái xét duyệt."), roles: PROVIDER, customPage: true },
      { to: "/local-services", label: t("Dịch vụ địa phương"), code: "FE-18", summary: t("Danh sách dịch vụ đã đăng và danh mục."), roles: ADMIN_AND_PROVIDER, customPage: true },
      { to: "/service-reviews", label: t("Đánh giá dịch vụ"), code: "FE-18", summary: t("Xem đánh giá của cư dân, phản hồi hoặc báo cáo đánh giá sai."), roles: PROVIDER, customPage: true },
      { to: "/review-reports", label: t("Quản lý đánh giá"), code: "FE-18", summary: t("Xem mọi đánh giá và xử lý đánh giá bị nhà cung cấp báo cáo: ẩn hoặc giữ lại."), roles: ADMIN, customPage: true },
    ],
  },
  {
    id: "system",
    title: t("Quản trị hệ thống"),
    description: t("Người dùng, vai trò, khoá tài khoản và nhật ký bảo mật."),
    items: [
      { to: "/admin", label: t("Quản trị người dùng"), code: "FE-20", summary: t("Tài khoản, vai trò, khoá tài khoản và nhật ký."), roles: ADMIN, customPage: true },
    ],
  },
];

/** Groups with only the items the role may see; empty groups are dropped. */
export function navForRole(role: Role | undefined): NavGroup[] {
  return NAV_GROUPS
    .map((group) => ({ ...group, items: group.items.filter((item) => role !== undefined && item.roles.includes(role)) }))
    .filter((group) => group.items.length > 0);
}

/** First screen after sign-in: owners land on their overview, administrators on system administration. */
export function homeForRole(role: Role | undefined): string {
  if (role === "ADMIN") return "/admin";
  if (role === "TECHNICIAN") return "/my-tasks";
  if (role === "RESIDENT") return "/my-home";
  if (role === "PROVIDER") return "/provider-profile";
  return "/dashboard";
}

/** The owner overview (/dashboard) shows rooms, revenue and maintenance, which are owner-only data. */
export const canSeeOverview = (role: Role | undefined) => role === "OWNER";

/** Group and item of a path, for breadcrumbs. */
export function findNav(pathname: string): { group: NavGroup; item: NavItem } | undefined {
  for (const group of NAV_GROUPS) {
    const item = group.items.find((i) => i.to === pathname);
    if (item) return { group, item };
  }
  return undefined;
}
