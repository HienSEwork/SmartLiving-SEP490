import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import type { InvoiceItem, InvoiceStatus } from "../../domain/entities/billing";
import { fetchInvoices } from "../../data/datasources/billingApi";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";

export function BillingInvoicesPage() {
  const [invoices, setInvoices] = useState<InvoiceItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [statusFilter, setStatusFilter] = useState<"ALL" | InvoiceStatus>("ALL");
  const [searchQuery, setSearchQuery] = useState("");

  // Modals
  const [selectedInvoice, setSelectedInvoice] = useState<InvoiceItem | null>(null);
  const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);
  const [vietQrTarget, setVietQrTarget] = useState<InvoiceItem | null>(null);

  // Create form state
  const [formRoom, setFormRoom] = useState("103");
  const [formName, setFormName] = useState("Hoàng Tuấn Anh");
  const [formRent, setFormRent] = useState(7800000);
  const [formElecKwh, setFormElecKwh] = useState(150);
  const [formWaterM3, setFormWaterM3] = useState(8);

  useEffect(() => {
    fetchInvoices().then((data) => {
      setInvoices(data);
      setLoading(false);
    });
  }, []);

  const totalBilled = invoices.reduce((sum, inv) => sum + inv.totalAmount, 0);
  const totalPaid = invoices.filter((i) => i.status === "PAID").reduce((sum, i) => sum + i.totalAmount, 0);
  const totalUnpaid = invoices.filter((i) => i.status === "UNPAID").reduce((sum, i) => sum + i.totalAmount, 0);
  const totalOverdue = invoices.filter((i) => i.status === "OVERDUE").reduce((sum, i) => sum + i.totalAmount, 0);

  const filteredInvoices = invoices.filter((inv) => {
    const matchesSearch =
      inv.invoiceNo.toLowerCase().includes(searchQuery.toLowerCase()) ||
      inv.roomCode.toLowerCase().includes(searchQuery.toLowerCase()) ||
      inv.residentName.toLowerCase().includes(searchQuery.toLowerCase());

    const matchesStatus = statusFilter === "ALL" || inv.status === statusFilter;
    return matchesSearch && matchesStatus;
  });
  const invoicePage = usePagination(filteredInvoices, 20);

  const handleCreateInvoice = (e: React.FormEvent) => {
    e.preventDefault();
    const elecAmount = formElecKwh * 3500;
    const waterAmount = formWaterM3 * 15000;
    const serviceFee = 150000;
    const wifiFee = 100000;
    const total = formRent + elecAmount + waterAmount + serviceFee + wifiFee;

    const newInv: InvoiceItem = {
      id: `inv-${Date.now()}`,
      invoiceNo: `INV-202610-${formRoom}`,
      roomId: `r-${formRoom}`,
      roomCode: formRoom,
      residentName: formName,
      residentPhone: "0905123999",
      periodMonth: "2026-10",
      rentAmount: formRent,
      electricityKwh: formElecKwh,
      electricityAmount: elecAmount,
      waterM3: formWaterM3,
      waterAmount: waterAmount,
      serviceFee,
      wifiFee,
      totalAmount: total,
      dueDate: "2026-10-05",
      status: "UNPAID",
    };

    setInvoices([newInv, ...invoices]);
    setIsCreateModalOpen(false);
  };

  const handleSimulatePayment = (inv: InvoiceItem) => {
    const updated = invoices.map((i) => {
      if (i.id === inv.id) {
        return {
          ...i,
          status: "PAID" as InvoiceStatus,
          paidDate: new Date().toISOString().split("T")[0],
          paymentMethod: "VIETQR",
        };
      }
      return i;
    });
    setInvoices(updated);
    setVietQrTarget(null);
  };

  return (
    <div className="space-y-6">
      {/* Top Banner */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-[#18B878]">
            <span>Tài chính & Thu phí</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">
            Quản lý Hóa đơn & Báo phí Hàng tháng
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Bảng kê tổng hợp tiền thuê phòng, điện, nước và phí dịch vụ; phát hành hóa đơn tự động và theo dõi công nợ.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Link
            to="/payments"
            className="inline-flex items-center gap-2 rounded-xl border border-[#D5E5DD] bg-white px-4 py-2.5 text-xs font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
          >
            <svg className="h-4 w-4 text-[#126B57]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8c-1.657 0-3 .895-3 2s1.343 2 3 2 3 .895 3 2-1.343 2-3 2m0-8c1.11 0 2.08.402 2.599 1M12 8V7m0 1v8m0 0v1m0-1c-1.11 0-2.08-.402-2.599-1M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
            Cổng VietQR
          </Link>
          <button
            type="button"
            onClick={() => setIsCreateModalOpen(true)}
            className="inline-flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#15a26a]"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
            </svg>
            Lập Hóa đơn Mới
          </button>
        </div>
      </div>

      {/* KPI Statistic Cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tổng phát hành kỳ này</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#DDF5EA] text-[#126B57]">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 14l6-6m-5.5.5h.01m4.99 5h.01M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16l4-2 4 2 4-2 4 2z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-2xl font-extrabold text-[#102A43]">{totalBilled.toLocaleString("vi-VN")} đ</div>
          <div className="mt-1 text-xs text-[#60758A]">{invoices.length} phòng đã tạo phiếu</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Đã thu thực tế</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-emerald-50 text-emerald-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-2xl font-extrabold text-emerald-700">{totalPaid.toLocaleString("vi-VN")} đ</div>
          <div className="mt-1 text-xs text-[#60758A]">
            Tỷ lệ thu hồi: <b>{Math.round((totalPaid / (totalBilled || 1)) * 100)}%</b>
          </div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Đang chờ thanh toán</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-amber-50 text-amber-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-2xl font-extrabold text-amber-700">{totalUnpaid.toLocaleString("vi-VN")} đ</div>
          <div className="mt-1 text-xs text-[#60758A]">Đang trong hạn thanh toán</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Quá hạn / Nợ đọng</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-rose-50 text-rose-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-2xl font-extrabold text-rose-700">{totalOverdue.toLocaleString("vi-VN")} đ</div>
          <div className="mt-1 text-xs text-[#60758A]">Cần gửi tin nhắn cảnh báo</div>
        </div>
      </div>

      {/* Filter & Search Toolbar */}
      <div className="flex flex-col gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => setStatusFilter("ALL")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              statusFilter === "ALL"
                ? "bg-[#18B878] text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Tất cả ({invoices.length})
          </button>
          <button
            type="button"
            onClick={() => setStatusFilter("PAID")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              statusFilter === "PAID"
                ? "bg-emerald-600 text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Đã thanh toán
          </button>
          <button
            type="button"
            onClick={() => setStatusFilter("UNPAID")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              statusFilter === "UNPAID"
                ? "bg-amber-500 text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Chưa thanh toán
          </button>
          <button
            type="button"
            onClick={() => setStatusFilter("OVERDUE")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              statusFilter === "OVERDUE"
                ? "bg-rose-600 text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Quá hạn
          </button>
        </div>

        <div className="relative w-full sm:w-72">
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="Tìm theo số HĐ, phòng, tên..."
            className="w-full rounded-xl border border-[#D5E5DD] py-2 pl-9 pr-3 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
          />
          <svg className="absolute left-3 top-2.5 h-4 w-4 text-[#8C9BA8]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
        </div>
      </div>

      {/* Invoices Table */}
      <div className="overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white shadow-sm">
        {loading ? (
          <div className="p-8 text-center text-sm text-[#60758A]">Đang tải dữ liệu hóa đơn...</div>
        ) : filteredInvoices.length === 0 ? (
          <div className="p-12 text-center">
            <p className="text-sm font-semibold text-[#102A43]">Không có hóa đơn phù hợp</p>
            <p className="mt-1 text-xs text-[#60758A]">Vui lòng thử bộ lọc hoặc từ khóa tìm kiếm khác.</p>
          </div>
        ) : (
          <>
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-[#E1E9E6] bg-[#F8FAF9] text-[11px] font-bold uppercase tracking-wider text-[#60758A]">
                  <th className="py-3.5 px-4">Số Hóa đơn</th>
                  <th className="py-3.5 px-4">Phòng & Cư dân</th>
                  <th className="py-3.5 px-4">Kỳ tháng</th>
                  <th className="py-3.5 px-4">Tiền thuê phòng</th>
                  <th className="py-3.5 px-4">Điện + Nước + Dịch vụ</th>
                  <th className="py-3.5 px-4">Tổng phải trả</th>
                  <th className="py-3.5 px-4">Trạng thái</th>
                  <th className="py-3.5 px-4 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#E1E9E6]">
                {invoicePage.items.map((inv) => (
                  <tr key={inv.id} className="transition-colors hover:bg-[#F4F8F6]/60">
                    <td className="py-3 px-4">
                      <div className="font-mono font-bold text-[#102A43]">{inv.invoiceNo}</div>
                      <div className="text-[11px] text-[#60758A]">Hạn: {inv.dueDate}</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-bold text-[#102A43]">Phòng {inv.roomCode}</div>
                      <div className="text-[11px] text-[#60758A]">{inv.residentName}</div>
                    </td>

                    <td className="py-3 px-4">
                      <span className="rounded bg-[#EEF7F2] px-2 py-0.5 font-semibold text-[#126B57]">
                        {inv.periodMonth}
                      </span>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-medium text-[#102A43]">{inv.rentAmount.toLocaleString("vi-VN")} đ</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-medium text-[#102A43]">
                        {(inv.electricityAmount + inv.waterAmount + inv.serviceFee + inv.wifiFee).toLocaleString("vi-VN")} đ
                      </div>
                      <div className="text-[10px] text-[#60758A]">
                        Điện {inv.electricityKwh}kWh • Nước {inv.waterM3}m³
                      </div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="text-sm font-extrabold text-[#102A43]">
                        {inv.totalAmount.toLocaleString("vi-VN")} đ
                      </div>
                    </td>

                    <td className="py-3 px-4">
                      {inv.status === "PAID" ? (
                        <span className="inline-flex items-center gap-1 rounded-full bg-emerald-50 px-2.5 py-1 text-[11px] font-semibold text-emerald-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-emerald-500"></span>
                          Đã thanh toán
                        </span>
                      ) : inv.status === "UNPAID" ? (
                        <span className="inline-flex items-center gap-1 rounded-full bg-amber-50 px-2.5 py-1 text-[11px] font-semibold text-amber-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-amber-500"></span>
                          Chưa thanh toán
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1 rounded-full bg-rose-50 px-2.5 py-1 text-[11px] font-semibold text-rose-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-rose-500"></span>
                          Quá hạn
                        </span>
                      )}
                    </td>

                    <td className="py-3 px-4 text-right">
                      <div className="inline-flex items-center gap-1.5">
                        <button
                          type="button"
                          onClick={() => setSelectedInvoice(inv)}
                          className="rounded-lg border border-[#D5E5DD] bg-white px-2.5 py-1.5 text-[11px] font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
                        >
                          Chi tiết
                        </button>
                        {inv.status !== "PAID" && (
                          <button
                            type="button"
                            onClick={() => setVietQrTarget(inv)}
                            className="rounded-lg bg-[#18B878] px-2.5 py-1.5 text-[11px] font-bold text-white transition-all hover:bg-[#15a26a]"
                          >
                            VietQR
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination state={invoicePage} unit="hoá đơn" />
          </>
        )}
      </div>

      {/* Itemized Invoice Details Modal */}
      {selectedInvoice && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-xl rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in max-h-[90vh] overflow-y-auto">
            <div className="flex items-start justify-between border-b border-[#E1E9E6] pb-4">
              <div>
                <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[10px] font-bold text-[#126B57]">
                  PHIẾU BÁO TIỀN NHÀ & DỊCH VỤ
                </span>
                <h3 className="mt-1 text-xl font-bold text-[#102A43]">{selectedInvoice.invoiceNo}</h3>
                <p className="text-xs text-[#60758A]">
                  Phòng {selectedInvoice.roomCode} • Cư dân: {selectedInvoice.residentName} (Kỳ {selectedInvoice.periodMonth})
                </p>
              </div>
              <button
                type="button"
                onClick={() => setSelectedInvoice(null)}
                className="rounded-full p-1.5 text-[#60758A] hover:bg-[#F4F8F6]"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <div className="mt-4 space-y-3 text-xs">
              <table className="w-full text-left border-collapse border border-[#E1E9E6] rounded-xl overflow-hidden">
                <thead className="bg-[#F8FAF9] text-[11px] font-bold uppercase text-[#60758A]">
                  <tr>
                    <th className="py-2.5 px-3">Khoản mục</th>
                    <th className="py-2.5 px-3">Số lượng / Chỉ số</th>
                    <th className="py-2.5 px-3 text-right">Đơn giá</th>
                    <th className="py-2.5 px-3 text-right">Thành tiền (VNĐ)</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#E1E9E6]">
                  <tr>
                    <td className="py-2.5 px-3 font-semibold text-[#102A43]">Tiền thuê căn hộ</td>
                    <td className="py-2.5 px-3 text-[#60758A]">1 tháng</td>
                    <td className="py-2.5 px-3 text-right text-[#60758A]">{selectedInvoice.rentAmount.toLocaleString("vi-VN")}</td>
                    <td className="py-2.5 px-3 text-right font-bold text-[#102A43]">
                      {selectedInvoice.rentAmount.toLocaleString("vi-VN")}
                    </td>
                  </tr>
                  <tr>
                    <td className="py-2.5 px-3 font-semibold text-[#102A43]">Tiền điện sinh hoạt</td>
                    <td className="py-2.5 px-3 text-[#60758A]">{selectedInvoice.electricityKwh} kWh</td>
                    <td className="py-2.5 px-3 text-right text-[#60758A]">3.500</td>
                    <td className="py-2.5 px-3 text-right font-bold text-[#102A43]">
                      {selectedInvoice.electricityAmount.toLocaleString("vi-VN")}
                    </td>
                  </tr>
                  <tr>
                    <td className="py-2.5 px-3 font-semibold text-[#102A43]">Tiền nước sạch</td>
                    <td className="py-2.5 px-3 text-[#60758A]">{selectedInvoice.waterM3} m³</td>
                    <td className="py-2.5 px-3 text-right text-[#60758A]">15.000</td>
                    <td className="py-2.5 px-3 text-right font-bold text-[#102A43]">
                      {selectedInvoice.waterAmount.toLocaleString("vi-VN")}
                    </td>
                  </tr>
                  <tr>
                    <td className="py-2.5 px-3 font-semibold text-[#102A43]">Phí quản lý & Vệ sinh rác</td>
                    <td className="py-2.5 px-3 text-[#60758A]">Định kỳ</td>
                    <td className="py-2.5 px-3 text-right text-[#60758A]">150.000</td>
                    <td className="py-2.5 px-3 text-right font-bold text-[#102A43]">
                      {selectedInvoice.serviceFee.toLocaleString("vi-VN")}
                    </td>
                  </tr>
                  <tr>
                    <td className="py-2.5 px-3 font-semibold text-[#102A43]">Internet cáp quang tốc độ cao</td>
                    <td className="py-2.5 px-3 text-[#60758A]">Gói tháng</td>
                    <td className="py-2.5 px-3 text-right text-[#60758A]">100.000</td>
                    <td className="py-2.5 px-3 text-right font-bold text-[#102A43]">
                      {selectedInvoice.wifiFee.toLocaleString("vi-VN")}
                    </td>
                  </tr>
                </tbody>
                <tfoot>
                  <tr className="bg-[#EEF7F2] font-bold text-[#126B57]">
                    <td colSpan={3} className="py-3 px-3 text-right text-xs">
                      TỔNG CỘNG PHẢI THANH TOÁN:
                    </td>
                    <td className="py-3 px-3 text-right text-base font-extrabold text-[#102A43]">
                      {selectedInvoice.totalAmount.toLocaleString("vi-VN")} đ
                    </td>
                  </tr>
                </tfoot>
              </table>

              <div className="rounded-xl border border-slate-200 bg-[#F8FAF9] p-3 text-xs space-y-1">
                <div className="flex justify-between">
                  <span className="text-[#60758A]">Hạn nộp:</span>
                  <span className="font-bold text-rose-700">{selectedInvoice.dueDate}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-[#60758A]">Trạng thái:</span>
                  <span className="font-bold text-[#102A43]">{selectedInvoice.status}</span>
                </div>
              </div>
            </div>

            <div className="mt-5 flex justify-end gap-3">
              <button
                type="button"
                onClick={() => setSelectedInvoice(null)}
                className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
              >
                Đóng
              </button>
              <button
                type="button"
                onClick={() => alert("Tính năng in phiếu báo tiền nhà đã sẵn sàng!")}
                className="rounded-xl border border-[#D5E5DD] bg-white px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
              >
                In Phiếu Thu
              </button>
              {selectedInvoice.status !== "PAID" && (
                <button
                  type="button"
                  onClick={() => {
                    setVietQrTarget(selectedInvoice);
                    setSelectedInvoice(null);
                  }}
                  className="rounded-xl bg-[#18B878] px-4 py-2 text-xs font-bold text-white hover:bg-[#15a26a]"
                >
                  Thanh toán qua VietQR
                </button>
              )}
            </div>
          </div>
        </div>
      )}

      {/* VietQR Quick Payment Modal */}
      {vietQrTarget && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in text-center">
            <h3 className="text-lg font-bold text-[#102A43]">Cổng Thanh toán VietQR</h3>
            <p className="mt-1 text-xs text-[#60758A]">
              Hóa đơn {vietQrTarget.invoiceNo} • Phòng {vietQrTarget.roomCode}
            </p>

            {/* Simulated VietQR Card */}
            <div className="mx-auto mt-4 max-w-xs rounded-2xl border-2 border-dashed border-[#18B878] bg-[#F4F8F6] p-5">
              <div className="flex items-center justify-between border-b border-slate-200 pb-2">
                <span className="font-extrabold text-blue-700 tracking-wider">VietQR | NAPAS 247</span>
                <span className="rounded bg-blue-100 px-2 py-0.5 text-[10px] font-bold text-blue-800">MB BANK</span>
              </div>

              {/* QR Image representation */}
              <div className="my-3 flex justify-center">
                <img
                  src={`https://api.qrserver.com/v1/create-qr-code/?size=180x180&data=2|99|0905123456|${vietQrTarget.totalAmount}|SL%20${vietQrTarget.roomCode}%20${vietQrTarget.periodMonth}`}
                  alt="VietQR Code"
                  className="h-44 w-44 rounded-xl border border-slate-200 bg-white p-2 shadow-sm"
                />
              </div>

              <div className="space-y-1 text-left text-xs">
                <div className="flex justify-between">
                  <span className="text-[#60758A]">Số tài khoản:</span>
                  <span className="font-mono font-bold text-[#102A43]">0905 123 456</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-[#60758A]">Chủ tài khoản:</span>
                  <span className="font-bold text-[#102A43]">SMARTLIVING RESIDENCE</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-[#60758A]">Số tiền:</span>
                  <span className="font-bold text-[#126B57]">{vietQrTarget.totalAmount.toLocaleString("vi-VN")} đ</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-[#60758A]">Nội dung CK:</span>
                  <span className="font-mono font-bold text-amber-900">
                    SL {vietQrTarget.roomCode} {vietQrTarget.periodMonth}
                  </span>
                </div>
              </div>
            </div>

            <div className="mt-5 flex justify-center gap-3">
              <button
                type="button"
                onClick={() => setVietQrTarget(null)}
                className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
              >
                Đóng
              </button>
              <button
                type="button"
                onClick={() => handleSimulatePayment(vietQrTarget)}
                className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white shadow-sm hover:bg-[#15a26a]"
              >
                ⚡ Giả lập Quét mã & Đã thanh toán
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Create Invoice Modal */}
      {isCreateModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-lg rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in max-h-[90vh] overflow-y-auto">
            <div className="flex items-start justify-between border-b border-[#E1E9E6] pb-4">
              <div>
                <h3 className="text-lg font-bold text-[#102A43]">Lập Hóa đơn Tiền nhà mới</h3>
                <p className="text-xs text-[#60758A]">Kỳ thanh toán Tháng 10 / 2026</p>
              </div>
              <button
                type="button"
                onClick={() => setIsCreateModalOpen(false)}
                className="rounded-full p-1.5 text-[#60758A] hover:bg-[#F4F8F6]"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <form onSubmit={handleCreateInvoice} className="mt-4 space-y-4">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Phòng lập hóa đơn *</label>
                  <select
                    value={formRoom}
                    onChange={(e) => setFormRoom(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  >
                    <option value="103">Phòng 103</option>
                    <option value="203">Phòng 203</option>
                    <option value="302">Phòng 302</option>
                  </select>
                </div>
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Tên cư dân nhận bill *</label>
                  <input
                    type="text"
                    required
                    value={formName}
                    onChange={(e) => setFormName(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Tiền thuê phòng (VNĐ) *</label>
                <input
                  type="number"
                  required
                  value={formRent}
                  onChange={(e) => setFormRent(Number(e.target.value))}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Số điện tiêu thụ (kWh)</label>
                  <input
                    type="number"
                    value={formElecKwh}
                    onChange={(e) => setFormElecKwh(Number(e.target.value))}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                  <span className="text-[10px] text-[#60758A]">{(formElecKwh * 3500).toLocaleString("vi-VN")} đ</span>
                </div>
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Số nước tiêu thụ (m³)</label>
                  <input
                    type="number"
                    value={formWaterM3}
                    onChange={(e) => setFormWaterM3(Number(e.target.value))}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                  <span className="text-[10px] text-[#60758A]">{(formWaterM3 * 15000).toLocaleString("vi-VN")} đ</span>
                </div>
              </div>

              <div className="rounded-2xl border border-emerald-200 bg-[#EEF7F2] p-4 text-xs">
                <div className="flex justify-between">
                  <span className="text-[#60758A]">Dịch vụ + WiFi:</span>
                  <span className="font-bold text-[#102A43]">250.000 đ</span>
                </div>
                <div className="flex justify-between border-t border-emerald-200 pt-2 mt-2">
                  <span className="font-bold text-[#126B57]">Ước tính tổng tiền:</span>
                  <span className="font-extrabold text-[#102A43]">
                    {(formRent + formElecKwh * 3500 + formWaterM3 * 15000 + 250000).toLocaleString("vi-VN")} đ
                  </span>
                </div>
              </div>

              <div className="flex justify-end gap-3 pt-3 border-t border-[#E1E9E6]">
                <button
                  type="button"
                  onClick={() => setIsCreateModalOpen(false)}
                  className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a]"
                >
                  Phát hành Hóa đơn
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
