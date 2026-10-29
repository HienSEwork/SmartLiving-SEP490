import { GATEWAY_API_URL } from "../../../shared/api/gateway";
import type { UserAdminItem, SecurityAuditLog, CreateUserPayload, UserRole } from "../domain/user-admin";

const MOCK_USERS: UserAdminItem[] = [
  {
    id: "20000000-0000-0000-0000-000000000001",
    email: "admin@smartliving.local",
    displayName: "Quản trị viên Hệ thống",
    phone: "0900000001",
    role: "ADMIN",
    status: "ACTIVE",
    lastLoginAt: new Date(Date.now() - 1000 * 60 * 12).toISOString(),
    createdAt: "2024-01-01T08:00:00Z",
    department: "Ban Điều Hành & An Ninh",
    assignedPropertiesCount: 8,
  },
  {
    id: "20000000-0000-0000-0000-000000000002",
    email: "owner.diamond@smartliving.local",
    displayName: "Nguyễn Văn Hùng (Chủ nhà Diamond)",
    phone: "0912345678",
    role: "OWNER",
    status: "ACTIVE",
    lastLoginAt: new Date(Date.now() - 1000 * 60 * 95).toISOString(),
    createdAt: "2024-02-15T09:30:00Z",
    department: "Cụm nhà trọ Thảo Điền",
    assignedPropertiesCount: 3,
  },
  {
    id: "20000000-0000-0000-0000-000000000003",
    email: "owner.botanica@smartliving.local",
    displayName: "Trần Thị Mai (Chủ nhà Botanica)",
    phone: "0923456789",
    role: "OWNER",
    status: "ACTIVE",
    lastLoginAt: new Date(Date.now() - 1000 * 60 * 60 * 5).toISOString(),
    createdAt: "2024-03-01T10:00:00Z",
    department: "Cụm nhà trọ Quận 7",
    assignedPropertiesCount: 2,
  },
  {
    id: "20000000-0000-0000-0000-000000000004",
    email: "tech.tuan@smartliving.local",
    displayName: "Lê Minh Tuấn (Kỹ thuật trưởng)",
    phone: "0934567890",
    role: "TECHNICIAN",
    status: "ACTIVE",
    lastLoginAt: new Date(Date.now() - 1000 * 60 * 25).toISOString(),
    createdAt: "2024-03-10T11:15:00Z",
    department: "Đội Bảo Trì & Điện Lạnh",
    assignedPropertiesCount: 5,
  },
  {
    id: "20000000-0000-0000-0000-000000000005",
    email: "tech.long@smartliving.local",
    displayName: "Phạm Hải Long (Kỹ thuật viên Nước)",
    phone: "0945678901",
    role: "TECHNICIAN",
    status: "ACTIVE",
    lastLoginAt: new Date(Date.now() - 1000 * 60 * 60 * 24).toISOString(),
    createdAt: "2024-03-20T14:00:00Z",
    department: "Đội Bảo Trì Điện Nước",
    assignedPropertiesCount: 4,
  },
  {
    id: "20000000-0000-0000-0000-000000000006",
    email: "service.lavie@smartliving.local",
    displayName: "Đại lý Nước Khoáng Thảo Điền",
    phone: "02838991234",
    role: "PROVIDER",
    status: "ACTIVE",
    lastLoginAt: new Date(Date.now() - 1000 * 60 * 60 * 3).toISOString(),
    createdAt: "2024-04-05T08:45:00Z",
    department: "Đối tác Dịch vụ Thiết yếu",
    assignedPropertiesCount: 6,
  },
  {
    id: "20000000-0000-0000-0000-000000000007",
    email: "resident.p101@smartliving.local",
    displayName: "Nguyễn Hoàng Nam (Phòng 101)",
    phone: "0987654321",
    role: "RESIDENT",
    status: "ACTIVE",
    lastLoginAt: new Date(Date.now() - 1000 * 60 * 45).toISOString(),
    createdAt: "2024-04-12T16:20:00Z",
    assignedPropertiesCount: 1,
  },
  {
    id: "20000000-0000-0000-0000-000000000008",
    email: "suspicious.user@mail-throwaway.com",
    displayName: "Tài khoản Đã Khóa (Spam)",
    phone: "0999888777",
    role: "RESIDENT",
    status: "LOCKED",
    lastLoginAt: new Date(Date.now() - 1000 * 60 * 60 * 72).toISOString(),
    createdAt: "2024-04-20T02:11:00Z",
    assignedPropertiesCount: 0,
  },
];

