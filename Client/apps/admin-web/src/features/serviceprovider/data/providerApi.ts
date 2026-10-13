import { GATEWAY_API_URL } from "../../../shared/api/gateway";
import type {
  ServiceProviderItem,
  LocalServiceItem,
  ServiceOrderRequest,
  ServiceOrderItem,
} from "../domain/provider";

const MOCK_SERVICES: LocalServiceItem[] = [
  {
    id: "srv-01",
    providerId: "pv-01",
    providerName: "Đại lý Nước Khoáng Tinh Khiết Lavie & Vĩnh Hảo",
    providerPhone: "02838991234",
    category: "WATER_DELIVERY",
    name: "Bình Nước Khoáng Thiên Nhiên Lavie 19L (Bình Úp)",
    description: "Nước khoáng thiên nhiên đóng bình có vòi hoặc bình úp cho máy nóng lạnh. Đổi vỏ bình linh hoạt.",
    priceFrom: 65000,
    unit: "bình 19L",
    openingHours: "07:30 - 20:00",
    publishStatus: "PUBLISHED",
    deliveryEstimate: "20 - 30 phút",
    popularTag: "Bán chạy nhất",
  },
  {
    id: "srv-02",
    providerId: "pv-01",
    providerName: "Đại lý Nước Khoáng Tinh Khiết Lavie & Vĩnh Hảo",
    providerPhone: "02838991234",
    category: "WATER_DELIVERY",
    name: "Bình Nước Kiềm Ion Life 19L Giàu Khoáng",
    description: "Nước ion kiềm công nghệ Nhật Bản, độ pH 8.5 - 9.5 tốt cho hệ tiêu hóa của cư dân.",
    priceFrom: 70000,
    unit: "bình 19L",
    openingHours: "07:30 - 20:00",
    publishStatus: "PUBLISHED",
    deliveryEstimate: "20 - 30 phút",
  },
  {
    id: "srv-03",
    providerId: "pv-02",
    providerName: "Hệ Thống Giặt Sấy Wash & Wow Express",
    providerPhone: "0908123456",
    category: "LAUNDRY",
    name: "Combo Giặt Sấy Sấy Khô Lấy Ngay (Wash & Fold)",
    description: "Giặt riêng máy theo từng khách, sấy khô 100%, gấp gọn gàng đóng túi kín bảo quản. Miễn phí nước xả thơm lâu.",
    priceFrom: 25000,
    priceTo: 30000,
    unit: "kg",
    openingHours: "06:30 - 22:00",
    publishStatus: "PUBLISHED",
    deliveryEstimate: "3 - 4 giờ",
    popularTag: "Được cư dân yêu thích",
  },
  {
    id: "srv-04",
    providerId: "pv-03",
    providerName: "Dịch Vụ Vệ Sinh Nhà Cửa & Căn Hộ GreenClean",
    providerPhone: "0934567890",
    category: "CLEANING",
    name: "Dọn Dẹp & Vệ Sinh Phòng Tiêu Chuẩn Theo Giờ",
    description: "Lau sàn, hút bụi, cọ rửa toilet, lau kính cửa sổ và ban công, thay ga giường. Nhân viên có hồ sơ tư pháp rõ ràng.",
    priceFrom: 85000,
    unit: "giờ",
    openingHours: "08:00 - 18:00",
    publishStatus: "PUBLISHED",
    deliveryEstimate: "Đặt trước 2 giờ",
    popularTag: "Ưu đãi 10%",
  },
  {
    id: "srv-05",
    providerId: "pv-04",
    providerName: "Tiệm Cứu Hộ & Sửa Chữa Xe Máy Minh Toàn",
    providerPhone: "0977889900",
    category: "MOTORBIKE",
    name: "Cứu Hộ Hầm Xe & Vá Lốp Xe Máy Không Ruột",
    description: "Thợ mang đồ nghề xuống tận hầm xe Mini-House xử lý thủng lốp, bơm hơi, kiểm tra áp suất an toàn.",
    priceFrom: 40000,
    priceTo: 60000,
    unit: "lần",
    openingHours: "07:00 - 21:00",
    publishStatus: "PUBLISHED",
    deliveryEstimate: "15 - 20 phút",
  },
  {
    id: "srv-06",
    providerId: "pv-03",
    providerName: "Dịch Vụ Vệ Sinh Nhà Cửa & Căn Hộ GreenClean",
    providerPhone: "0934567890",
    category: "CLEANING",
    name: "Giặt Đệm & Ghế Sofa Hơi Nước Nóng Diệt Khuẩn",
    description: "Làm sạch sâu mạt bụi, khử mùi ẩm mốc bằng máy hơi nước nóng công nghiệp Đức.",
    priceFrom: 250000,
    priceTo: 350000,
    unit: "bộ",
    openingHours: "08:00 - 18:00",
    publishStatus: "PUBLISHED",
    deliveryEstimate: "Theo lịch hẹn",
  },
];

