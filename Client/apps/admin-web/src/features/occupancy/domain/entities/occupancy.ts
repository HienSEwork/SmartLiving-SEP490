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
  /** Who represents the room after its representative leaves (default: the longest stay). */
  nextRepresentativeOccupancyId?: string;
}

/** What the owner has to settle before someone leaves the room. */
export interface Departure {
  isRepresentative: boolean;
  /** Who can take over, the default choice first. */
  successors: { occupancyId: string; residentName: string; checkInDate: string; status: string }[];
  stayingCount: number;
  heldContract: { id: string; contractNo: string; endDate: string; status: string } | null;
  unpaidCount: number;
  unpaidAmount: number;
  /** Repair costs this person bears that are neither on a due nor collected yet. */
  pendingRepairAmount: number;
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
  note?: string;
  nextRepresentativeOccupancyId?: string;
}