const MOCK_AUDIT_LOGS: SecurityAuditLog[] = [
  {
    id: "audit-01",
    userId: "20000000-0000-0000-0000-000000000001",
    userEmail: "admin@smartliving.local",
    action: "LOGIN",
    ipAddress: "14.161.42.108 (TP. Hồ Chí Minh)",
    userAgent: "Chrome 122 / Windows 11 (2FA Verified)",
    status: "SUCCESS",
    details: "Đăng nhập thành công với khóa bảo mật JWT",
    timestamp: new Date(Date.now() - 1000 * 60 * 12).toISOString(),
  },
  {
    id: "audit-02",
    userId: "20000000-0000-0000-0000-000000000008",
    userEmail: "suspicious.user@mail-throwaway.com",
    action: "ACCOUNT_LOCKED",
    targetResource: "User: suspicious.user@mail-throwaway.com",
    ipAddress: "185.220.101.5 (Tor Exit Node)",
    userAgent: "Tác nhân không xác định",
    status: "WARNING",
    details: "Khóa tài khoản tự động do phát hiện 5 lần nhập sai mật khẩu liên tiếp",
    timestamp: new Date(Date.now() - 1000 * 60 * 60 * 72).toISOString(),
  },
  {
    id: "audit-03",
    userId: "20000000-0000-0000-0000-000000000001",
    userEmail: "admin@smartliving.local",
    action: "ROLE_CHANGED",
    targetResource: "User: tech.tuan@smartliving.local (RESIDENT -> TECHNICIAN)",
    ipAddress: "14.161.42.108",
    userAgent: "Chrome 122 / Windows 11",
    status: "SUCCESS",
    details: "Bổ nhiệm kỹ thuật viên trưởng cụm Thảo Điền",
    timestamp: new Date(Date.now() - 1000 * 60 * 60 * 120).toISOString(),
  },
  {
    id: "audit-04",
    userId: "20000000-0000-0000-0000-000000000004",
    userEmail: "tech.tuan@smartliving.local",
    action: "TOKEN_REFRESH",
    ipAddress: "113.161.88.204",
    userAgent: "Mobile Safari / iOS 17.4",
    status: "SUCCESS",
    details: "Cấp lại phiên làm việc an toàn",
    timestamp: new Date(Date.now() - 1000 * 60 * 25).toISOString(),
  },
];

export const userAdminApi = {
  async listUsers(token?: string | null): Promise<UserAdminItem[]> {
    try {
      if (token) {
        const res = await fetch(`${GATEWAY_API_URL}/admin/users`, {
          headers: { Authorization: `Bearer ${token}` },
        });
        if (res.ok) {
          const json = await res.json();
          const items = json?.data ?? json;
          if (Array.isArray(items) && items.length > 0) {
            return items;
          }
        }
      }
    } catch {
      // Graceful fallback to mock data
    }
    return MOCK_USERS;
  },

  async listAuditLogs(): Promise<SecurityAuditLog[]> {
    return MOCK_AUDIT_LOGS;
  },

  async toggleLock(userId: string, currentStatus: string, reason: string): Promise<{ success: boolean; newStatus: "ACTIVE" | "LOCKED" }> {
    const nextStatus = currentStatus === "ACTIVE" ? "LOCKED" : "ACTIVE";
    // Simulated audit entry
    MOCK_AUDIT_LOGS.unshift({
      id: `audit-${Date.now()}`,
      userId,
      userEmail: "admin@smartliving.local",
      action: nextStatus === "LOCKED" ? "ACCOUNT_LOCKED" : "ACCOUNT_UNLOCKED",
      targetResource: `User: ${userId}`,
      ipAddress: "127.0.0.1 (Local Session)",
      userAgent: "Cổng quản trị web",
      status: "SUCCESS",
      details: `${nextStatus === "LOCKED" ? "Khóa tài khoản" : "Mở khóa tài khoản"}. Lý do: ${reason}`,
      timestamp: new Date().toISOString(),
    });
    return { success: true, newStatus: nextStatus };
  },

  async updateUserRole(userId: string, newRole: UserRole, reason: string): Promise<{ success: boolean }> {
    MOCK_AUDIT_LOGS.unshift({
      id: `audit-${Date.now()}`,
      userId,
      userEmail: "admin@smartliving.local",
      action: "ROLE_CHANGED",
      targetResource: `User: ${userId} -> ${newRole}`,
      ipAddress: "127.0.0.1 (Local Session)",
      userAgent: "Cổng quản trị web",
      status: "SUCCESS",
      details: `Cập nhật quyền sang ${newRole}. Lý do: ${reason}`,
      timestamp: new Date().toISOString(),
    });
    return { success: true };
  },

  async createUser(payload: CreateUserPayload): Promise<UserAdminItem> {
    const newUser: UserAdminItem = {
      id: `usr-${Date.now()}`,
      email: payload.email,
      displayName: payload.displayName,
      phone: payload.phone || null,
      role: payload.role,
      status: "ACTIVE",
      lastLoginAt: null,
      createdAt: new Date().toISOString(),
      department: payload.role === "ADMIN" ? "Quản trị" : payload.role === "OWNER" ? "Chủ nhà" : payload.role === "TECHNICIAN" ? "Kỹ thuật" : "Cư dân",
      assignedPropertiesCount: 1,
    };
    MOCK_USERS.unshift(newUser);
    return newUser;
  },
};
