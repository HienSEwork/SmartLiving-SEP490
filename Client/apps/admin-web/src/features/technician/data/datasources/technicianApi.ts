import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { TechnicianItem } from "../../domain/entities/technician";

const FALLBACK_TECHNICIANS: TechnicianItem[] = [
  {
    id: "tech-01",
    fullName: "Trần Văn Bình",
    phone: "0905 888 111",
    email: "binh.tran@smartliving.tech",
    specialty: "HVAC",
    specialtyLabel: "Điều hòa, Máy lạnh & Hệ thống thông gió",
    rating: 4.95,
    jobsCompleted: 142,
    availability: "AVAILABLE",
    avatarUrl: "https://images.unsplash.com/photo-1560250097-0b93528c311a?auto=format&fit=crop&w=160&q=80",
    status: "ACTIVE",
  },
  {
    id: "tech-02",
    fullName: "Nguyễn Hữu Dũng",
    phone: "0905 888 222",
    email: "dung.nguyen@smartliving.tech",
    specialty: "PLUMBING",
    specialtyLabel: "Hệ thống Nước, Vòi sen, Bơm tăng áp",
    rating: 4.88,
    jobsCompleted: 189,
    availability: "ON_DUTY",
    avatarUrl: "https://images.unsplash.com/photo-1519085360753-af0119f7cbe7?auto=format&fit=crop&w=160&q=80",
    status: "ACTIVE",
  },
  {
    id: "tech-03",
    fullName: "Phạm Quốc Huy",
    phone: "0905 888 333",
    email: "huy.pham@smartliving.tech",
    specialty: "SMART_LOCK",
    specialtyLabel: "Smart Lock, Thẻ từ & IoT Camera",
    rating: 5.0,
    jobsCompleted: 98,
    availability: "AVAILABLE",
    avatarUrl: "https://images.unsplash.com/photo-1506794778202-cad84cf45f1d?auto=format&fit=crop&w=160&q=80",
    status: "ACTIVE",
  },
  {
    id: "tech-04",
    fullName: "Đỗ Minh Khang",
    phone: "0905 888 444",
    email: "khang.do@smartliving.tech",
    specialty: "ELECTRICAL",
    specialtyLabel: "Hệ thống Điện, Aptomat & Đèn LED",
    rating: 4.91,
    jobsCompleted: 215,
    availability: "AVAILABLE",
    avatarUrl: "https://images.unsplash.com/photo-1472099645785-5658abf4ff4e?auto=format&fit=crop&w=160&q=80",
    status: "ACTIVE",
  },
];

export async function fetchTechnicians(): Promise<TechnicianItem[]> {
  try {
    const res = await fetch(`${GATEWAY_API_URL}/technicians`, { credentials: "omit" });
    if (!res.ok) throw new Error(`Gateway returned HTTP ${res.status}`);
    const data = await res.json();
    if (Array.isArray(data?.data) && data.data.length > 0) {
      return data.data.map((t: any) => ({
        id: t.id,
        fullName: t.fullName,
        phone: t.phone || "0900000000",
        specialty: (t.specialty?.toUpperCase() as any) || "GENERAL",
        specialtyLabel: t.specialty || "Kỹ thuật tổng hợp",
        rating: Number(t.rating) || 4.9,
        jobsCompleted: 50,
        availability: (t.availability?.toUpperCase() as any) || "AVAILABLE",
        avatarUrl: "https://images.unsplash.com/photo-1560250097-0b93528c311a?auto=format&fit=crop&w=160&q=80",
        status: (t.status?.toUpperCase() as any) || "ACTIVE",
      }));
    }
    return FALLBACK_TECHNICIANS;
  } catch {
    return FALLBACK_TECHNICIANS;
  }
}
