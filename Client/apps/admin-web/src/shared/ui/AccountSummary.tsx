import type { AccountStatus, Role } from "../../features/auth/domain/auth";

const roleLabels: Record<Role, string> = {
  OWNER: "Chủ trọ", RESIDENT: "Cư dân", ADMIN: "Quản trị viên", TECHNICIAN: "Kỹ thuật viên", PROVIDER: "Nhà cung cấp dịch vụ",
};
const statusLabels: Record<AccountStatus, string> = { ACTIVE: "Hoạt động", LOCKED: "Đã khóa", UNVERIFIED: "Chờ xác thực" };

interface Props {
  title: string;
  name: string;
  role: Role;
  email: string;
  status?: AccountStatus;
  note: string;
}

export function AccountSummary({ title, name, role, email, status, note }: Props) {
  return (
    <aside className="sl-account-card sl-account-summary">
      <h2>{title}</h2>
      <p className="sl-account-summary-name">{name}</p>
      <dl>
        <div><dt>Vai trò</dt><dd>{roleLabels[role]}</dd></div>
        {status && <div><dt>Trạng thái</dt><dd>{statusLabels[status]}</dd></div>}
        <div><dt>Email</dt><dd>{email}</dd></div>
      </dl>
      <p className="sl-account-note">{note}</p>
    </aside>
  );
}
