import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { UserProfile } from "../../domain/entities/profile";

const FALLBACK_PROFILE: UserProfile = {
  id: "20000000-0000-0000-0000-000000000001",
  email: "admin@smartliving.local",
  displayName: "Quản trị viên SmartLiving",
  phone: "0900 000 001",
  role: "ADMIN",
  status: "ACTIVE",
  avatarUrl: "https://images.unsplash.com/photo-1535713875002-d1d0cf377fde?auto=format&fit=crop&w=160&q=80",
  identityNo: "048099009999",
  identityIssuedDate: "2021-05-15",
  identityIssuedPlace: "Cục Cảnh sát QLHC về TTXH",
  address: "128 Võ Nguyên Giáp, Phường Phước Mỹ, Quận Sơn Trà, TP. Đà Nẵng",
  bio: "Quản lý điều hành chuỗi căn hộ mini-house sinh thái thông minh SmartLiving.",
};

export async function fetchProfile(): Promise<UserProfile> {
  try {
    const res = await fetch(`${GATEWAY_API_URL}/profile`, { credentials: "omit" });
    if (!res.ok) throw new Error(`Gateway returned HTTP ${res.status}`);
    const data = await res.json();
    if (data?.data) {
      return {
        id: data.data.id,
        email: data.data.email,
        displayName: data.data.displayName,
        phone: data.data.phone || "0900 000 001",
        role: data.data.role || "ADMIN",
        status: "ACTIVE",
        avatarUrl: data.data.avatarUrl || FALLBACK_PROFILE.avatarUrl,
        identityNo: "048099009999",
        identityIssuedDate: "2021-05-15",
        identityIssuedPlace: "Cục Cảnh sát QLHC về TTXH",
        address: "Đà Nẵng, Việt Nam",
      };
    }
    return FALLBACK_PROFILE;
  } catch {
    return FALLBACK_PROFILE;
  }
}
