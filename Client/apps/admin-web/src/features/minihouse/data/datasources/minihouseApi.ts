import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { MiniHouse, PropertyListingItem } from "../../domain/entities/minihouse";
import { t } from "../../../../shared/i18n/language";

// Showcase listings for the public catalogue until FE-04 rooms are published with photos and prices. Real
// Mini-Houses from the API replace the name and address of these templates (see fetchPropertyListings).
const FALLBACK_LISTINGS: PropertyListingItem[] = [
  {
    id: "p1",
    type: "Apartment",
    title: t("Căn hộ mini Quận 7"),
    miniHouseName: t("Nhà trọ Bình Minh Quận 7"),
    address: t("12 Nguyễn Thị Thập, Tân Phú"),
    district: t("Quận 7"),
    city: "TP.HCM",
    beds: 1,
    baths: 1,
    area: 25,
    price: 4_500_000,
    deposit: 4_500_000,
    image: "/assets/properties/cozy-room-balcony.jpg",
    gallery: ["/assets/properties/cozy-room-balcony.jpg", "/assets/properties/bright-room-campus.jpg", "/assets/properties/modern-mini-house.jpg"],
    status: "AVAILABLE",
    featured: true,
    rating: 4.8,
    reviewsCount: 32,
    amenities: ["Wifi", t("Máy lạnh"), t("Nội thất"), t("Thang máy"), t("Tủ lạnh"), "An ninh 24/7"],
    description:
      t("Căn hộ mini mới xây, đầy đủ nội thất, ban công thoáng mát. Gần Lotte Mart và Đại học Tôn Đức Thắng, di chuyển thuận tiện sang Quận 1. Khu vực an ninh, có bảo vệ và camera 24/7."),
    host: { name: t("Công ty TNHH Nhà Tốt"), verified: true, rating: 4.8, reviewsCount: 126 },
  },
  {
    id: "p2",
    type: "Mini-house",
    title: t("Nhà trọ gần ĐH Bách Khoa"),
    miniHouseName: t("Nhà trọ Bách Khoa"),
    address: t("268 Lý Thường Kiệt, Phường 14"),
    district: t("Quận 10"),
    city: "TP.HCM",
    beds: 1,
    baths: 1,
    area: 20,
    price: 3_500_000,
    deposit: 3_500_000,
    image: "/assets/properties/bright-room-campus.jpg",
    gallery: ["/assets/properties/bright-room-campus.jpg", "/assets/properties/cozy-room-balcony.jpg"],
    status: "AVAILABLE",
    featured: true,
    rating: 4.6,
    reviewsCount: 18,
    amenities: ["Wifi", t("Máy lạnh"), "An ninh 24/7", t("Chỗ để xe")],
    description:
      t("Phòng trọ sạch sẽ cho sinh viên, cách Đại học Bách Khoa 3 phút đi bộ. Giờ giấc tự do, có khu giặt phơi riêng và chỗ để xe trong nhà."),
    host: { name: t("Chị Nguyễn Thu Hà"), verified: true, rating: 4.7, reviewsCount: 41 },
  },
  {
    id: "p3",
    type: "Apartment",
    title: t("Căn hộ dịch vụ cao cấp"),
    miniHouseName: t("Nhà trọ An Cư"),
    address: t("45 Phan Xích Long, Phường 2"),
    district: t("Phú Nhuận"),
    city: "TP.HCM",
    beds: 1,
    baths: 1,
    area: 45,
    price: 7_000_000,
    deposit: 14_000_000,
    image: "/assets/properties/modern-mini-house.jpg",
    gallery: ["/assets/properties/modern-mini-house.jpg", "/assets/properties/garden-mini-house.jpg", "/assets/editorial-villa.jpg"],
    status: "AVAILABLE",
    featured: true,
    rating: 4.9,
    reviewsCount: 41,
    amenities: ["Wifi", t("Máy lạnh"), t("Thang máy"), t("Nội thất"), t("Máy giặt")],
    description:
      t("Căn hộ dịch vụ phong cách hiện đại, dọn phòng hằng tuần, có lễ tân và thang máy. Phù hợp cho người đi làm và chuyên gia nước ngoài."),
    host: { name: t("Công ty TNHH Nhà Tốt"), verified: true, rating: 4.8, reviewsCount: 126 },
  },
  {
    id: "p4",
    type: "Room",
    title: t("Phòng trọ full nội thất"),
    miniHouseName: t("Nhà trọ Bình Thạnh"),
    address: t("120 Xô Viết Nghệ Tĩnh, Phường 21"),
    district: t("Bình Thạnh"),
    city: "TP.HCM",
    beds: 1,
    baths: 1,
    area: 22,
    price: 3_800_000,
    deposit: 3_800_000,
    image: "/assets/properties/garden-mini-house.jpg",
    gallery: ["/assets/properties/garden-mini-house.jpg", "/assets/properties/cozy-room-balcony.jpg"],
    status: "AVAILABLE",
    featured: true,
    rating: 4.7,
    reviewsCount: 26,
    amenities: ["Wifi", t("Máy lạnh"), t("Nội thất"), t("Bếp nấu")],
    description:
      t("Phòng có gác, đầy đủ giường, tủ, bàn làm việc và bếp riêng. Gần chợ Thị Nghè, nhiều tuyến xe buýt đi trung tâm."),
    host: { name: t("Anh Trần Minh Quân"), verified: false, rating: 4.5, reviewsCount: 12 },
  },
  {
    id: "p5",
    type: "Room",
    title: t("Phòng trọ sinh viên Ninh Kiều"),
    miniHouseName: t("Nhà trọ Cần Thơ"),
    address: t("56 Nguyễn Văn Cừ, An Khánh"),
    district: t("Ninh Kiều"),
    city: t("Cần Thơ"),
    beds: 1,
    baths: 1,
    area: 18,
    price: 2_200_000,
    deposit: 2_200_000,
    image: "/assets/properties/bright-room-campus.jpg",
    gallery: ["/assets/properties/bright-room-campus.jpg"],
    status: "AVAILABLE",
    rating: 4.5,
    reviewsCount: 15,
    amenities: ["Wifi", t("Chỗ để xe"), "An ninh 24/7"],
    description: t("Phòng trọ giá tốt gần Đại học FPT và Đại học Cần Thơ, điện nước giá nhà nước, có camera an ninh."),
    host: { name: t("Cô Lê Thị Mai"), verified: true, rating: 4.6, reviewsCount: 23 },
  },
  {
    id: "p6",
    type: "Apartment",
    title: t("Căn hộ studio Long Xuyên"),
    miniHouseName: t("Nhà trọ Trần Hưng Đạo"),
    address: t("210 Trần Hưng Đạo, Mỹ Bình"),
    district: t("TP. Long Xuyên"),
    city: "An Giang",
    beds: 1,
    baths: 1,
    area: 35,
    price: 5_200_000,
    deposit: 5_200_000,
    image: "/assets/editorial-villa.jpg",
    gallery: ["/assets/editorial-villa.jpg", "/assets/properties/modern-mini-house.jpg"],
    status: "AVAILABLE",
    rating: 4.8,
    reviewsCount: 20,
    amenities: ["Wifi", t("Máy lạnh"), t("Nội thất"), t("Thang máy"), t("Máy giặt")],
    description: t("Studio nhìn ra sông Hậu, nội thất mới, cách Đại học An Giang 5 phút. Có thang máy và phòng giặt chung."),
    host: { name: t("Công ty TNHH Nhà Tốt"), verified: true, rating: 4.8, reviewsCount: 126 },
  },
];

