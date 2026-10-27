// Resident portal: types of /api/v1/me/home, /me/dues and /me/utilities.

export interface MyHome {
  fullName: string;
  roomCode: string | null;
  miniHouseName: string | null;
  miniHouseAddress: string | null;
  stayStatus: string | null;
  checkInDate: string | null;
  isRepresentative: boolean;
  contractNo: string | null;
  contractStatus: string | null;
  contractEndDate: string | null;
  monthlyRent: number | null;
  depositAmount: number | null;
  unpaidCount: number;
  overdueCount: number;
  unpaidAmount: number;
  nextDueDate: string | null;
}

export interface MyPayment {
  id: string;
  amount: number;
  method: string;
  referenceCode: string | null;
  paidAt: string;
  status: string;
}

export interface MyDue {
  id: string;
  /** yyyy-mm */
  periodMonth: string;
  roomCode: string;
  contractNo: string;
  rentAmount: number;
  utilityAmount: number;
  otherAmount: number;
  totalAmount: number;
  paidAmount: number;
  remainingAmount: number;
  dueDate: string;
  status: string;
  payments: MyPayment[];
}

export interface MyMeterReading {
  id: string;
  roomCode: string;
  utilityType: string;
  periodMonth: string;
  previousIndex: number;
  currentIndex: number;
  consumption: number;
}

export interface MyInvoiceItem {
  itemType: string;
  description: string;
  quantity: number;
  unitPrice: number;
  amount: number;
}

export interface MyInvoice {
  id: string;
  invoiceNo: string;
  roomCode: string;
  periodMonth: string;
  totalAmount: number;
  dueDate: string;
  status: string;
  items: MyInvoiceItem[];
}

export interface MyUtilities {
  readings: MyMeterReading[];
  invoices: MyInvoice[];
}

export const DUE_STATUS_LABEL: Record<string, string> = {
  Unpaid: "Chưa thanh toán",
  PartiallyPaid: "Đã trả một phần",
  Paid: "Đã thanh toán",
  Overdue: "Quá hạn",
};

export const DUE_STATUS_STYLE: Record<string, string> = {
  Unpaid: "bg-amber-50 text-amber-700",
  PartiallyPaid: "bg-blue-50 text-blue-700",
  Paid: "bg-emerald-50 text-emerald-700",
  Overdue: "bg-rose-50 text-rose-700",
};

export const CONTRACT_STATUS_LABEL_TEXT: Record<string, string> = { Draft: "Chờ kích hoạt", Active: "Đang hiệu lực" };

export const PAYMENT_STATUS_LABEL: Record<string, string> = {
  Pending: "Chờ chủ trọ xác nhận",
  Confirmed: "Đã xác nhận",
  Rejected: "Bị từ chối",
};

export const PAYMENT_METHOD_LABEL: Record<string, string> = { Cash: "Tiền mặt", BankTransfer: "Chuyển khoản" };

export const UTILITY_LABEL: Record<string, string> = { Electricity: "Điện", Water: "Nước" };
export const UTILITY_UNIT: Record<string, string> = { Electricity: "kWh", Water: "m³" };

export const INVOICE_STATUS_LABEL: Record<string, string> = { Issued: "Chờ thanh toán", Paid: "Đã thanh toán" };

/** "2026-10" -> "Tháng 10/2026" */
export const periodText = (period: string) => {
  const [year, month] = period.split("-");
  return `Tháng ${Number(month)}/${year}`;
};
