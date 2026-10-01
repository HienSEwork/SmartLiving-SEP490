import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { OccupancyRecord } from "../../domain/entities/occupancy";

const FALLBACK_OCCUPANCIES: OccupancyRecord[] = [
  {
    id: "occ-101",
    roomId: "r101",
    roomCode: "101",
    miniHouseId: "mh-001",
    miniHouseName: "SmartLiving Oasis Da Nang",
    residentId: "res-001",
    residentName: "Nguyễn Văn An",
    residentPhone: "0905123456",
    checkInDate: "2025-01-01",
    isRepresentative: true,
    status: "ACTIVE",
    checklist: {
      keysDelivered: 2,
      smartCardsDelivered: 1,
      acRemoteDelivered: true,
      meterElectricityInitial: 1250,
      meterWaterInitial: 48,
      roomConditionNote: "Phòng mới bàn giao, nội thất nguyên vẹn, sơn tường sạch sẽ.",
    },
  },
  {
    id: "occ-102",
    roomId: "r102",
    roomCode: "102",
    miniHouseId: "mh-001",
    miniHouseName: "SmartLiving Oasis Da Nang",
    residentId: "res-002",
    residentName: "Trần Thị Bích",
    residentPhone: "0914234567",
    checkInDate: "2025-02-15",
    isRepresentative: true,
    status: "ACTIVE",
    checklist: {
      keysDelivered: 2,
      smartCardsDelivered: 2,
      acRemoteDelivered: true,
      meterElectricityInitial: 980,
      meterWaterInitial: 32,
      roomConditionNote: "Điều hòa Daikin và máy nước nóng hoạt động tốt.",
    },
  },
  {
    id: "occ-201",
    roomId: "r201",
    roomCode: "201",
    miniHouseId: "mh-001",
    miniHouseName: "SmartLiving Oasis Da Nang",
    residentId: "res-003",
    residentName: "Lê Hoàng Cường",
    residentPhone: "0988345678",
    checkInDate: "2024-11-20",
    isRepresentative: true,
    status: "ACTIVE",
    checklist: {
      keysDelivered: 2,
      smartCardsDelivered: 1,
      acRemoteDelivered: true,
      meterElectricityInitial: 2150,
      meterWaterInitial: 89,
      roomConditionNote: "Bàn giao kèm bàn ghế làm việc và đèn học thông minh.",
    },
  },
  {
    id: "occ-204",
    roomId: "r204",
    roomCode: "204",
    miniHouseId: "mh-001",
    miniHouseName: "SmartLiving Oasis Da Nang",
    residentId: "res-004",
    residentName: "Đoàn Quốc Em",
    residentPhone: "0932456789",
    checkInDate: "2025-01-10",
    isRepresentative: true,
    status: "ACTIVE",
    checklist: {
      keysDelivered: 1,
      smartCardsDelivered: 1,
      acRemoteDelivered: true,
      meterElectricityInitial: 1420,
      meterWaterInitial: 55,
      roomConditionNote: "Cửa sổ hướng Đông, rèm cửa mới.",
    },
  },
  {
    id: "occ-301",
    roomId: "r301",
    roomCode: "301",
    miniHouseId: "mh-001",
    miniHouseName: "SmartLiving Oasis Da Nang",
    residentId: "res-005",
    residentName: "Bùi Minh Phúc",
    residentPhone: "0977567890",
    checkInDate: "2024-10-31",
    isRepresentative: true,
    status: "ACTIVE",
    checklist: {
      keysDelivered: 2,
      smartCardsDelivered: 2,
      acRemoteDelivered: true,
      meterElectricityInitial: 3100,
      meterWaterInitial: 120,
      roomConditionNote: "Penthouse mini có ban công cây xanh, giàn tưới nhỏ giọt.",
    },
  },
  {
    id: "occ-old-01",
    roomId: "r104",
    roomCode: "104",
    miniHouseId: "mh-001",
    miniHouseName: "SmartLiving Oasis Da Nang",
    residentId: "res-old-1",
    residentName: "Hoàng Minh Trí",
    residentPhone: "0909112233",
    checkInDate: "2024-04-01",
    checkOutDate: "2025-03-31",
    isRepresentative: true,
    status: "COMPLETED",
    checklist: {
      keysDelivered: 2,
      smartCardsDelivered: 1,
      acRemoteDelivered: true,
      meterElectricityInitial: 800,
      meterWaterInitial: 20,
      roomConditionNote: "Đã hoàn cọc 100%, phòng đang sơn lại bảo trì.",
    },
  },
];

export async function fetchOccupancies(): Promise<OccupancyRecord[]> {
  try {
    const res = await fetch(`${GATEWAY_API_URL}/occupancies`, { credentials: "omit" });
    if (!res.ok) throw new Error(`Gateway returned HTTP ${res.status}`);
    const data = await res.json();
    if (Array.isArray(data?.data) && data.data.length > 0) {
      return data.data.map((o: any) => ({
        id: o.id,
        roomId: o.roomId,
        roomCode: "Phòng " + (o.roomId ? o.roomId.slice(-3) : "101"),
        miniHouseId: "mh-001",
        miniHouseName: "SmartLiving Oasis Da Nang",
        residentId: o.residentId,
        residentName: "Cư dân SmartLiving",
        residentPhone: "0900000000",
        checkInDate: o.checkInDate,
        checkOutDate: o.checkOutDate,
        isRepresentative: o.isRepresentative,
        status: (o.status?.toUpperCase() as any) || "ACTIVE",
      }));
    }
    return FALLBACK_OCCUPANCIES;
  } catch {
    return FALLBACK_OCCUPANCIES;
  }
}