// Cover photos of a Mini-House: sharp building exteriors only (room photos belong to rooms), without baked-in text.
// Five photos so neighbouring cards in a four-column grid rarely repeat.
const HOUSE_IMAGES = [
  "/assets/editorial-villa.jpg",
  "/assets/houses/green-tower.jpg",
  "/assets/lifestyle-garden.jpg",
  "/assets/houses/city-towers.jpg",
  "/assets/houses/city-blocks.jpg",
];

export async function fetchPropertyListings(): Promise<PropertyListingItem[]> {
  try {
    const res = await fetch(`${GATEWAY_API_URL}/minihouses`);
    if (res.ok) {
      const envelope = await res.json();
      if (envelope.success && Array.isArray(envelope.data) && envelope.data.length > 0) {
        // Map backend MiniHouses into PropertyListingItems if available
        return envelope.data.map((item: any, idx: number) => {
          const fallback = FALLBACK_LISTINGS[idx % FALLBACK_LISTINGS.length];
          return {
            ...fallback,
            id: item.id || fallback.id,
            miniHouseName: item.name || fallback.miniHouseName,
            address: item.address || fallback.address,
            city: item.city || fallback.city,
            district: item.district || fallback.district,
            description: item.description || fallback.description,
          };
        });
      }
    }
  } catch {
    // Graceful fallback to rich listings
  }
  return FALLBACK_LISTINGS;
}

