import { GATEWAY_API_URL } from "../../../shared/api/gateway";
import type { PropertyLocation, NearbyAmenity, NearbySearchParams } from "../domain/discovery";

export const PROPERTIES: PropertyLocation[] = [
  {
    id: "prop-diamond",
    name: "SmartLiving Diamond Thảo Điền",
    code: "MH-TD01",
    address: "24 Đường số 48, Phường Thảo Điền, TP. Thủ Đức, TP.HCM",
    district: "TP. Thủ Đức",
    latitude: 10.8035,
    longitude: 106.7321,
    totalRooms: 12,
  },
  {
    id: "prop-botanica",
    name: "SmartLiving Botanica Phú Mỹ Hưng",
    code: "MH-PMH02",
    address: "102 Nguyễn Lương Bằng, Phường Tân Phú, Quận 7, TP.HCM",
    district: "Quận 7",
    latitude: 10.7291,
    longitude: 106.7218,
    totalRooms: 18,
  },
  {
    id: "prop-eco",
    name: "SmartLiving Eco Suites Bình Thạnh",
    code: "MH-BT03",
    address: "88 Điện Biên Phủ, Phường 25, Quận Bình Thạnh, TP.HCM",
    district: "Bình Thạnh",
    latitude: 10.7989,
    longitude: 106.7154,
    totalRooms: 15,
  },
];

const MOCK_AMENITIES_MAP: Record<string, NearbyAmenity[]> = {
  "prop-diamond": [
    {
      placeId: "amenity-td-01",
      name: "Ga Metro Thảo Điền (Tuyến Bến Thành - Suối Tiên)",
      category: "BUS_METRO",
      address: "Xa Lộ Hà Nội, P. Thảo Điền, TP. Thủ Đức",
      latitude: 10.8021,
      longitude: 106.7345,
      distanceMeters: 380,
      walkingMinutes: 5,
      source: "SmartLivingVerified",
      rating: 4.9,
      isOpenNow: true,
      notes: "Cửa số 2 kết nối trực tiếp lối đi bộ vào khu dân cư",
    },
    {
      placeId: "amenity-td-02",
      name: "Siêu thị Ân Nam Gourmet Thảo Điền",
      category: "MART",
      address: "41 Thảo Điền, P. Thảo Điền, TP. Thủ Đức",
      latitude: 10.8052,
      longitude: 106.7304,
      distanceMeters: 290,
      walkingMinutes: 4,
      source: "SmartLivingVerified",
      rating: 4.8,
      isOpenNow: true,
      notes: "Thực phẩm tươi hữu cơ, nhập khẩu Âu - Mỹ",
    },
    {
      placeId: "amenity-td-03",
      name: "Phòng khám Quốc tế Bệnh viện FV Thảo Điền",
      category: "HOSPITAL",
      address: "159 Xa lộ Hà Nội, Thảo Điền, TP. Thủ Đức",
      latitude: 10.8015,
      longitude: 106.7362,
      distanceMeters: 520,
      walkingMinutes: 7,
      source: "OpenStreetMap",
      rating: 4.7,
      isOpenNow: true,
      notes: "Trực cấp cứu 24/7, bác sĩ đa khoa & tai mũi họng",
    },
    {
      placeId: "amenity-td-04",
      name: "The Factory Contemporary Arts Centre & Cafe",
      category: "COFFEE_WORK",
      address: "15 Nguyễn Ư Dĩ, Thảo Điền, TP. Thủ Đức",
      latitude: 10.8071,
      longitude: 106.7312,
      distanceMeters: 450,
      walkingMinutes: 6,
      source: "SmartLivingVerified",
      rating: 4.9,
      isOpenNow: true,
      notes: "Không gian làm việc yên tĩnh, wifi tốc độ cao",
    },
    {
      placeId: "amenity-td-05",
      name: "Tiệm giặt sấy cao cấp Wash & Wow Thảo Điền",
      category: "LAUNDRY",
      address: "18 Xuân Thủy, Thảo Điền, TP. Thủ Đức",
      latitude: 10.8042,
      longitude: 106.7289,
      distanceMeters: 310,
      walkingMinutes: 4,
      source: "SmartLivingVerified",
      rating: 4.6,
      isOpenNow: true,
      notes: "Nhận và giao tận cửa phòng trong 2 giờ",
    },
    {
      placeId: "amenity-td-06",
      name: "Trường Quốc tế Anh BIS TP.HCM",
      category: "EDUCATION",
      address: "225 Nguyễn Văn Hưởng, Thảo Điền",
      latitude: 10.8085,
      longitude: 106.7335,
      distanceMeters: 750,
      walkingMinutes: 10,
      source: "GooglePlaces",
      rating: 4.8,
      isOpenNow: false,
    },
    {
      placeId: "amenity-td-07",
      name: "Techcombank Thảo Điền & Trụ ATM 24/7",
      category: "BANK",
      address: "68 Xuân Thủy, Thảo Điền",
      latitude: 10.8028,
      longitude: 106.7295,
      distanceMeters: 410,
      walkingMinutes: 5,
      source: "OpenStreetMap",
      rating: 4.5,
      isOpenNow: true,
      notes: "Có máy nộp tiền tự động CRM không cần thẻ",
    },
    {
      placeId: "amenity-td-08",
      name: "Bãi giữ xe ô tô thông minh 24/7 (Đề xuất)",
      category: "OTHER",
      address: "Khu đất thương mại hẻm 48 Đường số 48",
      latitude: 10.8045,
      longitude: 106.7332,
      distanceMeters: 120,
      walkingMinutes: 2,
      source: "SmartLivingVerified",
      rating: 5.0,
      isOpenNow: true,
      notes: "Có trạm sạc xe điện VinFast 11kW",
    },
  ],
  "prop-botanica": [
    {
      placeId: "amenity-pmh-01",
      name: "Bệnh viện Đa khoa Quốc tế FV",
      category: "HOSPITAL",
      address: "6 Nguyễn Lương Bằng, Tân Phú, Quận 7",
      latitude: 10.7305,
      longitude: 106.7225,
      distanceMeters: 350,
      walkingMinutes: 5,
      source: "SmartLivingVerified",
      rating: 4.8,
      isOpenNow: true,
    },
    {
      placeId: "amenity-pmh-02",
      name: "Trung tâm thương mại Crescent Mall",
      category: "MART",
      address: "101 Tôn Dật Tiên, Tân Phú, Quận 7",
      latitude: 10.7281,
      longitude: 106.7198,
      distanceMeters: 420,
      walkingMinutes: 6,
      source: "GooglePlaces",
      rating: 4.9,
      isOpenNow: true,
    },
    {
      placeId: "amenity-pmh-03",
      name: "Trạm xe buýt nhanh BRT Nguyễn Lương Bằng",
      category: "BUS_METRO",
      address: "Giao lộ Nguyễn Lương Bằng - Hoàng Văn Thái",
      latitude: 10.7298,
      longitude: 106.7231,
      distanceMeters: 180,
      walkingMinutes: 2,
      source: "OpenStreetMap",
      rating: 4.6,
      isOpenNow: true,
    },
  ],
  "prop-eco": [
    {
      placeId: "amenity-bt-01",
      name: "Trạm Metro Tân Cảng & Cầu Sài Gòn",
      category: "BUS_METRO",
      address: "Chân cầu Sài Gòn, Phường 25, Bình Thạnh",
      latitude: 10.7995,
      longitude: 106.7172,
      distanceMeters: 250,
      walkingMinutes: 3,
      source: "SmartLivingVerified",
      rating: 4.8,
      isOpenNow: true,
    },
    {
      placeId: "amenity-bt-02",
      name: "Chợ Văn Thánh & WinMart+",
      category: "MART",
      address: "Điện Biên Phủ, Phường 25, Bình Thạnh",
      latitude: 10.7975,
      longitude: 106.7142,
      distanceMeters: 220,
      walkingMinutes: 3,
      source: "OpenStreetMap",
      rating: 4.5,
      isOpenNow: true,
    },
  ],
};

