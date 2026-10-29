// FE-22 Rental Contract Management: types of /api/v1/contracts (UC-102 … UC-106).

export type ContractStatus = "DRAFT" | "ACTIVE" | "RENEWED" | "TERMINATED" | "EXPIRED";

export const CONTRACT_STATUS_LABEL: Record<ContractStatus, string> = {
  DRAFT: "Nháp",
  ACTIVE: "Đang hiệu lực",
  RENEWED: "Đã gia hạn",
  TERMINATED: "Đã chấm dứt",
  EXPIRED: "Hết hạn",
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
}

export interface ContractHistoryItem {
  action: string;
  detail: string | null;
  actorName: string | null;
  createdAt: string;
}

export const HISTORY_ACTION_LABEL: Record<string, string> = {
  CONTRACT_CREATED: "Lập hợp đồng",
  CONTRACT_ACTIVATED: "Nhận cọc và kích hoạt",
  CONTRACT_RENEWED: "Gia hạn",
  CONTRACT_TERMINATED: "Chấm dứt",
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
}

/** Days until the end date (negative once passed). */
export const daysLeft = (contract: Pick<RentalContractItem, "endDate">, today = new Date()) =>
  Math.ceil((Date.parse(`${contract.endDate}T00:00:00`) - new Date(today.toDateString()).getTime()) / 86_400_000);