export async function fetchPropertyById(id: string): Promise<PropertyListingItem | undefined> {
  return (await fetchPropertyListings()).find((p) => p.id === id);
}

export interface MiniHouseFilters {
  ownerId?: string;
  city?: string;
  district?: string;
  search?: string;
  status?: string;
  myHouses?: boolean;
}

export interface CreateMiniHousePayload {
  name: string;
  address: string;
  ward?: string;
  district?: string;
  city?: string;
  latitude?: number;
  longitude?: number;
  description?: string;
}

export interface UpdateMiniHousePayload {
  name: string;
  address: string;
  ward?: string;
  district?: string;
  city?: string;
  latitude?: number;
  longitude?: number;
  description?: string;
}

export async function fetchMiniHouses(
  filters?: MiniHouseFilters,
  accessToken?: string
): Promise<MiniHouse[]> {
  const params = new URLSearchParams();
  if (filters?.ownerId) params.append("ownerId", filters.ownerId);
  if (filters?.city && filters.city !== "all") params.append("city", filters.city);
  if (filters?.district) params.append("district", filters.district);
  if (filters?.search) params.append("search", filters.search);
  if (filters?.status && filters.status !== "all") params.append("status", filters.status);
  if (filters?.myHouses) params.append("myHouses", "true");

  const qs = params.toString() ? `?${params.toString()}` : "";
  const headers: Record<string, string> = {
    Accept: "application/json",
  };
  if (accessToken) {
    headers.Authorization = `Bearer ${accessToken}`;
  }

  const res = await fetch(`${GATEWAY_API_URL}/minihouses${qs}`, { headers });
  const envelope = await res.json();
  if (!res.ok || !envelope.success || !Array.isArray(envelope.data)) {
    throw new Error(envelope.message || t("Không thể tải danh sách toà nhà."));
  }
  // Only the cover photo is cosmetic; every other field is what the API returned.
  return envelope.data.map((item: MiniHouse, idx: number) => ({
    ...item,
    roomCount: item.roomCount ?? 0,
    occupiedRooms: item.occupiedRooms ?? 0,
    image: HOUSE_IMAGES[idx % HOUSE_IMAGES.length],
  }));
}

export async function getMiniHouseById(id: string, accessToken?: string): Promise<MiniHouse> {
  const headers: Record<string, string> = { Accept: "application/json" };
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`;

  const res = await fetch(`${GATEWAY_API_URL}/minihouses/${id}`, { headers });
  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope.message || t("Không thể tải thông tin nhà trọ."));
  }
  return envelope.data;
}

export async function createMiniHouse(
  payload: CreateMiniHousePayload,
  accessToken: string
): Promise<MiniHouse> {
  const res = await fetch(`${GATEWAY_API_URL}/minihouses`, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${accessToken}`,
    },
    body: JSON.stringify(payload),
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope.message || t("Không thể tạo nhà trọ."));
  }
  return envelope.data;
}

