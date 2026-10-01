export type PaymentStatus = "SUCCESS" | "PENDING" | "FAILED";
export type PaymentMethod = "VIETQR" | "BANK_TRANSFER" | "CASH";

export interface PaymentTransactionItem {
  id: string;
  transactionRef: string;
  invoiceNo: string;
  roomId: string;
  roomCode: string;
  residentName: string;
  residentPhone: string;
  amount: number;
  paymentMethod: PaymentMethod;
  status: PaymentStatus;
  paidAt: string;
  confirmedAt?: string;
  confirmedBy?: string;
  bankName?: string;
  accountNumber?: string;
}

export interface BankConfig {
  bankName: string;
  accountNumber: string;
  accountName: string;
  memoTemplate: string;
}
