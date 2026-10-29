// FE-05 Resident Management: types of /api/v1/residents (UC-21 … UC-24).

export type ResidentStatus = "Active" | "Inactive";
export type ResidentGender = "Male" | "Female" | "Other";

export const RESIDENT_STATUS_LABEL: Record<ResidentStatus, string> = {
  Active: "Đang hoạt động",
  Inactive: "Ngưng hoạt động",
};

export const GENDER_LABEL: Record<ResidentGender, string> = { Male: "Nam", Female: "Nữ", Other: "Khác" };

export const OCCUPANCY_STATUS_LABEL: Record<string, string> = {
  Assigned: "Đã xếp phòng",
  Active: "Đang ở",
  CheckedOut: "Đã trả phòng",
  Transferred: "Đã chuyển phòng",
};

export const CONTRACT_STATUS_LABEL: Record<string, string> = {
  Draft: "Hợp đồng nháp",
  Active: "Hợp đồng hiệu lực",
  Renewed: "Đã gia hạn",
  Terminated: "Đã chấm dứt",
  Expired: "Hết hạn",
};

export interface ResidentItem {
  id: string;
  userId: string | null;
  /** Email of the linked mobile-app account. */
  accountEmail: string | null;
  fullName: string;
  identityNo: string;
  phone: string | null;
  email: string | null;
  /** yyyy-mm-dd */
  dateOfBirth: string | null;
  gender: ResidentGender | null;
  hometownAddress: string | null;
  emergencyContactName: string | null;
  emergencyContactPhone: string | null;
  status: ResidentStatus;
  currentRoomId: string | null;
  currentRoomCode: string | null;
  currentMiniHouseName: string | null;
  occupancyStatus: string | null;
  contractNo: string | null;
  contractStatus: string | null;
  createdAt: string;
}

export interface ResidentStay {
  occupancyId: string;
  roomCode: string;
  miniHouseName: string;
  checkInDate: string;
  checkOutDate: string | null;
  isRepresentative: boolean;
  status: string;
}

export interface ResidentContract {
  contractId: string;
  contractNo: string;
  roomCode: string;
  startDate: string;
  endDate: string;
  status: string;
}

export interface ResidentDetail {
  resident: ResidentItem;
  stays: ResidentStay[];
  contracts: ResidentContract[];
}

/** A room a new resident can move into (`GET /residents/rooms`). */
export interface ResidentRoomOption {
  roomId: string;
  roomCode: string;
  miniHouseId: string;
  miniHouseName: string;
  capacity: number;
  occupants: number;
  monthlyPrice: number;
  hasRepresentative: boolean;
}

export interface SaveResidentPayload {
  fullName: string;
  identityNo: string;
  phone?: string;
  email?: string;
  dateOfBirth?: string;
  gender?: ResidentGender;
  hometownAddress?: string;
  emergencyContactName?: string;
  emergencyContactPhone?: string;
  /** Email of an existing Resident account to link. */
  accountEmail?: string;
}

/** A resident is added together with the room they move into. */
export interface CreateResidentPayload extends SaveResidentPayload {
  roomId: string;
  /** yyyy-mm-dd */
  checkInDate: string;
  isRepresentative: boolean;
}
