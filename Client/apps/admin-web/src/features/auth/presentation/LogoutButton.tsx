import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { useAuth } from "./AuthProvider";
import { Modal } from "./components";

/** Logout with DLG-03 Logout Confirmation Popup (UC-03). */
export function LogoutButton({ className = "" }: { className?: string }) {
  const { logout } = useAuth();
  const navigate = useNavigate();
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);

  return (
    <>
      <button type="button" onClick={() => setOpen(true)} className={className}>
        Log out
      </button>
      {open && (
        <Modal title="Log out" onClose={() => setOpen(false)}>
          <p className="text-sm text-slate-600">Are you sure you want to log out?</p>
          <div className="mt-6 flex justify-end gap-2">
            <button type="button" onClick={() => setOpen(false)}
              className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50">
              Cancel
            </button>
            <button
              type="button"
              disabled={busy}
              onClick={async () => {
                setBusy(true);
                await logout();
                navigate("/login", { replace: true, state: { flash: "You have been logged out." } });
              }}
              className="rounded-lg bg-forest-900 px-4 py-2 text-sm font-semibold text-white hover:bg-forest-700 disabled:opacity-60"
            >
              Log out
            </button>
          </div>
        </Modal>
      )}
    </>
  );
}
