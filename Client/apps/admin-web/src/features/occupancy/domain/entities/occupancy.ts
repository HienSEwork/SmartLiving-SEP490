export type OccupancyStatus = "ASSIGNED" | "ACTIVE" | "COMPLETED" | "TRANSFERRED";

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
  residentIdentityNo?: string;
  checkInDate: string;
  checkOutDate?: string;
  isRepresentative: boolean;
  tempResidenceNote?: string;
  status: OccupancyStatus;
  checklist?: HandoverChecklist;
}

export interface AssignOccupancyPayload {
  roomId: string;
  residentId: string;
  checkInDate: string;
  isRepresentative: boolean;
  tempResidenceNote?: string;
}

export interface CheckInPayload {
  checkInDate?: string;
  tempResidenceNote?: string;
}

export interface CheckOutPayload {
  checkOutDate?: string;
  note?: string;
}

/** A room the owner can move a resident into (UC-30). */
export interface RoomOption {
  id: string;
  roomCode: string;
  miniHouseId: string;
  miniHouseName: string;
  status: string;
  capacity: number;
}

export interface TransferPayload {
  newRoomId: string;
  transferDate?: string;
  isRepresentative?: boolean;
  note?: string;
}
