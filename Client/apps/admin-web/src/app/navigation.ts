import { MANAGEMENT_ROLES, type Role } from "../features/auth";

const EVERY_PORTAL_ROLE: readonly Role[] = ["OWNER", "ADMIN", "RESIDENT", "TECHNICIAN"];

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
  /** Roles that see the item; omitted = the management roles (OWNER, ADMIN). */
  roles?: readonly Role[];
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
    title: "Tài khoản",
    description: "Hồ sơ, bảo mật và thông báo (mở từ menu ảnh đại diện).",
    items: [
      { to: "/profile", label: "Hồ sơ của tôi", code: "FE-02", summary: "Thông tin cá nhân, ảnh đại diện và giấy tờ tuỳ thân.", roles: EVERY_PORTAL_ROLE, customPage: true, accountMenu: true },
      { to: "/account/password", label: "Đổi mật khẩu", code: "FE-01", summary: "Cập nhật mật khẩu tài khoản.", roles: EVERY_PORTAL_ROLE, customPage: true, accountMenu: true },
      { to: "/notifications", label: "Thông báo", code: "FE-19", summary: "Hoá đơn, thanh toán, bảo trì và thông báo chung.", roles: EVERY_PORTAL_ROLE, customPage: true, accountMenu: true },
    ],
  },
  {
    id: "property",
    title: "Nhà trọ & phòng",
    description: "Nhà trọ (toà nhà) và các phòng trọ bên trong.",
    items: [
      { to: "/minihouses", label: "Nhà trọ", code: "FE-03", summary: "Danh sách nhà trọ, địa chỉ, hồ sơ pháp lý và xác minh.", customPage: true },
      { to: "/rooms", label: "Phòng trọ", code: "FE-04", summary: "Phòng của từng nhà trọ: mã phòng, giá thuê, sức chứa, trạng thái.", customPage: true },
    ],
  },
  {
    id: "residents",
    title: "Cư dân & hợp đồng",
    description: "Cư dân, nhận/trả phòng và hợp đồng thuê.",
    items: [
      { to: "/residents", label: "Cư dân", code: "FE-05", summary: "Hồ sơ và liên hệ của cư dân.", customPage: true },
      { to: "/identity-reviews", label: "Xác minh CCCD", code: "FE-02", summary: "CCCD cư dân tải lên từ lần thứ 2 cần chủ trọ xác minh.", roles: ["OWNER"], customPage: true },
      { to: "/occupancy", label: "Lưu trú", code: "FE-06", summary: "Nhận phòng, trả phòng, chuyển phòng và người đại diện.", customPage: true },
      { to: "/contracts", label: "Hợp đồng thuê", code: "FE-22", summary: "Hợp đồng, tiền cọc, gia hạn và thanh lý.", customPage: true },
    ],
  },
  {
    id: "billing",
    title: "Tài chính",
    description: "Chỉ số điện nước, hoá đơn và thanh toán hằng tháng.",
    items: [
      { to: "/utility", label: "Chỉ số điện nước", code: "FE-07 / FE-08", summary: "Chỉ số điện, nước theo phòng và kỳ.", customPage: true },
      { to: "/billing", label: "Hoá đơn", code: "FE-09", summary: "Đơn giá và hoá đơn theo phòng, theo kỳ.", customPage: true },
      { to: "/payments", label: "Thanh toán", code: "FE-23", summary: "Tiền phòng + điện nước và xác nhận thanh toán.", roles: ["OWNER", "RESIDENT"], customPage: true },
    ],
  },
  {
    id: "operations",
    title: "Vận hành",
    description: "Yêu cầu sửa chữa, kỹ thuật viên và chẩn đoán AI.",
    items: [
      { to: "/maintenance", label: "Bảo trì", code: "FE-10 / FE-11", summary: "Yêu cầu sửa chữa, bảng chờ xử lý và phân công.", customPage: true },
      { to: "/maintenance/history", label: "Lịch sử bảo trì", code: "FE-13", summary: "Hồ sơ, tiến trình, lịch sử phòng và chi phí.", customPage: true },
      { to: "/technicians", label: "Kỹ thuật viên", code: "FE-14", summary: "Danh sách, chuyên môn và lịch trống.", customPage: true },
      { to: "/my-maintenance", label: "Yêu cầu sửa chữa", code: "FE-10 / FE-13", summary: "Báo sự cố trong phòng và theo dõi tiến độ.", roles: ["RESIDENT"], customPage: true },
      { to: "/my-tasks", label: "Công việc của tôi", code: "FE-12 / FE-14", summary: "Nhận, cập nhật và hoàn thành việc được giao.", roles: ["TECHNICIAN"], customPage: true },
      { to: "/ai", label: "Trợ lý AI", code: "FE-21", summary: "Chẩn đoán sự cố và cảnh báo tiêu thụ bất thường.", customPage: true },
    ],
  },
  {
    id: "external",
    title: "Dịch vụ quanh khu",
    description: "Địa điểm và nhà cung cấp dịch vụ quanh nhà trọ.",
    items: [
      { to: "/discovery", label: "Khám phá lân cận", code: "FE-15 / FE-16", summary: "Địa điểm quanh nhà trọ trên bản đồ.", customPage: true },
      { to: "/providers", label: "Nhà cung cấp", code: "FE-17", summary: "Doanh nghiệp địa phương và xác minh.", customPage: true },
      { to: "/local-services", label: "Dịch vụ địa phương", code: "FE-18", summary: "Danh sách dịch vụ đã đăng và danh mục.", customPage: true },
    ],
  },
  {
    id: "system",
    title: "Quản trị hệ thống",
    description: "Người dùng, vai trò, khoá tài khoản và nhật ký bảo mật.",
    items: [
      { to: "/admin", label: "Quản trị người dùng", code: "FE-20", summary: "Tài khoản, vai trò, khoá tài khoản và nhật ký.", roles: ["ADMIN"], customPage: true },
    ],
  },
];

/** Groups with only the items the role may see; empty groups are dropped. */
export function navForRole(role: Role | undefined): NavGroup[] {
  return NAV_GROUPS
    .map((group) => ({ ...group, items: group.items.filter((item) => role !== undefined && (item.roles ?? MANAGEMENT_ROLES).includes(role)) }))
    .filter((group) => group.items.length > 0);
}

/** Group and item of a path, for breadcrumbs. */
export function findNav(pathname: string): { group: NavGroup; item: NavItem } | undefined {
  for (const group of NAV_GROUPS) {
    const item = group.items.find((i) => i.to === pathname);
    if (item) return { group, item };
  }
  return undefined;
}
