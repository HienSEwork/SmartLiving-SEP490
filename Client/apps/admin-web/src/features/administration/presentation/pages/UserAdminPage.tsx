import { useState, useEffect, useMemo } from "react";
import { useAuth } from "../../../auth";
import { userAdminApi } from "../../data/userAdminApi";
import type { UserAdminItem, SecurityAuditLog, UserRole, UserStatus, CreateUserPayload } from "../../domain/user-admin";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";

export function UserAdminPage() {
  const { getAccessToken, user: currentUser } = useAuth();
  const [activeTab, setActiveTab] = useState<"users" | "audit">("users");
  const [users, setUsers] = useState<UserAdminItem[]>([]);
  const [auditLogs, setAuditLogs] = useState<SecurityAuditLog[]>([]);
  const auditPage = usePagination(auditLogs, 10);
  const [loading, setLoading] = useState(true);

  // Filters
  const [searchQuery, setSearchQuery] = useState("");
  const [roleFilter, setRoleFilter] = useState<string>("ALL");
  const [statusFilter, setStatusFilter] = useState<string>("ALL");

  // Modals state
  const [isAddUserOpen, setIsAddUserOpen] = useState(false);
  const [selectedUserForRole, setSelectedUserForRole] = useState<UserAdminItem | null>(null);
  const [selectedUserForLock, setSelectedUserForLock] = useState<UserAdminItem | null>(null);

  // Form states
  const [newUserForm, setNewUserForm] = useState<CreateUserPayload>({
    email: "",
    displayName: "",
    phone: "",
    role: "RESIDENT",
    password: "",
  });

  const [newRoleSelection, setNewRoleSelection] = useState<UserRole>("RESIDENT");
  const [roleReason, setRoleReason] = useState("");
  const [lockReason, setLockReason] = useState("");
  const [toastMessage, setToastMessage] = useState<string | null>(null);

  const showToast = (msg: string) => {
    setToastMessage(msg);
    setTimeout(() => setToastMessage(null), 3500);
  };

  useEffect(() => {
    async function loadData() {
      setLoading(true);
      try {
        const token = await getAccessToken();
        const [fetchedUsers, fetchedLogs] = await Promise.all([
          userAdminApi.listUsers(token),
          userAdminApi.listAuditLogs(),
        ]);
        setUsers(fetchedUsers);
        setAuditLogs(fetchedLogs);
      } catch (err) {
        console.error("Failed to load admin data", err);
      } finally {
        setLoading(false);
      }
    }
    loadData();
  }, [getAccessToken]);

  // Filtered users
  const filteredUsers = useMemo(() => {
    return users.filter((u) => {
      const matchQuery =
        u.displayName.toLowerCase().includes(searchQuery.toLowerCase()) ||
        u.email.toLowerCase().includes(searchQuery.toLowerCase()) ||
        (u.phone && u.phone.includes(searchQuery));
      const matchRole = roleFilter === "ALL" || u.role === roleFilter;
      const matchStatus = statusFilter === "ALL" || u.status === statusFilter;
      return matchQuery && matchRole && matchStatus;
    });
  }, [users, searchQuery, roleFilter, statusFilter]);
  const userPage = usePagination(filteredUsers, 20);

  // KPI Calculations
  const stats = useMemo(() => {
    const total = users.length;
    const active = users.filter((u) => u.status === "ACTIVE").length;
    const locked = users.filter((u) => u.status === "LOCKED").length;
    const adminsAndOwners = users.filter((u) => u.role === "ADMIN" || u.role === "OWNER").length;
    const techniciansAndProviders = users.filter((u) => u.role === "TECHNICIAN" || u.role === "PROVIDER").length;
    return { total, active, locked, adminsAndOwners, techniciansAndProviders };
  }, [users]);

  // Handlers
  const handleCreateUser = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newUserForm.email || !newUserForm.displayName) return;
    const created = await userAdminApi.createUser(newUserForm);
    setUsers((prev) => [created, ...prev]);
    setIsAddUserOpen(false);
    setNewUserForm({ email: "", displayName: "", phone: "", role: "RESIDENT", password: "" });
    showToast(`Đã cấp tài khoản thành công cho ${created.displayName}`);
  };

  const handleUpdateRole = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedUserForRole || !roleReason) return;
    await userAdminApi.updateUserRole(selectedUserForRole.id, newRoleSelection, roleReason);
    setUsers((prev) =>
      prev.map((u) => (u.id === selectedUserForRole.id ? { ...u, role: newRoleSelection } : u))
    );
    setSelectedUserForRole(null);
    setRoleReason("");
    const updatedLogs = await userAdminApi.listAuditLogs();
    setAuditLogs(updatedLogs);
    showToast("Phân quyền người dùng thành công");
  };

  const handleToggleLock = async () => {
    if (!selectedUserForLock || !lockReason) return;
    const res = await userAdminApi.toggleLock(selectedUserForLock.id, selectedUserForLock.status, lockReason);
    setUsers((prev) =>
      prev.map((u) => (u.id === selectedUserForLock.id ? { ...u, status: res.newStatus } : u))
    );
    setSelectedUserForLock(null);
    setLockReason("");
    const updatedLogs = await userAdminApi.listAuditLogs();
    setAuditLogs(updatedLogs);
    showToast(res.newStatus === "LOCKED" ? "Đã khóa tài khoản thành công" : "Đã mở khóa tài khoản thành công");
  };

  const getRoleBadge = (role: UserRole) => {
    switch (role) {
      case "ADMIN":
        return <span className="inline-flex items-center gap-1 rounded-full bg-purple-100 px-2.5 py-0.5 text-xs font-bold text-purple-800">Quản trị viên (ADMIN)</span>;
      case "OWNER":
        return <span className="inline-flex items-center gap-1 rounded-full bg-emerald-100 px-2.5 py-0.5 text-xs font-bold text-emerald-800">Chủ nhà (OWNER)</span>;
      case "TECHNICIAN":
        return <span className="inline-flex items-center gap-1 rounded-full bg-blue-100 px-2.5 py-0.5 text-xs font-bold text-blue-800">Kỹ thuật viên (TECH)</span>;
      case "PROVIDER":
        return <span className="inline-flex items-center gap-1 rounded-full bg-amber-100 px-2.5 py-0.5 text-xs font-bold text-amber-800">Đối tác Dịch vụ</span>;
      default:
        return <span className="inline-flex items-center gap-1 rounded-full bg-slate-100 px-2.5 py-0.5 text-xs font-bold text-slate-700">Cư dân thuê (RESIDENT)</span>;
    }
  };

  const getStatusBadge = (status: UserStatus) => {
    if (status === "ACTIVE") {
      return (
        <span className="inline-flex items-center gap-1.5 rounded-full bg-emerald-50 px-2.5 py-0.5 text-xs font-bold text-emerald-700 border border-emerald-200">
          <span className="h-1.5 w-1.5 rounded-full bg-emerald-500 animate-pulse"></span>
          Đang hoạt động
        </span>
      );
    }
    if (status === "LOCKED") {
      return (
        <span className="inline-flex items-center gap-1.5 rounded-full bg-rose-50 px-2.5 py-0.5 text-xs font-bold text-rose-700 border border-rose-200">
          <span className="h-1.5 w-1.5 rounded-full bg-rose-500"></span>
          Đã bị khóa
        </span>
      );
    }
    return (
      <span className="inline-flex items-center gap-1.5 rounded-full bg-amber-50 px-2.5 py-0.5 text-xs font-bold text-amber-700 border border-amber-200">
        <span className="h-1.5 w-1.5 rounded-full bg-amber-500"></span>
        Chờ xác minh
      </span>
    );
  };

  return (
    <div className="space-y-6">
      {/* Toast notification */}
      {toastMessage && (
        <div className="fixed bottom-6 right-6 z-50 flex items-center gap-3 rounded-2xl bg-[#123B35] px-5 py-3.5 text-white shadow-2xl transition-all animate-bounce">
          <svg className="h-5 w-5 text-[#20B982]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 13l4 4L19 7" />
          </svg>
          <span className="text-sm font-semibold">{toastMessage}</span>
        </div>
      )}

      {/* Header */}
      <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div>
          <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-[#126B57]">
            <span>HỆ THỐNG QUẢN TRỊ TOÀN QUYỀN (FE-20)</span>
            <span>•</span>
            <span>SECURITY AUDIT & ACCESS CONTROL</span>
          </div>
          <h1 className="mt-1 text-2xl font-black text-[#102A43] sm:text-3xl">
            Quản trị Tài khoản & Phân quyền
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Quản lý tập trung tài khoản người dùng, phân quyền truy cập đa vai trò và giám sát nhật ký an ninh hệ thống.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <button
            onClick={() => setIsAddUserOpen(true)}
            className="flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-sm font-bold text-white shadow-sm transition-all hover:bg-[#15a26a] hover:shadow"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
            </svg>
            Tạo tài khoản mới
          </button>
        </div>
      </div>

      {/* KPI Cards */}
      <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-5">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm">
          <div className="text-xs font-bold uppercase text-[#60758A]">Tổng tài khoản</div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-[#102A43]">{stats.total}</span>
            <span className="text-xs font-medium text-emerald-600">Đã kích hoạt</span>
          </div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm">
          <div className="text-xs font-bold uppercase text-[#60758A]">Đang hoạt động</div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-emerald-600">{stats.active}</span>
            <span className="text-xs text-[#60758A]">người dùng</span>
          </div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm">
          <div className="text-xs font-bold uppercase text-[#60758A]">Tài khoản khóa</div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-rose-600">{stats.locked}</span>
            <span className="text-xs font-medium text-rose-500">Cần xử lý</span>
          </div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm">
          <div className="text-xs font-bold uppercase text-[#60758A]">Admin & Chủ nhà</div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-[#123B35]">{stats.adminsAndOwners}</span>
            <span className="text-xs text-[#60758A]">quản lý</span>
          </div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm">
          <div className="text-xs font-bold uppercase text-[#60758A]">Kỹ thuật & Đối tác</div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-blue-600">{stats.techniciansAndProviders}</span>
            <span className="text-xs text-[#60758A]">vận hành</span>
          </div>
        </div>
      </div>

      {/* Tab Switcher */}
      <div className="flex border-b border-[#E1E9E6]">
        <button
          onClick={() => setActiveTab("users")}
          className={`flex items-center gap-2 border-b-2 px-5 py-3 text-sm font-bold transition-all ${
            activeTab === "users"
              ? "border-[#18B878] text-[#126B57]"
              : "border-transparent text-[#60758A] hover:text-[#102A43]"
          }`}
        >
          <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0zm6 3a2 2 0 11-4 0 2 2 0 014 0zM7 10a2 2 0 11-4 0 2 2 0 014 0z" />
          </svg>
          Danh sách người dùng ({users.length})
        </button>
        <button
          onClick={() => setActiveTab("audit")}
          className={`flex items-center gap-2 border-b-2 px-5 py-3 text-sm font-bold transition-all ${
            activeTab === "audit"
              ? "border-[#18B878] text-[#126B57]"
              : "border-transparent text-[#60758A] hover:text-[#102A43]"
          }`}
        >
          <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
          </svg>
          Nhật ký Kiểm toán An ninh (Audit Logs)
        </button>
      </div>

      {activeTab === "users" ? (
        <div className="space-y-4">
          {/* Filters Bar */}
          <div className="flex flex-col gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm sm:flex-row sm:items-center sm:justify-between">
            <div className="relative flex-1">
              <svg
                className="absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400"
                fill="none"
                viewBox="0 0 24 24"
                stroke="currentColor"
              >
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
              </svg>
              <input
                type="text"
                placeholder="Tìm theo họ tên, email hoặc số điện thoại..."
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
                className="w-full rounded-xl border border-[#E1E9E6] py-2 pl-10 pr-4 text-sm text-[#102A43] placeholder-[#60758A] focus:border-[#18B878] focus:outline-none focus:ring-1 focus:ring-[#18B878]"
              />
            </div>

            <div className="flex items-center gap-3">
              <select
                value={roleFilter}
                onChange={(e) => setRoleFilter(e.target.value)}
                className="rounded-xl border border-[#E1E9E6] bg-white px-3 py-2 text-xs font-semibold text-[#102A43] focus:border-[#18B878] focus:outline-none"
              >
                <option value="ALL">Mọi vai trò</option>
                <option value="ADMIN">ADMIN (Quản trị)</option>
                <option value="OWNER">OWNER (Chủ nhà)</option>
                <option value="RESIDENT">RESIDENT (Cư dân)</option>
                <option value="TECHNICIAN">TECHNICIAN (Kỹ thuật)</option>
                <option value="PROVIDER">PROVIDER (Đối tác)</option>
              </select>

              <select
                value={statusFilter}
                onChange={(e) => setStatusFilter(e.target.value)}
                className="rounded-xl border border-[#E1E9E6] bg-white px-3 py-2 text-xs font-semibold text-[#102A43] focus:border-[#18B878] focus:outline-none"
              >
                <option value="ALL">Mọi trạng thái</option>
                <option value="ACTIVE">Đang hoạt động</option>
                <option value="LOCKED">Đã khóa</option>
              </select>
            </div>
          </div>

          {/* Table */}
          <div className="overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white shadow-sm">
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm text-[#102A43]">
                <thead className="border-b border-[#E1E9E6] bg-[#F8FAF9] text-xs font-bold uppercase tracking-wider text-[#60758A]">
                  <tr>
                    <th className="px-5 py-3.5">Người dùng</th>
                    <th className="px-5 py-3.5">Số điện thoại</th>
                    <th className="px-5 py-3.5">Vai trò</th>
                    <th className="px-5 py-3.5">Trạng thái</th>
                    <th className="px-5 py-3.5">Đăng nhập gần nhất</th>
                    <th className="px-5 py-3.5 text-right">Thao tác</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#E1E9E6]">
                  {loading ? (
                    <tr>
                      <td colSpan={6} className="py-12 text-center text-sm text-[#60758A]">
                        Đang tải danh sách người dùng...
                      </td>
                    </tr>
                  ) : filteredUsers.length === 0 ? (
                    <tr>
                      <td colSpan={6} className="py-12 text-center text-sm text-[#60758A]">
                        Không tìm thấy người dùng phù hợp với tiêu chí lọc.
                      </td>
                    </tr>
                  ) : (
                    userPage.items.map((u) => {
                      const isSelf = currentUser?.email === u.email;
                      return (
                        <tr key={u.id} className="transition-colors hover:bg-[#F8FAF9]">
                          <td className="px-5 py-3.5">
                            <div className="flex items-center gap-3">
                              <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-[#DDF5EA] font-bold text-[#126B57]">
                                {u.displayName.charAt(0)}
                              </div>
                              <div>
                                <div className="flex items-center gap-2">
                                  <span className="font-bold text-[#102A43]">{u.displayName}</span>
                                  {isSelf && (
                                    <span className="rounded bg-slate-200 px-1.5 py-0.2 text-[10px] font-bold text-slate-700">
                                      Bạn
                                    </span>
                                  )}
                                </div>
                                <div className="text-xs text-[#60758A]">{u.email}</div>
                              </div>
                            </div>
                          </td>
                          <td className="px-5 py-3.5 text-xs font-medium text-[#60758A]">
                            {u.phone || "—"}
                          </td>
                          <td className="px-5 py-3.5">{getRoleBadge(u.role)}</td>
                          <td className="px-5 py-3.5">{getStatusBadge(u.status)}</td>
                          <td className="px-5 py-3.5 text-xs text-[#60758A]">
                            {u.lastLoginAt
                              ? new Date(u.lastLoginAt).toLocaleString("vi-VN", {
                                  hour: "2-digit",
                                  minute: "2-digit",
                                  day: "2-digit",
                                  month: "2-digit",
                                })
                              : "Chưa đăng nhập"}
                          </td>
                          <td className="px-5 py-3.5 text-right">
                            <div className="flex items-center justify-end gap-2">
                              <button
                                disabled={isSelf}
                                onClick={() => {
                                  setSelectedUserForRole(u);
                                  setNewRoleSelection(u.role);
                                }}
                                className="rounded-lg border border-[#E1E9E6] px-2.5 py-1 text-xs font-semibold text-[#102A43] transition-colors hover:bg-slate-100 disabled:opacity-40"
                                title="Đổi quyền"
                              >
                                Đổi vai trò
                              </button>
                              <button
                                disabled={isSelf}
                                onClick={() => {
                                  setSelectedUserForLock(u);
                                  setLockReason("");
                                }}
                                className={`rounded-lg px-2.5 py-1 text-xs font-semibold transition-colors disabled:opacity-40 ${
                                  u.status === "ACTIVE"
                                    ? "border border-rose-200 text-rose-600 hover:bg-rose-50"
                                    : "border border-emerald-200 text-emerald-600 hover:bg-emerald-50"
                                }`}
                              >
                                {u.status === "ACTIVE" ? "Khóa" : "Mở khóa"}
                              </button>
                            </div>
                          </td>
                        </tr>
                      );
                    })
                  )}
                </tbody>
              </table>
            </div>
            <Pagination state={userPage} unit="người dùng" />
          </div>
        </div>
      ) : (
        /* Audit Log Tab */
        <div className="space-y-4">
          <div className="flex items-center justify-between rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm">
            <div className="flex items-center gap-3">
              <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-purple-100 text-purple-700">
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 16h-1v-4h-1m1-4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
                </svg>
              </div>
              <div>
                <h3 className="font-bold text-[#102A43]">Giám sát sự kiện & Truy vết an ninh thời gian thực</h3>
                <p className="text-xs text-[#60758A]">Mọi hành vi cấp quyền, khóa tài khoản, đăng nhập bất thường đều được ghi nhận bất biến.</p>
              </div>
            </div>
            <span className="rounded-full bg-emerald-100 px-3 py-1 text-xs font-bold text-emerald-800">
              Đang bảo vệ
            </span>
          </div>

          <div className="overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white shadow-sm">
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm text-[#102A43]">
                <thead className="border-b border-[#E1E9E6] bg-[#F8FAF9] text-xs font-bold uppercase tracking-wider text-[#60758A]">
                  <tr>
                    <th className="px-5 py-3.5">Thời gian</th>
                    <th className="px-5 py-3.5">Hành động</th>
                    <th className="px-5 py-3.5">Người thực hiện</th>
                    <th className="px-5 py-3.5">Chi tiết & Mục tiêu</th>
                    <th className="px-5 py-3.5">Địa chỉ IP / Thiết bị</th>
                    <th className="px-5 py-3.5">Kết quả</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#E1E9E6]">
                  {auditPage.items.map((log) => (
                    <tr key={log.id} className="transition-colors hover:bg-[#F8FAF9]">
                      <td className="px-5 py-3.5 text-xs text-[#60758A] whitespace-nowrap">
                        {new Date(log.timestamp).toLocaleString("vi-VN", {
                          hour: "2-digit",
                          minute: "2-digit",
                          second: "2-digit",
                          day: "2-digit",
                          month: "2-digit",
                          year: "numeric",
                        })}
                      </td>
                      <td className="px-5 py-3.5">
                        <span className="font-mono text-xs font-bold text-[#123B35] bg-slate-100 px-2 py-0.5 rounded">
                          {log.action}
                        </span>
                      </td>
                      <td className="px-5 py-3.5">
                        <span className="text-xs font-semibold text-[#102A43]">{log.userEmail}</span>
                      </td>
                      <td className="px-5 py-3.5">
                        <div className="text-xs font-medium text-[#102A43]">{log.details}</div>
                        {log.targetResource && (
                          <div className="text-[11px] text-[#60758A] font-mono">{log.targetResource}</div>
                        )}
                      </td>
                      <td className="px-5 py-3.5">
                        <div className="text-xs text-[#102A43]">{log.ipAddress}</div>
                        <div className="text-[11px] text-[#60758A] truncate max-w-xs">{log.userAgent}</div>
                      </td>
                      <td className="px-5 py-3.5">
                        {log.status === "SUCCESS" && (
                          <span className="inline-flex rounded-full bg-emerald-100 px-2 py-0.5 text-[11px] font-bold text-emerald-800">
                            Thành công
                          </span>
                        )}
                        {log.status === "WARNING" && (
                          <span className="inline-flex rounded-full bg-amber-100 px-2 py-0.5 text-[11px] font-bold text-amber-800">
                            Cảnh báo
                          </span>
                        )}
                        {log.status === "FAILED" && (
                          <span className="inline-flex rounded-full bg-rose-100 px-2 py-0.5 text-[11px] font-bold text-rose-800">
                            Thất bại
                          </span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination state={auditPage} unit="bản ghi" />
          </div>
        </div>
      )}

      {/* MODAL 1: Create New User */}
      {isAddUserOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-lg rounded-3xl bg-white p-6 shadow-2xl">
            <div className="flex items-center justify-between border-b border-[#E1E9E6] pb-4">
              <h3 className="text-lg font-black text-[#102A43]">Cấp mới tài khoản người dùng</h3>
              <button
                onClick={() => setIsAddUserOpen(false)}
                className="rounded-full p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <form onSubmit={handleCreateUser} className="mt-4 space-y-4">
              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Họ và tên đầy đủ *</label>
                <input
                  type="text"
                  required
                  value={newUserForm.displayName}
                  onChange={(e) => setNewUserForm({ ...newUserForm, displayName: e.target.value })}
                  placeholder="Ví dụ: Hoàng Văn Nam"
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Địa chỉ Email *</label>
                <input
                  type="email"
                  required
                  value={newUserForm.email}
                  onChange={(e) => setNewUserForm({ ...newUserForm, email: e.target.value })}
                  placeholder="name@smartliving.local"
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold uppercase text-[#60758A]">Số điện thoại</label>
                  <input
                    type="tel"
                    value={newUserForm.phone || ""}
                    onChange={(e) => setNewUserForm({ ...newUserForm, phone: e.target.value })}
                    placeholder="0912345678"
                    className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase text-[#60758A]">Vai trò khởi tạo *</label>
                  <select
                    value={newUserForm.role}
                    onChange={(e) => setNewUserForm({ ...newUserForm, role: e.target.value as UserRole })}
                    className="mt-1 w-full rounded-xl border border-[#E1E9E6] bg-white px-3 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  >
                    <option value="RESIDENT">Cư dân thuê (RESIDENT)</option>
                    <option value="OWNER">Chủ sở hữu (OWNER)</option>
                    <option value="TECHNICIAN">Kỹ thuật viên (TECHNICIAN)</option>
                    <option value="PROVIDER">Đối tác cung ứng (PROVIDER)</option>
                    <option value="ADMIN">Quản trị viên (ADMIN)</option>
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Mật khẩu ban đầu</label>
                <input
                  type="password"
                  value={newUserForm.password || ""}
                  onChange={(e) => setNewUserForm({ ...newUserForm, password: e.target.value })}
                  placeholder="Để trống sẽ tạo mật khẩu ngẫu nhiên gửi qua email"
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="mt-6 flex justify-end gap-3 border-t border-[#E1E9E6] pt-4">
                <button
                  type="button"
                  onClick={() => setIsAddUserOpen(false)}
                  className="rounded-xl border border-[#E1E9E6] px-4 py-2 text-sm font-semibold text-[#102A43] hover:bg-slate-50"
                >
                  Hủy bỏ
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2 text-sm font-bold text-white shadow transition-colors hover:bg-[#15a26a]"
                >
                  Xác nhận cấp tài khoản
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL 2: Change Role Modal */}
      {selectedUserForRole && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-3xl bg-white p-6 shadow-2xl">
            <div className="flex items-center justify-between border-b border-[#E1E9E6] pb-4">
              <h3 className="text-lg font-black text-[#102A43]">Phân quyền người dùng</h3>
              <button
                onClick={() => setSelectedUserForRole(null)}
                className="rounded-full p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <form onSubmit={handleUpdateRole} className="mt-4 space-y-4">
              <div>
                <span className="text-xs font-bold uppercase text-[#60758A]">Đối tượng:</span>
                <div className="mt-1 font-bold text-[#102A43]">{selectedUserForRole.displayName}</div>
                <div className="text-xs text-[#60758A]">{selectedUserForRole.email}</div>
              </div>

              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Chọn vai trò mới *</label>
                <select
                  value={newRoleSelection}
                  onChange={(e) => setNewRoleSelection(e.target.value as UserRole)}
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] bg-white px-3.5 py-2.5 text-sm font-semibold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                >
                  <option value="ADMIN">ADMIN - Toàn quyền quản trị</option>
                  <option value="OWNER">OWNER - Chủ nhà quản lý bất động sản</option>
                  <option value="RESIDENT">RESIDENT - Cư dân thuê phòng</option>
                  <option value="TECHNICIAN">TECHNICIAN - Kỹ thuật viên bảo trì</option>
                  <option value="PROVIDER">PROVIDER - Đối tác dịch vụ địa phương</option>
                </select>
              </div>

              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Lý do thay đổi phân quyền (Audit Note) *</label>
                <textarea
                  required
                  rows={3}
                  value={roleReason}
                  onChange={(e) => setRoleReason(e.target.value)}
                  placeholder="Ghi rõ quyết định hoặc căn cứ phân quyền..."
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] p-3 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="mt-6 flex justify-end gap-3 border-t border-[#E1E9E6] pt-4">
                <button
                  type="button"
                  onClick={() => setSelectedUserForRole(null)}
                  className="rounded-xl border border-[#E1E9E6] px-4 py-2 text-sm font-semibold text-[#102A43] hover:bg-slate-50"
                >
                  Đóng
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#126B57] px-5 py-2 text-sm font-bold text-white shadow transition-colors hover:bg-[#123B35]"
                >
                  Lưu phân quyền
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL 3: Lock / Unlock Modal */}
      {selectedUserForLock && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-3xl bg-white p-6 shadow-2xl">
            <div className="flex items-center gap-3 border-b border-[#E1E9E6] pb-4">
              <div
                className={`flex h-10 w-10 items-center justify-center rounded-2xl ${
                  selectedUserForLock.status === "ACTIVE" ? "bg-rose-100 text-rose-600" : "bg-emerald-100 text-emerald-600"
                }`}
              >
                <svg className="h-6 w-6" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z"
                  />
                </svg>
              </div>
              <div>
                <h3 className="text-lg font-black text-[#102A43]">
                  {selectedUserForLock.status === "ACTIVE" ? "Xác nhận khóa tài khoản" : "Mở khóa tài khoản"}
                </h3>
                <p className="text-xs text-[#60758A]">{selectedUserForLock.email}</p>
              </div>
            </div>

            <div className="mt-4 space-y-3">
              <p className="text-sm text-[#102A43]">
                {selectedUserForLock.status === "ACTIVE"
                  ? "Khóa tài khoản sẽ ngay lập tức thu hồi mọi phiên đăng nhập và ngăn người dùng truy cập vào hệ thống."
                  : "Mở khóa sẽ khôi phục quyền đăng nhập và các thao tác trong phạm vi vai trò của người dùng."}
              </p>

              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Lý do thực hiện *</label>
                <textarea
                  required
                  rows={2}
                  value={lockReason}
                  onChange={(e) => setLockReason(e.target.value)}
                  placeholder="Nhập lý do lưu nhật ký an ninh..."
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] p-3 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="mt-6 flex justify-end gap-3 border-t border-[#E1E9E6] pt-4">
                <button
                  type="button"
                  onClick={() => setSelectedUserForLock(null)}
                  className="rounded-xl border border-[#E1E9E6] px-4 py-2 text-sm font-semibold text-[#102A43] hover:bg-slate-50"
                >
                  Hủy
                </button>
                <button
                  type="button"
                  disabled={!lockReason.trim()}
                  onClick={handleToggleLock}
                  className={`rounded-xl px-5 py-2 text-sm font-bold text-white shadow transition-colors disabled:opacity-50 ${
                    selectedUserForLock.status === "ACTIVE"
                      ? "bg-rose-600 hover:bg-rose-700"
                      : "bg-[#18B878] hover:bg-[#15a26a]"
                  }`}
                >
                  {selectedUserForLock.status === "ACTIVE" ? "Khóa tài khoản ngay" : "Mở khóa tài khoản"}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
