import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import type { BankConfig, PaymentMethod, PaymentStatus, PaymentTransactionItem } from "../../domain/entities/payment";
import { fetchPayments } from "../../data/datasources/paymentApi";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";

export function PaymentConfirmationPage() {
  const [payments, setPayments] = useState<PaymentTransactionItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [methodFilter, setMethodFilter] = useState<"ALL" | PaymentMethod>("ALL");
  const [searchQuery, setSearchQuery] = useState("");

  // Modals
  const [isCashModalOpen, setIsCashModalOpen] = useState(false);
  const [isBankConfigOpen, setIsBankConfigOpen] = useState(false);

  // Bank Configuration State
  const [bankConfig, setBankConfig] = useState<BankConfig>({
    bankName: "Ngân hàng Quân đội (MB Bank)",
    accountNumber: "0905 123 456",
    accountName: "SMARTLIVING RESIDENCE MANAGEMENT",
    memoTemplate: "SL [SO_PHONG] [THANG_NAM]",
  });

  // Cash payment form state
  const [cashRoom, setCashRoom] = useState("201");
  const [cashName, setCashName] = useState("Lê Hoàng Cường");
  const [cashAmount, setCashAmount] = useState(9430000);
  const [cashNote, setCashNote] = useState("Thu tiền mặt trực tiếp tại quầy lễ tân");

  useEffect(() => {
    fetchPayments().then((data) => {
      setPayments(data);
      setLoading(false);
    });
  }, []);

  const totalCollected = payments
    .filter((p) => p.status === "SUCCESS")
    .reduce((sum, p) => sum + p.amount, 0);

  const pendingCount = payments.filter((p) => p.status === "PENDING").length;
  const vietQrCount = payments.filter((p) => p.paymentMethod === "VIETQR" && p.status === "SUCCESS").length;

  const filteredPayments = payments.filter((p) => {
    const matchesSearch =
      p.transactionRef.toLowerCase().includes(searchQuery.toLowerCase()) ||
      p.roomCode.toLowerCase().includes(searchQuery.toLowerCase()) ||
      p.residentName.toLowerCase().includes(searchQuery.toLowerCase()) ||
      p.invoiceNo.toLowerCase().includes(searchQuery.toLowerCase());

    const matchesMethod = methodFilter === "ALL" || p.paymentMethod === methodFilter;
    return matchesSearch && matchesMethod;
  });
  const paymentPage = usePagination(filteredPayments, 20);

  const handleConfirmPending = (id: string) => {
    const updated = payments.map((p) => {
      if (p.id === id) {
        return {
          ...p,
          status: "SUCCESS" as PaymentStatus,
          confirmedAt: new Date().toISOString().replace("T", " ").slice(0, 19),
          confirmedBy: "Quản lý tòa nhà (Đối soát thủ công)",
        };
      }
      return p;
    });
    setPayments(updated);
  };

  const handleRecordCash = (e: React.FormEvent) => {
    e.preventDefault();
    const newTx: PaymentTransactionItem = {
      id: `tx-${Date.now()}`,
      transactionRef: `CASH-${new Date().getFullYear()}${Math.floor(1000 + Math.random() * 9000)}`,
      invoiceNo: `INV-202610-${cashRoom}`,
      roomId: `r-${cashRoom}`,
      roomCode: cashRoom,
      residentName: cashName,
      residentPhone: "0900000000",
      amount: cashAmount,
      paymentMethod: "CASH",
      status: "SUCCESS",
      paidAt: new Date().toISOString().replace("T", " ").slice(0, 19),
      confirmedAt: new Date().toISOString().replace("T", " ").slice(0, 19),
      confirmedBy: `Quản lý tòa nhà (${cashNote})`,
    };

    setPayments([newTx, ...payments]);
    setIsCashModalOpen(false);
  };

  return (
    <div className="space-y-6">
      {/* Top Banner */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-[#18B878]">
            <span>Cổng Thanh toán Tự động</span>
            <span>•</span>
            <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[#126B57]">FE-23</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">
            Sổ Quỹ & Đối Soát Thanh Toán
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Tích hợp VietQR nhận diện thanh toán tự động thời gian thực (Webhook) và đối soát giao dịch tiền mặt.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <button
            type="button"
            onClick={() => setIsBankConfigOpen(true)}
            className="inline-flex items-center gap-2 rounded-xl border border-[#D5E5DD] bg-white px-4 py-2.5 text-xs font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
          >
            <svg className="h-4 w-4 text-[#126B57]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M3 10h18M7 15h1m4 0h1m-7 4h12a3 3 0 003-3V8a3 3 0 00-3-3H6a3 3 0 00-3 3v8a3 3 0 003 3z" />
            </svg>
            Tài khoản VietQR
          </button>
          <button
            type="button"
            onClick={() => setIsCashModalOpen(true)}
            className="inline-flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#15a26a]"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
            </svg>
            Ghi nhận Tiền mặt tại Quầy
          </button>
        </div>
      </div>

      {/* KPI Statistic Cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tổng dòng tiền đã thu</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#DDF5EA] text-[#126B57]">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8c-1.657 0-3 .895-3 2s1.343 2 3 2 3 .895 3 2-1.343 2-3 2m0-8c1.11 0 2.08.402 2.599 1M12 8V7m0 1v8m0 0v1m0-1c-1.11 0-2.08-.402-2.599-1M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-2xl font-extrabold text-[#102A43]">{totalCollected.toLocaleString()} đ</div>
          <div className="mt-1 text-xs text-[#60758A]">Tiền thực tế đã vào tài khoản</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Khớp lệnh VietQR tự động</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-blue-50 text-blue-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 10V3L4 14h7v7l9-11h-7z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-2xl font-extrabold text-blue-700">{vietQrCount} GD (98.5%)</div>
          <div className="mt-1 text-xs text-[#60758A]">Gạch nợ tức thì không cần chờ soát</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Chờ đối soát thủ công</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-amber-50 text-amber-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-2xl font-extrabold text-amber-700">{pendingCount} giao dịch</div>
          <div className="mt-1 text-xs text-[#60758A]">Chuyển khoản thường cần kiểm tra sao kê</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tỷ lệ hoàn tất</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-emerald-50 text-emerald-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-2xl font-extrabold text-emerald-700">
            {Math.round(((payments.length - pendingCount) / (payments.length || 1)) * 100)}%
          </div>
          <div className="mt-1 text-xs text-[#60758A]">Giao dịch đã quyết toán</div>
        </div>
      </div>

      {/* Filter & Search Bar */}
      <div className="flex flex-col gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => setMethodFilter("ALL")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              methodFilter === "ALL"
                ? "bg-[#18B878] text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Tất cả ({payments.length})
          </button>
          <button
            type="button"
            onClick={() => setMethodFilter("VIETQR")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              methodFilter === "VIETQR"
                ? "bg-blue-600 text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            VietQR Tự động
          </button>
          <button
            type="button"
            onClick={() => setMethodFilter("BANK_TRANSFER")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              methodFilter === "BANK_TRANSFER"
                ? "bg-amber-500 text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Chuyển khoản thường
          </button>
          <button
            type="button"
            onClick={() => setMethodFilter("CASH")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              methodFilter === "CASH"
                ? "bg-emerald-600 text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Tiền mặt tại quầy
          </button>
        </div>

        <div className="relative w-full sm:w-72">
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="Tìm theo mã GD, số phòng, tên..."
            className="w-full rounded-xl border border-[#D5E5DD] py-2 pl-9 pr-3 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
          />
          <svg className="absolute left-3 top-2.5 h-4 w-4 text-[#8C9BA8]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
        </div>
      </div>

      {/* Ledger Table */}
      <div className="overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white shadow-sm">
        {loading ? (
          <div className="p-8 text-center text-sm text-[#60758A]">Đang tải dữ liệu sổ quỹ...</div>
        ) : filteredPayments.length === 0 ? (
          <div className="p-12 text-center">
            <p className="text-sm font-semibold text-[#102A43]">Không tìm thấy giao dịch nào</p>
          </div>
        ) : (
          <>
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-[#E1E9E6] bg-[#F8FAF9] text-[11px] font-bold uppercase tracking-wider text-[#60758A]">
                  <th className="py-3.5 px-4">Mã giao dịch / Hóa đơn</th>
                  <th className="py-3.5 px-4">Phòng & Cư dân</th>
                  <th className="py-3.5 px-4">Số tiền thu</th>
                  <th className="py-3.5 px-4">Hình thức thanh toán</th>
                  <th className="py-3.5 px-4">Thời gian thanh toán</th>
                  <th className="py-3.5 px-4">Xác nhận / Đối soát</th>
                  <th className="py-3.5 px-4 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#E1E9E6]">
                {paymentPage.items.map((p) => (
                  <tr key={p.id} className="transition-colors hover:bg-[#F4F8F6]/60">
                    <td className="py-3 px-4">
                      <div className="font-mono font-bold text-[#102A43]">{p.transactionRef}</div>
                      <div className="text-[11px] text-[#60758A]">{p.invoiceNo}</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-bold text-[#102A43]">Phòng {p.roomCode}</div>
                      <div className="text-[11px] text-[#60758A]">{p.residentName}</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="text-sm font-extrabold text-[#126B57]">
                        {p.amount.toLocaleString()} đ
                      </div>
                    </td>

                    <td className="py-3 px-4">
                      {p.paymentMethod === "VIETQR" ? (
                        <span className="inline-flex items-center gap-1 rounded bg-blue-50 px-2 py-0.5 text-[11px] font-bold text-blue-700">
                          VietQR (MB Bank)
                        </span>
                      ) : p.paymentMethod === "BANK_TRANSFER" ? (
                        <span className="inline-flex items-center gap-1 rounded bg-amber-50 px-2 py-0.5 text-[11px] font-bold text-amber-700">
                          Chuyển khoản thường
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1 rounded bg-emerald-50 px-2 py-0.5 text-[11px] font-bold text-emerald-700">
                          Tiền mặt quầy
                        </span>
                      )}
                    </td>

                    <td className="py-3 px-4">
                      <div className="text-[#102A43] font-medium">{p.paidAt}</div>
                    </td>

                    <td className="py-3 px-4">
                      {p.status === "SUCCESS" ? (
                        <div>
                          <span className="inline-flex items-center gap-1 rounded-full bg-emerald-50 px-2 py-0.5 text-[10px] font-bold text-emerald-700">
                            ✓ Đã đối soát
                          </span>
                          <div className="text-[10px] text-[#60758A] mt-0.5">{p.confirmedBy}</div>
                        </div>
                      ) : (
                        <span className="inline-flex items-center gap-1 rounded-full bg-amber-50 px-2 py-0.5 text-[10px] font-bold text-amber-700">
                          ⏳ Chờ xác nhận
                        </span>
                      )}
                    </td>

                    <td className="py-3 px-4 text-right">
                      {p.status === "PENDING" && (
                        <button
                          type="button"
                          onClick={() => handleConfirmPending(p.id)}
                          className="rounded-lg bg-[#18B878] px-3 py-1.5 text-[11px] font-bold text-white transition-all hover:bg-[#15a26a]"
                        >
                          Xác nhận khớp tiền
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination state={paymentPage} unit="giao dịch" />
          </>
        )}
      </div>

      {/* Bank Config Modal */}
      {isBankConfigOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in">
            <h3 className="text-lg font-bold text-[#102A43]">Cấu hình Tài khoản VietQR</h3>
            <p className="mt-1 text-xs text-[#60758A]">
              Tài khoản này dùng để sinh mã QR thanh toán hóa đơn tự động cho cư dân
            </p>

            <div className="mt-4 space-y-3 text-xs">
              <div>
                <label className="text-xs font-bold text-[#102A43]">Ngân hàng thụ hưởng</label>
                <input
                  type="text"
                  value={bankConfig.bankName}
                  onChange={(e) => setBankConfig({ ...bankConfig, bankName: e.target.value })}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Số tài khoản ngân hàng</label>
                <input
                  type="text"
                  value={bankConfig.accountNumber}
                  onChange={(e) => setBankConfig({ ...bankConfig, accountNumber: e.target.value })}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs font-mono font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Tên chủ tài khoản</label>
                <input
                  type="text"
                  value={bankConfig.accountName}
                  onChange={(e) => setBankConfig({ ...bankConfig, accountName: e.target.value })}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Cú pháp nội dung chuyển khoản tự động</label>
                <input
                  type="text"
                  value={bankConfig.memoTemplate}
                  onChange={(e) => setBankConfig({ ...bankConfig, memoTemplate: e.target.value })}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs font-mono text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
                <span className="text-[10px] text-[#60758A]">
                  Hệ thống dùng cú pháp này để gạch nợ tự động qua Webhook Napas.
                </span>
              </div>
            </div>

            <div className="mt-5 flex justify-end gap-3">
              <button
                type="button"
                onClick={() => setIsBankConfigOpen(false)}
                className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
              >
                Đóng
              </button>
              <button
                type="button"
                onClick={() => setIsBankConfigOpen(false)}
                className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a]"
              >
                Lưu cấu hình
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Record Cash Modal */}
      {isCashModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in">
            <h3 className="text-lg font-bold text-[#102A43]">Ghi nhận Thu Tiền mặt</h3>
            <p className="mt-1 text-xs text-[#60758A]">Lập phiếu thu tiền mặt trực tiếp tại quầy quản lý</p>

            <form onSubmit={handleRecordCash} className="mt-4 space-y-3">
              <div>
                <label className="text-xs font-bold text-[#102A43]">Số phòng</label>
                <input
                  type="text"
                  required
                  value={cashRoom}
                  onChange={(e) => setCashRoom(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Tên cư dân nộp</label>
                <input
                  type="text"
                  required
                  value={cashName}
                  onChange={(e) => setCashName(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Số tiền thực thu (VNĐ)</label>
                <input
                  type="number"
                  required
                  value={cashAmount}
                  onChange={(e) => setCashAmount(Number(e.target.value))}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Ghi chú thu</label>
                <input
                  type="text"
                  value={cashNote}
                  onChange={(e) => setCashNote(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="flex justify-end gap-3 pt-3 border-t border-[#E1E9E6]">
                <button
                  type="button"
                  onClick={() => setIsCashModalOpen(false)}
                  className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a]"
                >
                  Ghi sổ & Hoàn tất
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
