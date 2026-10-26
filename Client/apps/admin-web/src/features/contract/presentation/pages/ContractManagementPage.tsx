import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import type { ContractStatus, RentalContractItem } from "../../domain/entities/contract";
import { fetchContracts } from "../../data/datasources/contractApi";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";

export function ContractManagementPage() {
  const [contracts, setContracts] = useState<RentalContractItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [searchQuery, setSearchQuery] = useState("");
  const [statusFilter, setStatusFilter] = useState<"ALL" | ContractStatus>("ALL");

  // Modals
  const [selectedContract, setSelectedContract] = useState<RentalContractItem | null>(null);
  const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);
  const [renewTarget, setRenewTarget] = useState<RentalContractItem | null>(null);

  // Form State
  const [newNo, setNewNo] = useState(`HDT-${new Date().getFullYear()}/DN-${Math.floor(100 + Math.random() * 900)}`);
  const [newMiniHouse, setNewMiniHouse] = useState("Nhà trọ Hải Châu Đà Nẵng");
  const [newRoomCode, setNewRoomCode] = useState("103");
  const [newResidentName, setNewResidentName] = useState("");
  const [newResidentPhone, setNewResidentPhone] = useState("");
  const [newResidentCccd, setNewResidentCccd] = useState("");
  const [newStartDate, setNewStartDate] = useState(new Date().toISOString().split("T")[0]);
  const [newEndDate, setNewEndDate] = useState("2027-10-01");
  const [newRent, setNewRent] = useState(350);
  const [newDeposit, setNewDeposit] = useState(350);
  const [newDueDay, setNewDueDay] = useState(5);

  useEffect(() => {
    fetchContracts().then((data) => {
      setContracts(data);
      setLoading(false);
    });
  }, []);

  const filteredContracts = contracts.filter((c) => {
    const matchesSearch =
      c.contractNo.toLowerCase().includes(searchQuery.toLowerCase()) ||
      c.residentName.toLowerCase().includes(searchQuery.toLowerCase()) ||
      c.roomCode.toLowerCase().includes(searchQuery.toLowerCase()) ||
      c.residentPhone.includes(searchQuery);

    const matchesStatus = statusFilter === "ALL" || c.status === statusFilter;
    return matchesSearch && matchesStatus;
  });
  const contractPage = usePagination(filteredContracts, 20);

  const activeContracts = contracts.filter((c) => c.status === "ACTIVE" || c.status === "EXPIRING_SOON");
  const expiringSoon = contracts.filter((c) => c.status === "EXPIRING_SOON");
  const totalDeposit = contracts
    .filter((c) => c.status === "ACTIVE" || c.status === "EXPIRING_SOON")
    .reduce((sum, c) => sum + c.depositAmount, 0);

  const handleCreateContract = (e: React.FormEvent) => {
    e.preventDefault();
    if (!newResidentName || !newResidentPhone || !newResidentCccd) return;

    const newContract: RentalContractItem = {
      id: `ct-${Date.now()}`,
      contractNo: newNo,
      miniHouseId: "mh-001",
      miniHouseName: newMiniHouse,
      roomId: `r-${newRoomCode}`,
      roomCode: newRoomCode,
      residentId: `res-${Date.now()}`,
      residentName: newResidentName,
      residentPhone: newResidentPhone,
      residentCccd: newResidentCccd,
      startDate: newStartDate,
      endDate: newEndDate,
      monthlyRent: newRent,
      depositAmount: newDeposit,
      paymentDueDay: newDueDay,
      status: "ACTIVE",
      signedDate: new Date().toISOString().split("T")[0],
      termsSummary: `Hợp đồng thuê phòng ${newRoomCode} thời hạn đến ${newEndDate}; cọc $${newDeposit}; thanh toán ngày ${newDueDay} hàng tháng.`,
    };

    setContracts([newContract, ...contracts]);
    setIsCreateModalOpen(false);
    // Reset
    setNewResidentName("");
    setNewResidentPhone("");
    setNewResidentCccd("");
  };

  const handleRenew = (months: number) => {
    if (!renewTarget) return;
    const currentEnd = new Date(renewTarget.endDate);
    currentEnd.setMonth(currentEnd.getMonth() + months);
    const newEndStr = currentEnd.toISOString().split("T")[0];

    const updated = contracts.map((c) => {
      if (c.id === renewTarget.id) {
        return {
          ...c,
          endDate: newEndStr,
          status: "ACTIVE" as ContractStatus,
        };
      }
      return c;
    });

    setContracts(updated);
    setRenewTarget(null);
  };

  return (
    <div className="space-y-6">
      {/* Top Banner */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-[#18B878]">
            <span>Hợp đồng & Pháp lý</span>
            <span>•</span>
            <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[#126B57]">FE-22</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">
            Quản lý Hợp đồng Thuê Nhà
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Hợp đồng thuê điện tử, theo dõi quỹ tiền cọc bảo chứng, gia hạn định kỳ và ngày đóng tiền hàng tháng.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Link
            to="/residents"
            className="inline-flex items-center gap-2 rounded-xl border border-[#D5E5DD] bg-white px-4 py-2.5 text-xs font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
          >
            <svg className="h-4 w-4 text-[#126B57]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0zm6 3a2 2 0 11-4 0 2 2 0 014 0zM7 10a2 2 0 11-4 0 2 2 0 014 0z" />
            </svg>
            Cư dân (FE-05)
          </Link>
          <button
            type="button"
            onClick={() => setIsCreateModalOpen(true)}
            className="inline-flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#15a26a]"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
            </svg>
            Tạo Hợp đồng Mới
          </button>
        </div>
      </div>

      {/* KPI Statistic Cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Hợp đồng hiệu lực</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#DDF5EA] text-[#126B57]">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-[#102A43]">{activeContracts.length}</div>
          <div className="mt-1 text-xs text-[#60758A]">Hợp đồng đang có giá trị</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Sắp hết hạn (≤ 60 ngày)</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-amber-50 text-amber-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-amber-700">{expiringSoon.length}</div>
          <div className="mt-1 text-xs text-[#60758A]">Cần liên hệ gia hạn hoặc chốt trả phòng</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tổng quỹ cọc bảo chứng</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-blue-50 text-blue-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M17 9V7a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2m2 4h10a2 2 0 002-2v-6a2 2 0 00-2-2H9a2 2 0 00-2 2v6a2 2 0 002 2zm7-5a2 2 0 11-4 0 2 2 0 014 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-blue-700">${totalDeposit.toLocaleString()}</div>
          <div className="mt-1 text-xs text-[#60758A]">Được giữ bảo chứng an toàn</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Ký điện tử SmartLiving</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-purple-50 text-purple-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15.232 5.232l3.536 3.536m-2.036-5.036a2.5 2.5 0 113.536 3.536L6.5 21.036H3v-3.572L16.732 3.732z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-purple-700">100%</div>
          <div className="mt-1 text-xs text-[#60758A]">Có giá trị pháp lý minh bạch</div>
        </div>
      </div>

      {/* Filter Toolbar */}
      <div className="flex flex-col gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-2">
          <button
            type="button"
            onClick={() => setStatusFilter("ALL")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              statusFilter === "ALL"
                ? "bg-[#18B878] text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Tất cả ({contracts.length})
          </button>
          <button
            type="button"
            onClick={() => setStatusFilter("ACTIVE")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              statusFilter === "ACTIVE"
                ? "bg-[#18B878] text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Đang hiệu lực
          </button>
          <button
            type="button"
            onClick={() => setStatusFilter("EXPIRING_SOON")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              statusFilter === "EXPIRING_SOON"
                ? "bg-amber-500 text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Sắp hết hạn ({expiringSoon.length})
          </button>
        </div>

        <div className="relative w-full sm:w-80">
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="Tìm theo số HĐ, tên cư dân, số phòng..."
            className="w-full rounded-xl border border-[#D5E5DD] py-2 pl-9 pr-3 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
          />
          <svg className="absolute left-3 top-2.5 h-4 w-4 text-[#8C9BA8]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
        </div>
      </div>

      {/* Contracts Table */}
      <div className="overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white shadow-sm">
        {loading ? (
          <div className="p-8 text-center text-sm text-[#60758A]">Đang tải hợp đồng...</div>
        ) : filteredContracts.length === 0 ? (
          <div className="p-12 text-center">
            <p className="text-sm font-semibold text-[#102A43]">Không tìm thấy hợp đồng phù hợp</p>
            <p className="mt-1 text-xs text-[#60758A]">Thử tìm kiếm với số hợp đồng hoặc tên người thuê khác.</p>
          </div>
        ) : (
          <>
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-[#E1E9E6] bg-[#F8FAF9] text-[11px] font-bold uppercase tracking-wider text-[#60758A]">
                  <th className="py-3.5 px-4">Số Hợp đồng</th>
                  <th className="py-3.5 px-4">Phòng & Vị trí</th>
                  <th className="py-3.5 px-4">Bên thuê (Cư dân)</th>
                  <th className="py-3.5 px-4">Thời hạn thuê</th>
                  <th className="py-3.5 px-4">Tiền thuê & Tiền cọc</th>
                  <th className="py-3.5 px-4">Trạng thái</th>
                  <th className="py-3.5 px-4 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#E1E9E6]">
                {contractPage.items.map((c) => (
                  <tr key={c.id} className="transition-colors hover:bg-[#F4F8F6]/60">
                    <td className="py-3 px-4">
                      <div className="font-mono font-bold text-[#102A43]">{c.contractNo}</div>
                      <div className="text-[11px] text-[#60758A]">Ký: {c.signedDate}</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-bold text-[#102A43]">Phòng {c.roomCode}</div>
                      <div className="text-[11px] text-[#60758A]">{c.miniHouseName}</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-bold text-[#102A43]">{c.residentName}</div>
                      <div className="text-[11px] text-[#60758A]">
                        {c.residentPhone} • CCCD: {c.residentCccd}
                      </div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-semibold text-[#102A43]">
                        {c.startDate} → {c.endDate}
                      </div>
                      <div className="text-[11px] text-[#126B57]">Hạn đóng tiền: ngày {c.paymentDueDay} hàng tháng</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-bold text-[#102A43]">
                        ${c.monthlyRent} <span className="text-[11px] font-normal text-[#60758A]">/ tháng</span>
                      </div>
                      <div className="text-[11px] text-blue-700 font-semibold">
                        Cọc: ${c.depositAmount}
                      </div>
                    </td>

                    <td className="py-3 px-4">
                      {c.status === "ACTIVE" ? (
                        <span className="inline-flex items-center gap-1 rounded-full bg-emerald-50 px-2.5 py-1 text-[11px] font-semibold text-emerald-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-emerald-500"></span>
                          Hiệu lực
                        </span>
                      ) : c.status === "EXPIRING_SOON" ? (
                        <span className="inline-flex items-center gap-1 rounded-full bg-amber-50 px-2.5 py-1 text-[11px] font-semibold text-amber-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-amber-500"></span>
                          Sắp hết hạn
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1 rounded-full bg-slate-100 px-2.5 py-1 text-[11px] font-semibold text-slate-700">
                          Đã kết thúc
                        </span>
                      )}
                    </td>

                    <td className="py-3 px-4 text-right">
                      <div className="inline-flex items-center gap-1.5">
                        <button
                          type="button"
                          onClick={() => setSelectedContract(c)}
                          className="rounded-lg border border-[#D5E5DD] bg-white px-2.5 py-1.5 text-[11px] font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
                        >
                          Xem HĐ
                        </button>
                        <button
                          type="button"
                          onClick={() => setRenewTarget(c)}
                          className="rounded-lg bg-[#DDF5EA] px-2.5 py-1.5 text-[11px] font-bold text-[#126B57] transition-all hover:bg-[#c9efde]"
                        >
                          Gia hạn
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination state={contractPage} unit="hợp đồng" />
          </>
        )}
      </div>

      {/* Contract Detail & Digital Lease Modal */}
      {selectedContract && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-2xl rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in max-h-[90vh] overflow-y-auto">
            <div className="flex items-start justify-between border-b border-[#E1E9E6] pb-4">
              <div>
                <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[10px] font-bold text-[#126B57]">
                  HỢP ĐỒNG THUÊ ĐIỆN TỬ
                </span>
                <h3 className="mt-1 text-xl font-bold text-[#102A43]">{selectedContract.contractNo}</h3>
                <p className="text-xs text-[#60758A]">
                  Tòa nhà: {selectedContract.miniHouseName} • Phòng {selectedContract.roomCode}
                </p>
              </div>
              <button
                type="button"
                onClick={() => setSelectedContract(null)}
                className="rounded-full p-1.5 text-[#60758A] hover:bg-[#F4F8F6]"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <div className="mt-4 space-y-4 text-xs">
              <div className="grid grid-cols-2 gap-4">
                <div className="rounded-2xl border border-[#E1E9E6] bg-[#F8FAF9] p-4">
                  <h4 className="text-[11px] font-bold uppercase text-[#60758A]">BÊN CHO THUÊ (BÊN A)</h4>
                  <p className="mt-2 font-bold text-[#102A43]">Hệ thống Bất động sản SmartLiving</p>
                  <p className="text-[#60758A]">Hotline: 1900 8888</p>
                  <p className="text-[#60758A]">Đại diện quản lý nhà trọ</p>
                </div>

                <div className="rounded-2xl border border-[#E1E9E6] bg-[#F8FAF9] p-4">
                  <h4 className="text-[11px] font-bold uppercase text-[#60758A]">BÊN THUÊ (BÊN B)</h4>
                  <p className="mt-2 font-bold text-[#102A43]">{selectedContract.residentName}</p>
                  <p className="text-[#60758A]">Số CCCD: {selectedContract.residentCccd}</p>
                  <p className="text-[#60758A]">SĐT: {selectedContract.residentPhone}</p>
                </div>
              </div>

              <div className="rounded-2xl border border-emerald-100 bg-[#EEF7F2] p-4 space-y-2">
                <h4 className="text-xs font-bold uppercase tracking-wider text-[#126B57]">
                  Điều khoản Tài chính & Thanh toán
                </h4>
                <div className="grid grid-cols-3 gap-2 text-xs">
                  <div>
                    <span className="text-[#60758A]">Giá thuê hàng tháng:</span>
                    <p className="font-bold text-[#102A43]">${selectedContract.monthlyRent} / tháng</p>
                  </div>
                  <div>
                    <span className="text-[#60758A]">Tiền đặt cọc bảo chứng:</span>
                    <p className="font-bold text-blue-700">${selectedContract.depositAmount}</p>
                  </div>
                  <div>
                    <span className="text-[#60758A]">Hạn đóng tiền thuê:</span>
                    <p className="font-bold text-[#102A43]">Ngày {selectedContract.paymentDueDay} hàng tháng</p>
                  </div>
                </div>
              </div>

              <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4">
                <h4 className="text-xs font-bold text-[#102A43]">Tóm tắt Điều khoản cam kết</h4>
                <p className="mt-2 text-xs leading-relaxed text-[#60758A]">{selectedContract.termsSummary}</p>
                <div className="mt-3 flex items-center justify-between border-t border-slate-100 pt-3">
                  <div className="text-[11px] text-[#60758A]">
                    Ngày ký số: <b>{selectedContract.signedDate}</b>
                  </div>
                  <div className="inline-flex items-center gap-1.5 rounded-full bg-emerald-50 px-3 py-1 text-[11px] font-bold text-emerald-700">
                    <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 13l4 4L19 7" />
                    </svg>
                    Đã ký điện tử xác thực OTP
                  </div>
                </div>
              </div>
            </div>

            <div className="mt-6 flex justify-end gap-3">
              <button
                type="button"
                onClick={() => setSelectedContract(null)}
                className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
              >
                Đóng
              </button>
              <button
                type="button"
                onClick={() => alert("Tính năng tải bản in PDF hợp đồng đã sẵn sàng.")}
                className="rounded-xl bg-[#18B878] px-4 py-2 text-xs font-bold text-white hover:bg-[#15a26a]"
              >
                In / Tải Hợp đồng PDF
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Renew Modal */}
      {renewTarget && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in">
            <h3 className="text-lg font-bold text-[#102A43]">Gia hạn Hợp đồng</h3>
            <p className="mt-1 text-xs text-[#60758A]">
              Hợp đồng <b>{renewTarget.contractNo}</b> (Phòng {renewTarget.roomCode} - {renewTarget.residentName})
            </p>
            <p className="mt-2 text-xs text-[#60758A]">Ngày kết thúc hiện tại: {renewTarget.endDate}</p>

            <div className="mt-5 grid grid-cols-2 gap-3">
              <button
                type="button"
                onClick={() => handleRenew(6)}
                className="rounded-2xl border border-emerald-200 bg-[#EEF7F2] p-4 text-center hover:bg-[#DDF5EA] transition-all"
              >
                <div className="text-base font-bold text-[#126B57]">+ 6 Tháng</div>
                <div className="text-[11px] text-[#60758A]">Gia hạn nửa năm</div>
              </button>

              <button
                type="button"
                onClick={() => handleRenew(12)}
                className="rounded-2xl border border-emerald-200 bg-[#EEF7F2] p-4 text-center hover:bg-[#DDF5EA] transition-all"
              >
                <div className="text-base font-bold text-[#126B57]">+ 12 Tháng</div>
                <div className="text-[11px] text-[#60758A]">Gia hạn 1 năm</div>
              </button>
            </div>

            <div className="mt-5 flex justify-end">
              <button
                type="button"
                onClick={() => setRenewTarget(null)}
                className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
              >
                Hủy
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Create Contract Modal */}
      {isCreateModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-2xl rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in max-h-[90vh] overflow-y-auto">
            <div className="flex items-start justify-between border-b border-[#E1E9E6] pb-4">
              <div>
                <h3 className="text-lg font-bold text-[#102A43]">Soạn thảo Hợp đồng Thuê mới</h3>
                <p className="text-xs text-[#60758A]">Lập hợp đồng thuê điện tử kèm thông tin cọc và cam kết pháp lý</p>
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

            <form onSubmit={handleCreateContract} className="mt-4 space-y-4">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Mã số Hợp đồng *</label>
                  <input
                    type="text"
                    required
                    value={newNo}
                    onChange={(e) => setNewNo(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs font-mono font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Nhà trọ</label>
                  <select
                    value={newMiniHouse}
                    onChange={(e) => setNewMiniHouse(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  >
                    <option value="Nhà trọ Hải Châu Đà Nẵng">Nhà trọ Hải Châu Đà Nẵng</option>
                    <option value="Nhà trọ Bình Thạnh Sài Gòn">Nhà trọ Bình Thạnh Sài Gòn</option>
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-3 gap-3">
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Phòng thuê *</label>
                  <input
                    type="text"
                    required
                    value={newRoomCode}
                    onChange={(e) => setNewRoomCode(e.target.value)}
                    placeholder="VD: 103"
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Ngày bắt đầu</label>
                  <input
                    type="date"
                    value={newStartDate}
                    onChange={(e) => setNewStartDate(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Ngày kết thúc</label>
                  <input
                    type="date"
                    value={newEndDate}
                    onChange={(e) => setNewEndDate(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
              </div>

              <div className="grid grid-cols-3 gap-3">
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Họ tên người thuê *</label>
                  <input
                    type="text"
                    required
                    value={newResidentName}
                    onChange={(e) => setNewResidentName(e.target.value)}
                    placeholder="Tên cư dân"
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Số điện thoại *</label>
                  <input
                    type="tel"
                    required
                    value={newResidentPhone}
                    onChange={(e) => setNewResidentPhone(e.target.value)}
                    placeholder="SĐT"
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Số CCCD *</label>
                  <input
                    type="text"
                    required
                    value={newResidentCccd}
                    onChange={(e) => setNewResidentCccd(e.target.value)}
                    placeholder="12 số căn cước"
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
              </div>

              <div className="rounded-2xl border border-emerald-200 bg-[#EEF7F2] p-4">
                <h4 className="text-xs font-bold uppercase tracking-wider text-[#126B57]">
                  Thông số Giá thuê & Tiền cọc
                </h4>
                <div className="mt-3 grid grid-cols-3 gap-3">
                  <div>
                    <label className="text-xs font-bold text-[#102A43]">Tiền thuê/tháng ($) *</label>
                    <input
                      type="number"
                      required
                      value={newRent}
                      onChange={(e) => setNewRent(Number(e.target.value))}
                      className="mt-1 w-full rounded-xl border border-[#D5E5DD] bg-white p-2.5 text-xs font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                    />
                  </div>
                  <div>
                    <label className="text-xs font-bold text-[#102A43]">Tiền đặt cọc ($) *</label>
                    <input
                      type="number"
                      required
                      value={newDeposit}
                      onChange={(e) => setNewDeposit(Number(e.target.value))}
                      className="mt-1 w-full rounded-xl border border-[#D5E5DD] bg-white p-2.5 text-xs font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                    />
                  </div>
                  <div>
                    <label className="text-xs font-bold text-[#102A43]">Ngày đóng hàng tháng</label>
                    <input
                      type="number"
                      min={1}
                      max={28}
                      value={newDueDay}
                      onChange={(e) => setNewDueDay(Number(e.target.value))}
                      className="mt-1 w-full rounded-xl border border-[#D5E5DD] bg-white p-2.5 text-xs font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                    />
                  </div>
                </div>
                <div className="mt-2 text-xs text-[#126B57]">
                  Tổng thanh toán ban đầu (1 tháng tiền nhà + 1 tháng cọc):{" "}
                  <b className="text-[#102A43]">${newRent + newDeposit}</b>
                </div>
              </div>

              <div className="flex justify-end gap-3 pt-3 border-t border-[#E1E9E6]">
                <button
                  type="button"
                  onClick={() => setIsCreateModalOpen(false)}
                  className="rounded-xl border border-[#D5E5DD] px-4 py-2.5 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2.5 text-xs font-bold text-white shadow-sm hover:bg-[#15a26a]"
                >
                  Ký số & Phát hành Hợp đồng
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
