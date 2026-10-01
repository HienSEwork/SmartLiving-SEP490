export type OccupancyStatus = "ACTIVE" | "COMPLETED" | "TRANSFERRED" | "CANCELLED";

export interface HandoverChecklist {
  keysDelivered: number;
  smartCardsDelivered: number;
  acRemoteDelivered: boolean;
  meterElectricityInitial: number;
  meterWaterInitial: number;
  roomConditionNote: string;
}

export interface OccupancyRecord {
  id: string;
  roomId: string;
  roomCode: string;
  miniHouseId: string;
  miniHouseName: string;
  residentId: string;
  residentName: string;
  residentPhone: string;
  checkInDate: string;
  checkOutDate?: string;
  isRepresentative: boolean;
  status: OccupancyStatus;
  checklist?: HandoverChecklist;
}

export interface CheckInPayload {
  roomId: string;
  roomCode: string;
  miniHouseName: string;
  residentName: string;
  residentPhone: string;
  checkInDate: string;
  isRepresentative: boolean;
  keysDelivered: number;
  smartCardsDelivered: number;
  acRemoteDelivered: boolean;
  meterElectricityInitial: number;
  meterWaterInitial: number;
  roomConditionNote: string;
}

export interface CheckOutPayload {
  occupancyId: string;
  checkOutDate: string;
  meterElectricityFinal: number;
  meterWaterFinal: number;
  damageDeductionAmount: number;
  damageNote: string;
  depositRefundAmount: number;
}