const MOCK_ORDERS: ServiceOrderItem[] = [
  {
    id: "ord-101",
    serviceId: "srv-01",
    serviceName: "Bình Nước Khoáng Thiên Nhiên Lavie 19L (Bình Úp)",
    providerName: "Đại lý Nước Khoáng Tinh Khiết Lavie & Vĩnh Hảo",
    roomNumber: "P.201",
    residentName: "Nguyễn Văn Hưng",
    residentPhone: "0912345678",
    deliverySlot: "Hôm nay, 10:30 - 11:30",
    quantity: 2,
    totalPrice: 130000,
    status: "DELIVERING",
    notes: "Đặt trước cửa phòng nếu không có nhà",
    createdAt: new Date(Date.now() - 1000 * 60 * 35).toISOString(),
  },
  {
    id: "ord-102",
    serviceId: "srv-03",
    serviceName: "Combo Giặt Sấy Sấy Khô Lấy Ngay (Wash & Fold)",
    providerName: "Hệ Thống Giặt Sấy Wash & Wow Express",
    roomNumber: "P.104",
    residentName: "Trần Thị Mai",
    residentPhone: "0987654321",
    deliverySlot: "Hôm nay, 14:00 - 15:00",
    quantity: 5,
    totalPrice: 125000,
    status: "COMPLETED",
    notes: "Đã giao kèm biên nhận tại quầy lễ tân",
    createdAt: new Date(Date.now() - 1000 * 60 * 240).toISOString(),
  },
];

export const providerApi = {
  async listProviders(token?: string | null): Promise<ServiceProviderItem[]> {
    try {
      if (token) {
        const res = await fetch(`${GATEWAY_API_URL}/providers`, {
          headers: { Authorization: `Bearer ${token}` },
        });
        if (res.ok) {
          const json = await res.json();
          const list = json?.data ?? json;
          if (Array.isArray(list)) {
            return list.map((item: any, idx: number) => ({
              id: item.id || `pv-${idx}`,
              businessName: item.businessName || "Nhà cung cấp dịch vụ",
              phone: item.phone || "0900000000",
              address: item.address || "TP. Hồ Chí Minh",
              description: item.description,
              status: item.status === "Approved" ? "VERIFIED" : item.status === "Suspended" ? "SUSPENDED" : "PENDING",
              rating: 0,
              reviewCount: 0,
              activeServicesCount: 0,
              operatingHours: item.operatingHours || "Chưa bổ sung",
            }));
          }
        }
      }
    } catch {
      throw new Error("Không thể tải nhà cung cấp. Vui lòng thử lại.");
    }
    throw new Error("Không thể tải nhà cung cấp. Vui lòng kiểm tra phiên đăng nhập.");
  },

  async listServices(token?: string | null): Promise<LocalServiceItem[]> {
    try {
      if (token) {
        const res = await fetch(`${GATEWAY_API_URL}/local-services`, {
          headers: { Authorization: `Bearer ${token}` },
        });
        if (res.ok) {
          const json = await res.json();
          const list = json?.data ?? json;
          if (Array.isArray(list)) {
            return list.map((item: any, idx: number) => ({
              id: item.id || `srv-${idx}`,
              providerId: item.providerId || "pv-01",
              providerName: "Đối tác liên kết SmartLiving",
              providerPhone: "0900000000",
              category: "WATER_DELIVERY",
              name: item.name || "Dịch vụ địa phương",
              description: item.description,
              priceFrom: Number(item.priceFrom || 50000),
              priceTo: item.priceTo ? Number(item.priceTo) : undefined,
              unit: "lần",
              openingHours: item.openingHours || "08:00 - 20:00",
              publishStatus: (item.publishStatus as any) || "PUBLISHED",
              deliveryEstimate: "30 - 45 phút",
            }));
          }
        }
      }
    } catch {
      throw new Error("Không thể tải dịch vụ. Vui lòng thử lại.");
    }
    throw new Error("Không thể tải dịch vụ. Vui lòng kiểm tra phiên đăng nhập.");
  },

  async listOrders(): Promise<ServiceOrderItem[]> {
    return MOCK_ORDERS;
  },

  async createOrder(req: ServiceOrderRequest): Promise<ServiceOrderItem> {
    const service = MOCK_SERVICES.find((s) => s.id === req.serviceId) || MOCK_SERVICES[0];
    const newOrder: ServiceOrderItem = {
      id: `ord-${Date.now()}`,
      serviceId: req.serviceId,
      serviceName: service.name,
      providerName: service.providerName,
      roomNumber: req.roomNumber,
      residentName: req.residentName,
      residentPhone: req.residentPhone,
      deliverySlot: req.deliverySlot,
      quantity: req.quantity,
      totalPrice: service.priceFrom * req.quantity,
      status: "PENDING",
      notes: req.notes,
      createdAt: new Date().toISOString(),
    };
    MOCK_ORDERS.unshift(newOrder);
    return newOrder;
  },

};
