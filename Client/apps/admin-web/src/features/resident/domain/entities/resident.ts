// FE-05 Resident Management: types of /api/v1/residents (UC-21 … UC-24).

import { t } from "../../../../shared/i18n/language";

export type ResidentStatus = "Active" | "Inactive";
export type ResidentGender = "Male" | "Female" | "Other";

export const RESIDENT_STATUS_LABEL: Record<ResidentStatus, string> = {
  Active: t("Đang hoạt động"),
  Inactive: t("Ngưng hoạt động"),
};

export const GENDER_LABEL: Record<ResidentGender, string> = { Male: "Nam", Female: t("Nữ"), Other: t("Khác") };

export const OCCUPANCY_STATUS_LABEL: Record<string, string> = {
  Assigned: t("Đã xếp phòng"),
  Active: t("Đang ở"),
  CheckedOut: t("Đã trả phòng"),
  Transferred: t("Đã chuyển phòng"),
};

export const CONTRACT_STATUS_LABEL: Record<string, string> = {
  Draft: t("Hợp đồng nháp"),
  Active: t("Hợp đồng hiệu lực"),
  Renewed: t("Đã gia hạn"),
  Terminated: t("Đã chấm dứt"),
  Expired: t("Hết hạn"),
};

export interface ResidentItem {
  id: string;
  userId: string | null;
  /** Email of the account the owner entered; shown also while the resident has not agreed yet. */
  accountEmail: string | null;
  /** "Pending": waiting for the resident to agree; "Linked": agreed; null: no account. */
  accountLinkStatus?: "Pending" | "Linked" | null;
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
  /** Only in the answer of the save that created the resident's account. */
  issuedAccount?: IssuedAccount | null;
  /** The resident still has the temporary password: it can be issued again if it was lost. */
  awaitingFirstSignIn?: boolean;
}

/** One entry of the resident's history; `action` is named by RESIDENT_EVENT_LABEL. */
export interface ResidentEvent {
  at: string;
  action: string;
  detail: string | null;
  actorName: string | null;
}

/** A sign-in just created for a resident; the temporary password cannot be read again. */
export interface IssuedAccount {
  email: string;
  temporaryPassword: string;
  emailSent: boolean;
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
  events: ResidentEvent[];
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
  /** The resident's sign-in: a new email gets an account created, an existing Resident account is asked to link. */
  accountEmail?: string;
}

/** A resident is added together with the room they move into. */
export interface CreateResidentPayload extends SaveResidentPayload {
  roomId: string;
  /** yyyy-mm-dd */
  checkInDate: string;
  isRepresentative: boolean;
}