export const discoveryApi = {
  async getProperties(): Promise<PropertyLocation[]> {
    return PROPERTIES;
  },

  async searchNearby(params: NearbySearchParams, token?: string | null): Promise<NearbyAmenity[]> {
    try {
      if (token) {
        const query = new URLSearchParams({
          latitude: params.latitude.toString(),
          longitude: params.longitude.toString(),
          radiusMeters: (params.radiusMeters ?? 1000).toString(),
        });
        const res = await fetch(`${GATEWAY_API_URL}/discovery/nearby?${query}`, {
          headers: { Authorization: `Bearer ${token}` },
        });
        if (res.ok) {
          const json = await res.json();
          const list = json?.data ?? json;
          if (Array.isArray(list) && list.length > 0) {
            // Normalize server model
            return list.map((item: any, idx: number) => ({
              placeId: item.placeId || `nearby-${idx}`,
              name: item.name || "Địa điểm lân cận",
              category: "OTHER",
              address: "Khu vực lân cận",
              latitude: item.latitude || params.latitude,
              longitude: item.longitude || params.longitude,
              distanceMeters: Math.round(item.distanceMeters || 300),
              walkingMinutes: Math.max(1, Math.round((item.distanceMeters || 300) / 75)),
              source: item.source || "OpenStreetMap",
              isOpenNow: true,
            }));
          }
        }
      }
    } catch {
      // Graceful fallback to rich local data
    }

    // Match closest property
    const property = PROPERTIES.find(
      (p) =>
        Math.abs(p.latitude - params.latitude) < 0.05 &&
        Math.abs(p.longitude - params.longitude) < 0.05
    );

    const list = property ? MOCK_AMENITIES_MAP[property.id] || [] : MOCK_AMENITIES_MAP["prop-diamond"];

    return list.filter((item) => {
      const matchRadius = params.radiusMeters ? item.distanceMeters <= params.radiusMeters : true;
      const matchCategory = !params.category || params.category === "ALL" || item.category === params.category;
      return matchRadius && matchCategory;
    });
  },

  async addCustomLandmark(propertyId: string, landmark: Omit<NearbyAmenity, "placeId" | "walkingMinutes">): Promise<NearbyAmenity> {
    const newAmenity: NearbyAmenity = {
      ...landmark,
      placeId: `custom-${Date.now()}`,
      walkingMinutes: Math.max(1, Math.round(landmark.distanceMeters / 75)),
      source: "SmartLivingVerified",
    };
    if (!MOCK_AMENITIES_MAP[propertyId]) {
      MOCK_AMENITIES_MAP[propertyId] = [];
    }
    MOCK_AMENITIES_MAP[propertyId].unshift(newAmenity);
    return newAmenity;
  },
};
