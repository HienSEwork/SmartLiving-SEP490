import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { useAuth } from "./AuthProvider";
import { Modal } from "./components";
import { t } from "../../../shared/i18n/language";

/** Logout with DLG-03 Logout Confirmation Popup (UC-03). */
export function LogoutButton({ className = "" }: { className?: string }) {
  const { logout } = useAuth();
  const navigate = useNavigate();
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);

  return (
    <>
      <button type="button" onClick={() => setOpen(true)} className={className}>
        {t("Đăng xuất")}
      </button>
      {open && (
        <Modal title={t("Đăng xuất")} onClose={() => setOpen(false)}>
          <p className="text-sm text-slate-600">{t("Bạn có chắc muốn đăng xuất?")}</p>
          <div className="mt-6 flex justify-end gap-2">
            <button type="button" onClick={() => setOpen(false)}
              className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50">
              {t("Huỷ")}
            </button>
            <button
              type="button"
              disabled={busy}
              onClick={async () => {
                setBusy(true);
                await logout();
                navigate("/login", { replace: true, state: { flash: t("Bạn đã đăng xuất.") } });
              }}
              className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-60"
            >
              {t("Đăng xuất")}
            </button>
          </div>
        </Modal>
      )}
    </>
  );
}
