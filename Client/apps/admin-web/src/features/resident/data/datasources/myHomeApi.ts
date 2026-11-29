import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { MyDue, MyHome, MyUtilities } from "../../domain/entities/myHome";
import { t } from "../../../../shared/i18n/language";

// Resident portal: everything here is the signed-in resident's own data (`/me/...`).

const OFFLINE = t("Không thể kết nối máy chủ SmartLiving. Vui lòng thử lại sau."); // MSG15

async function request<T>(path: string, token: string): Promise<T> {
  let res: Response;
  try {
    res = await fetch(`${GATEWAY_API_URL}${path}`, { headers: { Accept: "application/json", Authorization: `Bearer ${token}` } });
  } catch {
    throw new Error(OFFLINE);
  }
  const envelope = await res.json().catch(() => null);
  if (!res.ok || !envelope?.success) throw new Error(envelope?.message ?? OFFLINE);
  return envelope.data as T;
}

export const myHomeApi = {
  home: (token: string) => request<MyHome>("/me/home", token),
  dues: (token: string) => request<MyDue[]>("/me/dues", token),
  utilities: (token: string) => request<MyUtilities>("/me/utilities", token),
};
