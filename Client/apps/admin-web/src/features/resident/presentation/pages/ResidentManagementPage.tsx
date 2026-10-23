import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import type { ResidentItem, ResidentStatus, TemporaryResidenceStatus } from "../../domain/entities/resident";
import { fetchResidents } from "../../data/datasources/residentApi";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";

export function ResidentManagementPage() {
  const [residents, setResidents] = useState<ResidentItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [searchQuery, setSearchQuery] = useState("");
  const [propertyFilter, setPropertyFilter] = useState("ALL");
  const [statusFilter, setStatusFilter] = useState<"ALL" | ResidentStatus>("ALL");
  const [tempFilter, setTempFilter] = useState<"ALL" | TemporaryResidenceStatus>("ALL");

  // Modals state
  const [selectedResident, setSelectedResident] = useState<ResidentItem | null>(null);
  const [isAddModalOpen, setIsAddModalOpen] = useState(false);

  // Form state
  const [newFullName, setNewFullName] = useState("");
  const [newPhone, setNewPhone] = useState("");
  const [newEmail, setNewEmail] = useState("");
  const [newIdentityNo, setNewIdentityNo] = useState("");
  const [newDob, setNewDob] = useState("");
  const [newGender, setNewGender] = useState<"MALE" | "FEMALE">("MALE");
  const [newHometown, setNewHometown] = useState("");
  const [newMiniHouse, setNewMiniHouse] = useState("Nhà trọ Hải Châu Đà Nẵng");
  const [newRoomCode, setNewRoomCode] = useState("103");
  const [newEmergencyName, setNewEmergencyName] = useState("");
  const [newEmergencyPhone, setNewEmergencyPhone] = useState("");
  const [newEmergencyRel, setNewEmergencyRel] = useState("Bố/Mẹ");

  useEffect(() => {
    fetchResidents().then((data) => {
      setResidents(data);
      setLoading(false);
    });
  }, []);

  const filteredResidents = residents.filter((r) => {
    const matchesSearch =
      r.fullName.toLowerCase().includes(searchQuery.toLowerCase()) ||
      r.phone.includes(searchQuery) ||
      r.identityNo.includes(searchQuery) ||
      r.roomCode.toLowerCase().includes(searchQuery.toLowerCase());

    const matchesProp = propertyFilter === "ALL" || r.miniHouseName === propertyFilter;
    const matchesStatus = statusFilter === "ALL" || r.status === statusFilter;
    const matchesTemp = tempFilter === "ALL" || r.tempResidenceStatus === tempFilter;

    return matchesSearch && matchesProp && matchesStatus && matchesTemp;
  });
  const residentPage = usePagination(filteredResidents, 20);

  const totalResidents = residents.length;
  const verifiedCccd = residents.filter((r) => r.identityNo.length >= 9).length;
  const tempResidenceDone = residents.filter((r) => r.tempResidenceStatus === "COMPLETED").length;
  const activeResidents = residents.filter((r) => r.status === "ACTIVE").length;

  const handleCreateResident = (e: React.FormEvent) => {
    e.preventDefault();
    if (!newFullName || !newPhone || !newIdentityNo) return;

    const newRes: ResidentItem = {
      id: `res-${Date.now()}`,
      fullName: newFullName,
      phone: newPhone,
      email: newEmail || `${newPhone}@resident.smartliving.vn`,
      identityNo: newIdentityNo,
      dateOfBirth: newDob || "1998-01-01",
      gender: newGender,
      hometown: newHometown || "Việt Nam",
      miniHouseId: "mh-001",
      miniHouseName: newMiniHouse,
      roomId: `r-${newRoomCode}`,
      roomCode: newRoomCode,
      isRepresentative: false,
      startDate: new Date().toISOString().split("T")[0],
      emergencyContact: {
        name: newEmergencyName || "Người thân",
        phone: newEmergencyPhone || newPhone,
        relationship: newEmergencyRel,
      },
      tempResidenceStatus: "PENDING",
      status: "ACTIVE",
      avatarUrl: `https://images.unsplash.com/photo-1534528741775-53994a69daeb?auto=format&fit=crop&w=160&q=80`,
    };

    setResidents([newRes, ...residents]);
    setIsAddModalOpen(false);
    // Reset form
    setNewFullName("");
    setNewPhone("");
    setNewEmail("");
    setNewIdentityNo("");
    setNewDob("");
    setNewHometown("");
    setNewEmergencyName("");
    setNewEmergencyPhone("");
  };

  return (
    <div className="space-y-6">
      {/* Top Banner / Breadcrumb */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-[#18B878]">
            <span>Quản lý Tòa nhà & Phòng</span>
            <span>•</span>
            <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[#126B57]">FE-05</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">
            Danh sách Cư dân & Hồ sơ
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Quản lý danh bạ cư dân, người đại diện phòng, số CCCD và tiến độ khai báo tạm trú công an phường.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Link
            to="/contracts"
            className="inline-flex items-center gap-2 rounded-xl border border-[#D5E5DD] bg-white px-4 py-2.5 text-xs font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
          >
            <svg className="h-4 w-4 text-[#126B57]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
            </svg>
            Xem Hợp đồng (FE-22)
          </Link>
          <button
            type="button"
            onClick={() => setIsAddModalOpen(true)}
            className="inline-flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#15a26a]"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
            </svg>
            Thêm Cư dân Mới
          </button>
        </div>
      </div>

      {/* KPI Statistic Cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tổng cư dân</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#DDF5EA] text-[#126B57]">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0zm6 3a2 2 0 11-4 0 2 2 0 014 0zM7 10a2 2 0 11-4 0 2 2 0 014 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-[#102A43]">{totalResidents}</div>
          <div className="mt-1 text-xs text-[#60758A]">Đang lưu trú trên hệ thống</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Đang hoạt động</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-emerald-50 text-emerald-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-emerald-700">{activeResidents}</div>
          <div className="mt-1 text-xs text-[#60758A]">Hợp đồng & phòng hợp lệ</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Đã định danh CCCD</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-blue-50 text-blue-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10 6H5a2 2 0 00-2 2v9a2 2 0 002 2h14a2 2 0 002-2V8a2 2 0 00-2-2h-5m-4 0V5a2 2 0 114 0v1m-4 0a2 2 0 104 0m-5 8a2 2 0 100-4 2 2 0 000 4zm0 0c1.306 0 2.417.835 2.83 2M9 14a3.001 3.001 0 00-2.83 2M15 11h3m-3 4h2" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-blue-700">{verifiedCccd}</div>
          <div className="mt-1 text-xs text-[#60758A]">100% hồ sơ có căn cước</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tạm trú hoàn thành</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-purple-50 text-purple-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-purple-700">{tempResidenceDone} / {totalResidents}</div>
          <div className="mt-1 text-xs text-[#60758A]">Khai báo cổng Dịch vụ công</div>
        </div>
      </div>

      {/* Filter Toolbar */}
      <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm">
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <div>
            <label className="text-[11px] font-bold uppercase tracking-wider text-[#60758A]">Tìm kiếm nhanh</label>
            <div className="relative mt-1">
              <input
                type="text"
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
                placeholder="Tên, số điện thoại, CCCD, số phòng..."
                className="w-full rounded-xl border border-[#D5E5DD] py-2 pl-9 pr-3 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
              />
              <svg className="absolute left-3 top-2.5 h-4 w-4 text-[#8C9BA8]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
              </svg>
            </div>
          </div>

          <div>
            <label className="text-[11px] font-bold uppercase tracking-wider text-[#60758A]">Nhà trọ</label>
            <select
              value={propertyFilter}
              onChange={(e) => setPropertyFilter(e.target.value)}
              className="mt-1 w-full rounded-xl border border-[#D5E5DD] py-2 px-3 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
            >
              <option value="ALL">Tất cả nhà trọ</option>
              <option value="Nhà trọ Hải Châu Đà Nẵng">Nhà trọ Hải Châu Đà Nẵng</option>
              <option value="Nhà trọ Bình Thạnh Sài Gòn">Nhà trọ Bình Thạnh Sài Gòn</option>
            </select>
          </div>

          <div>
            <label className="text-[11px] font-bold uppercase tracking-wider text-[#60758A]">Trạng thái</label>
            <select
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value as any)}
              className="mt-1 w-full rounded-xl border border-[#D5E5DD] py-2 px-3 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
            >
              <option value="ALL">Tất cả trạng thái</option>
              <option value="ACTIVE">Hoạt động (ACTIVE)</option>
              <option value="PENDING_VERIFICATION">Chờ xác thực</option>
              <option value="INACTIVE">Đã rời đi</option>
            </select>
          </div>

          <div>
            <label className="text-[11px] font-bold uppercase tracking-wider text-[#60758A]">Khai báo tạm trú</label>
            <select
              value={tempFilter}
              onChange={(e) => setTempFilter(e.target.value as any)}
              className="mt-1 w-full rounded-xl border border-[#D5E5DD] py-2 px-3 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
            >
              <option value="ALL">Tất cả tiến độ</option>
              <option value="COMPLETED">Đã hoàn thành</option>
              <option value="PENDING">Đang xử lý</option>
            </select>
          </div>
        </div>
      </div>

      {/* Residents Table */}
      <div className="overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white shadow-sm">
        {loading ? (
          <div className="p-8 text-center text-sm text-[#60758A]">Đang tải danh sách cư dân...</div>
        ) : filteredResidents.length === 0 ? (
          <div className="p-12 text-center">
            <p className="text-sm font-semibold text-[#102A43]">Không tìm thấy cư dân phù hợp</p>
            <p className="mt-1 text-xs text-[#60758A]">Vui lòng thử từ khóa tìm kiếm hoặc bộ lọc khác.</p>
          </div>
        ) : (
          <>
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-[#E1E9E6] bg-[#F8FAF9] text-[11px] font-bold uppercase tracking-wider text-[#60758A]">
                  <th className="py-3.5 px-4">Cư dân</th>
                  <th className="py-3.5 px-4">Vị trí phòng</th>
                  <th className="py-3.5 px-4">Liên hệ</th>
                  <th className="py-3.5 px-4">CCCD / Định danh</th>
                  <th className="py-3.5 px-4">Tạm trú công an</th>
                  <th className="py-3.5 px-4">Trạng thái</th>
                  <th className="py-3.5 px-4 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#E1E9E6]">
                {residentPage.items.map((r) => (
                  <tr key={r.id} className="transition-colors hover:bg-[#F4F8F6]/60">
                    <td className="py-3 px-4">
                      <div className="flex items-center gap-3">
                        <img
                          src={r.avatarUrl || "https://images.unsplash.com/photo-1535713875002-d1d0cf377fde?auto=format&fit=crop&w=160&q=80"}
                          alt={r.fullName}
                          className="h-9 w-9 rounded-full object-cover border border-[#D5E5DD]"
                        />
                        <div>
                          <div className="flex items-center gap-1.5 font-bold text-[#102A43]">
                            <span>{r.fullName}</span>
                            {r.isRepresentative && (
                              <span className="rounded bg-[#DDF5EA] px-1.5 py-0.5 text-[10px] font-bold text-[#126B57]">
                                Trưởng phòng
                              </span>
                            )}
                          </div>
                          <div className="text-[11px] text-[#60758A]">Quê quán: {r.hometown}</div>
                        </div>
                      </div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-semibold text-[#102A43]">Phòng {r.roomCode}</div>
                      <div className="text-[11px] text-[#60758A]">{r.miniHouseName}</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-medium text-[#102A43]">{r.phone}</div>
                      <div className="text-[11px] text-[#60758A]">{r.email}</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-mono text-xs font-semibold text-[#102A43]">{r.identityNo}</div>
                      <div className="text-[11px] text-[#60758A]">Sinh: {r.dateOfBirth}</div>
                    </td>

                    <td className="py-3 px-4">
                      {r.tempResidenceStatus === "COMPLETED" ? (
                        <span className="inline-flex items-center gap-1 rounded-full bg-emerald-50 px-2.5 py-1 text-[11px] font-semibold text-emerald-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-emerald-500"></span>
                          Đã khai báo
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1 rounded-full bg-amber-50 px-2.5 py-1 text-[11px] font-semibold text-amber-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-amber-500"></span>
                          Đang chờ nộp
                        </span>
                      )}
                    </td>

                    <td className="py-3 px-4">
                      {r.status === "ACTIVE" ? (
                        <span className="inline-flex rounded-md bg-[#DDF5EA] px-2 py-0.5 text-[11px] font-bold text-[#126B57]">
                          Hoạt động
                        </span>
                      ) : (
                        <span className="inline-flex rounded-md bg-yellow-100 px-2 py-0.5 text-[11px] font-bold text-yellow-800">
                          Chờ duyệt
                        </span>
                      )}
                    </td>

                    <td className="py-3 px-4 text-right">
                      <div className="inline-flex items-center gap-1.5">
                        <button
                          type="button"
                          onClick={() => setSelectedResident(r)}
                          className="rounded-lg border border-[#D5E5DD] bg-white px-2.5 py-1.5 text-[11px] font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
                        >
                          Hồ sơ
                        </button>
                        <Link
                          to="/contracts"
                          className="rounded-lg bg-[#DDF5EA] px-2.5 py-1.5 text-[11px] font-bold text-[#126B57] transition-all hover:bg-[#c9efde]"
                        >
                          Hợp đồng
                        </Link>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination state={residentPage} unit="cư dân" />
          </>
        )}
      </div>

      {/* Resident Detail Modal */}
      {selectedResident && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-xl rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in">
            <div className="flex items-start justify-between border-b border-[#E1E9E6] pb-4">
              <div className="flex items-center gap-3">
                <img
                  src={selectedResident.avatarUrl || "https://images.unsplash.com/photo-1535713875002-d1d0cf377fde?auto=format&fit=crop&w=160&q=80"}
                  alt={selectedResident.fullName}
                  className="h-14 w-14 rounded-2xl object-cover border border-[#D5E5DD]"
                />
                <div>
                  <h3 className="text-lg font-bold text-[#102A43]">{selectedResident.fullName}</h3>
                  <p className="text-xs text-[#60758A]">
                    {selectedResident.miniHouseName} • Phòng {selectedResident.roomCode}
                  </p>
                </div>
              </div>
              <button
                type="button"
                onClick={() => setSelectedResident(null)}
                className="rounded-full p-1.5 text-[#60758A] hover:bg-[#F4F8F6]"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <div className="mt-4 grid grid-cols-2 gap-4 text-xs">
              <div className="rounded-xl bg-[#F8FAF9] p-3 border border-[#E1E9E6]">
                <div className="text-[11px] font-bold uppercase text-[#60758A]">Số CCCD / Mã định danh</div>
                <div className="mt-1 font-mono font-bold text-[#102A43]">{selectedResident.identityNo}</div>
              </div>

              <div className="rounded-xl bg-[#F8FAF9] p-3 border border-[#E1E9E6]">
                <div className="text-[11px] font-bold uppercase text-[#60758A]">Số điện thoại</div>
                <div className="mt-1 font-bold text-[#102A43]">{selectedResident.phone}</div>
              </div>

              <div className="rounded-xl bg-[#F8FAF9] p-3 border border-[#E1E9E6]">
                <div className="text-[11px] font-bold uppercase text-[#60758A]">Email liên lạc</div>
                <div className="mt-1 font-medium text-[#102A43]">{selectedResident.email}</div>
              </div>

              <div className="rounded-xl bg-[#F8FAF9] p-3 border border-[#E1E9E6]">
                <div className="text-[11px] font-bold uppercase text-[#60758A]">Ngày sinh & Quê quán</div>
                <div className="mt-1 font-medium text-[#102A43]">
                  {selectedResident.dateOfBirth} ({selectedResident.hometown})
                </div>
              </div>
            </div>

            <div className="mt-4 rounded-xl border border-amber-100 bg-amber-50/60 p-4">
              <div className="text-xs font-bold text-amber-900">Liên hệ khẩn cấp (Emergency Contact)</div>
              <div className="mt-2 grid grid-cols-3 gap-2 text-xs">
                <div>
                  <span className="text-[11px] text-amber-700">Họ và tên:</span>
                  <p className="font-bold text-amber-950">{selectedResident.emergencyContact.name}</p>
                </div>
                <div>
                  <span className="text-[11px] text-amber-700">Quan hệ:</span>
                  <p className="font-bold text-amber-950">{selectedResident.emergencyContact.relationship}</p>
                </div>
                <div>
                  <span className="text-[11px] text-amber-700">Điện thoại:</span>
                  <p className="font-bold text-amber-950">{selectedResident.emergencyContact.phone}</p>
                </div>
              </div>
            </div>

            <div className="mt-6 flex justify-end gap-3">
              <button
                type="button"
                onClick={() => setSelectedResident(null)}
                className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
              >
                Đóng
              </button>
              <Link
                to="/contracts"
                className="rounded-xl bg-[#18B878] px-4 py-2 text-xs font-bold text-white hover:bg-[#15a26a]"
              >
                Mở Hợp đồng Thuê
              </Link>
            </div>
          </div>
        </div>
      )}

      {/* Add Resident Modal */}
      {isAddModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-2xl rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in max-h-[90vh] overflow-y-auto">
            <div className="flex items-start justify-between border-b border-[#E1E9E6] pb-4">
              <div>
                <h3 className="text-lg font-bold text-[#102A43]">Đăng ký Cư dân mới</h3>
                <p className="text-xs text-[#60758A]">Nhập thông tin cá nhân và xếp phòng lưu trú theo chuẩn FE-05</p>
              </div>
              <button
                type="button"
                onClick={() => setIsAddModalOpen(false)}
                className="rounded-full p-1.5 text-[#60758A] hover:bg-[#F4F8F6]"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <form onSubmit={handleCreateResident} className="mt-5 space-y-4">
              <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Họ và tên cư dân *</label>
                  <input
                    type="text"
                    required
                    value={newFullName}
                    onChange={(e) => setNewFullName(e.target.value)}
                    placeholder="VD: Nguyễn Văn An"
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>

                <div>
                  <label className="text-xs font-bold text-[#102A43]">Số CCCD / Hộ chiếu *</label>
                  <input
                    type="text"
                    required
                    value={newIdentityNo}
                    onChange={(e) => setNewIdentityNo(e.target.value)}
                    placeholder="12 chữ số căn cước"
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>

                <div>
                  <label className="text-xs font-bold text-[#102A43]">Số điện thoại *</label>
                  <input
                    type="tel"
                    required
                    value={newPhone}
                    onChange={(e) => setNewPhone(e.target.value)}
                    placeholder="VD: 0905123456"
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>

                <div>
                  <label className="text-xs font-bold text-[#102A43]">Email</label>
                  <input
                    type="email"
                    value={newEmail}
                    onChange={(e) => setNewEmail(e.target.value)}
                    placeholder="cudan@gmail.com"
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>

                <div>
                  <label className="text-xs font-bold text-[#102A43]">Ngày sinh</label>
                  <input
                    type="date"
                    value={newDob}
                    onChange={(e) => setNewDob(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>

                <div>
                  <label className="text-xs font-bold text-[#102A43]">Quê quán</label>
                  <input
                    type="text"
                    value={newHometown}
                    onChange={(e) => setNewHometown(e.target.value)}
                    placeholder="Tỉnh / Thành phố"
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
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

                <div>
                  <label className="text-xs font-bold text-[#102A43]">Số phòng xếp vào</label>
                  <input
                    type="text"
                    value={newRoomCode}
                    onChange={(e) => setNewRoomCode(e.target.value)}
                    placeholder="VD: 103"
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
              </div>

              {/* Emergency Contact section */}
              <div className="border-t border-[#E1E9E6] pt-4">
                <h4 className="text-xs font-bold uppercase tracking-wider text-[#60758A]">
                  Thông tin Liên hệ Khẩn cấp
                </h4>
                <div className="mt-3 grid grid-cols-1 gap-3 sm:grid-cols-3">
                  <div>
                    <input
                      type="text"
                      value={newEmergencyName}
                      onChange={(e) => setNewEmergencyName(e.target.value)}
                      placeholder="Tên người thân"
                      className="w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                    />
                  </div>
                  <div>
                    <input
                      type="text"
                      value={newEmergencyRel}
                      onChange={(e) => setNewEmergencyRel(e.target.value)}
                      placeholder="Quan hệ (Bố, Mẹ...)"
                      className="w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                    />
                  </div>
                  <div>
                    <input
                      type="tel"
                      value={newEmergencyPhone}
                      onChange={(e) => setNewEmergencyPhone(e.target.value)}
                      placeholder="Số điện thoại"
                      className="w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                    />
                  </div>
                </div>
              </div>

              <div className="flex justify-end gap-3 pt-4 border-t border-[#E1E9E6]">
                <button
                  type="button"
                  onClick={() => setIsAddModalOpen(false)}
                  className="rounded-xl border border-[#D5E5DD] px-4 py-2.5 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2.5 text-xs font-bold text-white shadow-sm hover:bg-[#15a26a]"
                >
                  Lưu & Tạo Cư dân
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
