export type InvoiceStatus = "PAID" | "UNPAID" | "OVERDUE" | "DRAFT";

export interface InvoiceItem {
  id: string;
  invoiceNo: string;
  roomId: string;
  roomCode: string;
  residentName: string;
  residentPhone: string;
  periodMonth: string; // e.g. "2026-10"
  rentAmount: number;
  electricityKwh: number;
  electricityAmount: number;
  waterM3: number;
  waterAmount: number;
  serviceFee: number; // Building maintenance & trash
  wifiFee: number;
  totalAmount: number;
  dueDate: string;
  paidDate?: string;
  paymentMethod?: string;
  status: InvoiceStatus;
}
