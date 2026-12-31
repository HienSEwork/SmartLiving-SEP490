// FE-22 Rental Contract Management: types of /api/v1/contracts (UC-102 … UC-106).

import { t } from "../../../../shared/i18n/language";

export type ContractStatus = "DRAFT" | "ACTIVE" | "RENEWED" | "TERMINATED" | "EXPIRED";

export const CONTRACT_STATUS_LABEL: Record<ContractStatus, string> = {
  DRAFT: t("Nháp"),
  ACTIVE: t("Đang hiệu lực"),
  RENEWED: t("Đã gia hạn"),
  TERMINATED: t("Đã chấm dứt"),
  EXPIRED: t("Hết hạn"),
};

/** Contracts that end within this many days are flagged as expiring. */
export const EXPIRY_WINDOW_DAYS = 30;

export interface RentalContractItem {
  id: string;
  contractNo: string;
  miniHouseId: string;
  miniHouseName: string;
  roomId: string;
  roomCode: string;
  residentId: string;
  residentName: string;
  residentPhone: string | null;
  /** yyyy-mm-dd */
  startDate: string;
  /** yyyy-mm-dd */
  endDate: string;
  monthlyRent: number;
  depositAmount: number;
  /** Day of the month rent is due (1–28). */
  paymentDueDay: number;
  terms: string | null;
  status: ContractStatus;
  renewedFromId: string | null;
  terminationReason: string | null;
  terminatedAt: string | null;
  createdAt: string;
  /** Active, but the person named on it no longer lives in the room. */
  holderLeft?: boolean;
}

/** What moving a contract to another person of the room does, shown before it is confirmed. */
export interface HolderChange {
  contractId: string;
  contractNo: string;
  currentHolderName: string;
  holderLeftOn: string | null;
  startDate: string;
  endDate: string;
  /** Last day already billed to the current holder. */
  billedUntil: string | null;
  unpaidCount: number;
  unpaidAmount: number;
  /** Repair costs the current holder bears that are not on a due yet. */
  pendingRepairAmount: number;
  candidates: { residentId: string; fullName: string; isLiving: boolean; isRepresentative: boolean }[];
}

export interface ContractHistoryItem {
  action: string;
  detail: string | null;
  actorName: string | null;
  createdAt: string;
}

export const HISTORY_ACTION_LABEL: Record<string, string> = {
  CONTRACT_CREATED: t("Lập hợp đồng"),
  CONTRACT_ACTIVATED: t("Nhận cọc và kích hoạt"),
  CONTRACT_RENEWED: t("Gia hạn"),
  CONTRACT_TERMINATED: t("Chấm dứt"),
  CONTRACT_EXPIRED: t("Hết hạn"),
  CONTRACT_EXPIRY_REMINDED: t("Nhắc sắp hết hạn"),
  CONTRACT_HOLDER_CHANGED: t("Đổi người đứng tên"),
};

export interface CreateContractPayload {
  roomId: string;
  residentId: string;
  startDate: string;
  endDate: string;
  monthlyRent: number;
  depositAmount: number;
  paymentDueDay: number;
  terms?: string;
}

export type DepositMethod = "Cash" | "BankTransfer";

export interface ActivateContractPayload {
  depositAmount: number;
  depositReceivedOn: string;
  paymentMethod: DepositMethod;
  note?: string;
}

export interface RenewContractPayload {
  newEndDate: string;
  monthlyRent?: number;
  depositAmount?: number;
  paymentDueDay?: number;
  terms?: string;
}

/** Room and resident choices for a new contract. */
export interface ContractRoomOption {
  id: string;
  roomCode: string;
  miniHouseId: string;
  miniHouseName: string;
  monthlyPrice: number;
  status: string;
}

export interface ContractResidentOption {
  id: string;
  fullName: string;
  phone: string | null;
  /** The room the resident lives in or waits to move into. */
  currentRoomId: string | null;
  currentRoomCode: string | null;
}

/** Days until the end date (negative once passed). */
export const daysLeft = (contract: Pick<RentalContractItem, "endDate">, today = new Date()) =>
  Math.ceil((Date.parse(`${contract.endDate}T00:00:00`) - new Date(today.toDateString()).getTime()) / 86_400_000);
