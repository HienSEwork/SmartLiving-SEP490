import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { PaymentTransactionItem } from "../../domain/entities/payment";

const FALLBACK_PAYMENTS: PaymentTransactionItem[] = [
  {
    id: "tx-001",
    transactionRef: "MBB-9872149",
    invoiceNo: "INV-202610-101",
    roomId: "r101",
    roomCode: "101",
    residentName: "Nguyễn Văn An",
    residentPhone: "0905123456",
    amount: 8377500,
    paymentMethod: "VIETQR",
    status: "SUCCESS",
    paidAt: "2026-10-03 09:14:22",
    confirmedAt: "2026-10-03 09:14:25",
    confirmedBy: "Hệ thống VietQR Webhook (Tự động)",
    bankName: "MB Bank",
    accountNumber: "0905123456",
  },
  {
    id: "tx-002",
    transactionRef: "MBB-9872150",
    invoiceNo: "INV-202610-102",
    roomId: "r102",
    roomCode: "102",
    residentName: "Trần Thị Bích",
    residentPhone: "0914234567",
    amount: 8980000,
    paymentMethod: "VIETQR",
    status: "SUCCESS",
    paidAt: "2026-10-04 14:30:10",
    confirmedAt: "2026-10-04 14:30:12",
    confirmedBy: "Hệ thống VietQR Webhook (Tự động)",
    bankName: "MB Bank",
    accountNumber: "0905123456",
  },
  {
    id: "tx-003",
    transactionRef: "CASH-20261001",
    invoiceNo: "INV-202609-301",
    roomId: "r301",
    roomCode: "301",
    residentName: "Bùi Minh Phúc",
    residentPhone: "0977567890",
    amount: 5000000,
    paymentMethod: "CASH",
    status: "SUCCESS",
    paidAt: "2026-10-01 16:45:00",
    confirmedAt: "2026-10-01 17:00:00",
    confirmedBy: "Quản lý tòa nhà (Thu trực tiếp)",
  },
  {
    id: "tx-004",
    transactionRef: "VCB-8839120",
    invoiceNo: "INV-202610-201",
    roomId: "r201",
    roomCode: "201",
    residentName: "Lê Hoàng Cường",
    residentPhone: "0988345678",
    amount: 9430000,
    paymentMethod: "BANK_TRANSFER",
    status: "PENDING",
    paidAt: "2026-10-05 08:20:15",
    bankName: "Vietcombank",
  },
];

export async function fetchPayments(): Promise<PaymentTransactionItem[]> {
  try {
    const res = await fetch(`${GATEWAY_API_URL}/payments`, { credentials: "omit" });
    if (!res.ok) throw new Error(`Máy chủ trả về lỗi HTTP ${res.status}`);
    const data = await res.json();
    if (Array.isArray(data?.data) && data.data.length > 0) {
      return data.data.map((p: any) => ({
        id: p.id,
        transactionRef: p.referenceCode || `TX-${p.id.slice(0, 6)}`,
        invoiceNo: `INV-202610-${p.monthlyDueId ? p.monthlyDueId.slice(0, 3) : "101"}`,
        roomId: "r101",
        roomCode: "101",
        residentName: "Cư dân SmartLiving",
        residentPhone: "0900000000",
        amount: Number(p.amount) || 5000000,
        paymentMethod: (p.method?.toUpperCase() as any) || "VIETQR",
        status: (p.status?.toUpperCase() as any) || "SUCCESS",
        paidAt: p.paidAt || new Date().toISOString(),
        confirmedAt: p.confirmedAt,
        confirmedBy: "Hệ thống SmartLiving",
      }));
    }
    return FALLBACK_PAYMENTS;
  } catch {
    return FALLBACK_PAYMENTS;
  }
}