export async function updateMiniHouse(
  id: string,
  payload: UpdateMiniHousePayload,
  accessToken: string
): Promise<MiniHouse> {
  const res = await fetch(`${GATEWAY_API_URL}/minihouses/${id}`, {
    method: "PUT",
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${accessToken}`,
    },
    body: JSON.stringify(payload),
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope.message || t("Không thể cập nhật nhà trọ."));
  }
  return envelope.data;
}

export async function deleteMiniHouse(id: string, accessToken: string): Promise<string> {
  const res = await fetch(`${GATEWAY_API_URL}/minihouses/${id}`, {
    method: "DELETE",
    headers: {
      Authorization: `Bearer ${accessToken}`,
    },
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope.message || t("Không thể ngừng hoạt động nhà trọ."));
  }
  return envelope.data;
}

export interface MiniHouseDocumentItem {
  id: string;
  miniHouseId: string;
  kind: "Ownership" | "BusinessLicense" | "FireSafety" | "Other" | string;
  fileUrl: string;
  uploadedBy: string;
  uploadedAt: string;
}

/** True when the document is a link the owner typed; uploaded files are private storage keys, not URLs. */
export function isLinkedDocument(doc: MiniHouseDocumentItem): boolean {
  return /^https?:\/\//i.test(doc.fileUrl);
}

/**
 * Downloads an uploaded (private) verification file with the access token and returns a temporary object URL to
 * open it; the caller revokes it. The storage key itself is not a URL the browser can open (BR-08: private files).
 */
export async function openMiniHouseDocumentFile(miniHouseId: string, documentId: string, accessToken: string): Promise<string> {
  const res = await fetch(`${GATEWAY_API_URL}/minihouses/${miniHouseId}/documents/${documentId}/file`, {
    headers: { Authorization: `Bearer ${accessToken}` },
  });
  if (!res.ok) {
    const envelope = await res.json().catch(() => null);
    throw new Error(envelope?.message || t("Không mở được tài liệu."));
  }
  return URL.createObjectURL(await res.blob());
}

export async function fetchMiniHouseDocuments(
  miniHouseId: string,
  accessToken: string
): Promise<MiniHouseDocumentItem[]> {
  const res = await fetch(`${GATEWAY_API_URL}/minihouses/${miniHouseId}/documents`, {
    headers: {
      Accept: "application/json",
      Authorization: `Bearer ${accessToken}`,
    },
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope.message || t("Không thể tải hồ sơ pháp lý."));
  }
  return envelope.data;
}

export async function uploadMiniHouseDocument(
  miniHouseId: string,
  kind: string,
  fileOrUrl: File | string,
  accessToken: string
): Promise<MiniHouseDocumentItem> {
  let res: Response;

  if (typeof fileOrUrl === "string") {
    res = await fetch(`${GATEWAY_API_URL}/minihouses/${miniHouseId}/documents/json`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${accessToken}`,
      },
      body: JSON.stringify({ kind, fileUrl: fileOrUrl }),
    });
  } else {
    const formData = new FormData();
    formData.append("kind", kind);
    formData.append("file", fileOrUrl);

    res = await fetch(`${GATEWAY_API_URL}/minihouses/${miniHouseId}/documents`, {
      method: "POST",
      headers: {
        Authorization: `Bearer ${accessToken}`,
      },
      body: formData,
    });
  }

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope.message || t("Không thể tải lên tài liệu."));
  }
  return envelope.data;
}

export async function deleteMiniHouseDocument(
  miniHouseId: string,
  documentId: string,
  accessToken: string
): Promise<void> {
  const res = await fetch(`${GATEWAY_API_URL}/minihouses/${miniHouseId}/documents/${documentId}`, {
    method: "DELETE",
    headers: {
      Authorization: `Bearer ${accessToken}`,
    },
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope.message || t("Không thể xoá tài liệu."));
  }
}

export async function submitMiniHouseForVerification(
  miniHouseId: string,
  accessToken: string
): Promise<MiniHouse> {
  const res = await fetch(`${GATEWAY_API_URL}/minihouses/${miniHouseId}/submit-verification`, {
    method: "POST",
    headers: {
      Accept: "application/json",
      Authorization: `Bearer ${accessToken}`,
    },
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope.message || t("Không thể gửi duyệt nhà trọ."));
  }
  return envelope.data;
}



/** Administrator decision on a Mini-House waiting for verification; a reason is required when rejecting. */
export async function reviewMiniHouse(
  miniHouseId: string,
  approved: boolean,
  reason: string | undefined,
  accessToken: string
): Promise<MiniHouse> {
  const res = await fetch(`${GATEWAY_API_URL}/minihouses/${miniHouseId}/review`, {
    method: "POST",
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
      Authorization: `Bearer ${accessToken}`,
    },
    body: JSON.stringify({ approved, reason: reason?.trim() || null }),
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope.message || t("Không thể xét duyệt nhà trọ."));
  }
  return envelope.data;
}

/** Brings a deactivated Mini-House back into operation. */
export async function activateMiniHouse(miniHouseId: string, accessToken: string): Promise<MiniHouse> {
  const res = await fetch(`${GATEWAY_API_URL}/minihouses/${miniHouseId}/activate`, {
    method: "POST",
    headers: {
      Accept: "application/json",
      Authorization: `Bearer ${accessToken}`,
    },
  });

  const envelope = await res.json();
  if (!res.ok || !envelope.success) {
    throw new Error(envelope.message || t("Không thể kích hoạt lại nhà trọ."));
  }
  return envelope.data;
}
