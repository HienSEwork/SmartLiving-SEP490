export type ContractStatus = "ACTIVE" | "EXPIRING_SOON" | "EXPIRED" | "TERMINATED" | "DRAFT";

export interface RentalContractItem {
  id: string;
  contractNo: string;
  miniHouseId: string;
  miniHouseName: string;
  roomId: string;
  roomCode: string;
  residentId: string;
  residentName: string;
  residentPhone: string;
  residentCccd: string;
  startDate: string;
  endDate: string;
  monthlyRent: number;
  depositAmount: number;
  paymentDueDay: number; // Day of month (e.g., 5)
  status: ContractStatus;
  signedDate: string;
  termsSummary: string;
}

export interface CreateContractPayload {
  contractNo: string;
  miniHouseName: string;
  roomCode: string;
  residentName: string;
  residentPhone: string;
  residentCccd: string;
  startDate: string;
  endDate: string;
  monthlyRent: number;
  depositAmount: number;
  paymentDueDay: number;
}
