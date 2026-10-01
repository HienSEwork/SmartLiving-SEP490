import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import type { TechnicianAvailability, TechnicianItem, TechnicianSpecialty } from "../../domain/entities/technician";
import { fetchTechnicians } from "../../data/datasources/technicianApi";

export function TechnicianRosterPage() {
  const [technicians, setTechnicians] = useState<TechnicianItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [isAddModalOpen, setIsAddModalOpen] = useState(false);

  // Form State
  const [newName, setNewName] = useState("");
  const [newPhone, setNewPhone] = useState("");
  const [newSpecialty, setNewSpecialty] = useState<TechnicianSpecialty>("HVAC");

  useEffect(() => {
    fetchTechnicians().then((data) => {
      setTechnicians(data);
      setLoading(false);
    });
  }, []);

  const availableCount = technicians.filter((t) => t.availability === "AVAILABLE").length;
  const onDutyCount = technicians.filter((t) => t.availability === "ON_DUTY").length;

  const handleToggleAvailability = (id: string) => {
    const updated = technicians.map((t) => {
      if (t.id === id) {
        const next: TechnicianAvailability =
          t.availability === "AVAILABLE" ? "ON_DUTY" : t.availability === "ON_DUTY" ? "OFF" : "AVAILABLE";
        return { ...t, availability: next };
      }
      return t;
    });
    setTechnicians(updated);
  };

  const handleCreateTechnician = (e: React.FormEvent) => {
    e.preventDefault();
    if (!newName || !newPhone) return;

    const specialtyLabels: Record<TechnicianSpecialty, string> = {
      HVAC: "Điều hòa, Máy lạnh & Hệ thống thông gió",
      PLUMBING: "Hệ thống Nước, Vòi sen, Bơm tăng áp",
      ELECTRICAL: "Hệ thống Điện, Aptomat & Đèn LED",
      SMART_LOCK: "Smart Lock, Thẻ từ & IoT Camera",
      GENERAL: "Kỹ thuật bảo dưỡng tòa nhà tổng hợp",
    };

    const newTech: TechnicianItem = {
      id: `tech-${Date.now()}`,
      fullName: newName,
      phone: newPhone,
      specialty: newSpecialty,
      specialtyLabel: specialtyLabels[newSpecialty],
      rating: 5.0,
      jobsCompleted: 0,
      availability: "AVAILABLE",
      avatarUrl: "https://images.unsplash.com/photo-1500648767791-00dcc994a43e?auto=format&fit=crop&w=160&q=80",
      status: "ACTIVE",
    };

    setTechnicians([...technicians, newTech]);
    setIsAddModalOpen(false);
    setNewName("");
    setNewPhone("");
  };

  return (
    <div className="space-y-6">
      {/* Top Banner */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-[#18B878]">
            <span>Đội ngũ Vận hành</span>
            <span>•</span>
            <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[#126B57]">FE-14</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">
            Đội ngũ Kỹ thuật viên & Lịch trực
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Quản lý danh sách kỹ thuật viên nội bộ, chuyên môn điện tử - điện lạnh, đánh giá sao và trạng thái ca trực.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Link
            to="/maintenance"
            className="inline-flex items-center gap-2 rounded-xl border border-[#D5E5DD] bg-white px-4 py-2.5 text-xs font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
          >
            <svg className="h-4 w-4 text-[#126B57]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z" />
            </svg>
            Phiếu Bảo Trì (FE-10)
          </Link>
          <button
            type="button"
            onClick={() => setIsAddModalOpen(true)}
            className="inline-flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#15a26a]"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
            </svg>
            Thêm Kỹ thuật viên
          </button>
        </div>
      </div>

      {/* KPI Statistic Cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tổng kỹ thuật viên</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#DDF5EA] text-[#126B57]">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0zm6 3a2 2 0 11-4 0 2 2 0 014 0zM7 10a2 2 0 11-4 0 2 2 0 014 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-[#102A43]">{technicians.length} nhân sự</div>
          <div className="mt-1 text-xs text-[#60758A]">Đáp ứng 4 lĩnh vực trọng yếu</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Đang sẵn sàng (Available)</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-emerald-50 text-emerald-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-emerald-700">{availableCount} nhân sự</div>
          <div className="mt-1 text-xs text-[#60758A]">Có thể điều phối ngay lập tức</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Đang làm nhiệm vụ</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-amber-50 text-amber-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-amber-700">{onDutyCount} nhân sự</div>
          <div className="mt-1 text-xs text-[#60758A]">Đang xử lý tại phòng cư dân</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Đánh giá chất lượng</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-purple-50 text-purple-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M11.049 2.927c.3-.921 1.603-.921 1.902 0l1.519 4.674a1 1 0 00.95.69h4.915c.969 0 1.371 1.24.588 1.81l-3.976 2.888a1 1 0 00-.363 1.118l1.518 4.674c.3.922-.755 1.688-1.538 1.118l-3.976-2.888a1 1 0 00-1.176 0l-3.976 2.888c-.783.57-1.838-.197-1.538-1.118l1.518-4.674a1 1 0 00-.363-1.118l-3.976-2.888c-.784-.57-.38-1.81.588-1.81h4.914a1 1 0 00.951-.69l1.519-4.674z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-purple-700">⭐ 4.93 / 5</div>
          <div className="mt-1 text-xs text-[#60758A]">Khảo sát hài lòng sau sửa chữa</div>
        </div>
      </div>

      {/* Technicians Grid */}
      <div className="grid grid-cols-1 gap-5 md:grid-cols-2 lg:grid-cols-2">
        {technicians.map((t) => (
          <div
            key={t.id}
            className="flex flex-col justify-between rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-sm transition-all hover:shadow-md"
          >
            <div>
              <div className="flex items-start justify-between">
                <div className="flex items-center gap-4">
                  <img
                    src={t.avatarUrl}
                    alt={t.fullName}
                    className="h-16 w-16 rounded-2xl object-cover border border-[#D5E5DD]"
                  />
                  <div>
                    <h3 className="text-base font-bold text-[#102A43]">{t.fullName}</h3>
                    <p className="text-xs text-[#60758A] mt-0.5">Hotline: {t.phone}</p>
                    <div className="mt-1 flex items-center gap-2">
                      <span className="rounded-md bg-[#EEF7F2] px-2 py-0.5 text-[11px] font-bold text-[#126B57]">
                        {t.specialtyLabel}
                      </span>
                    </div>
                  </div>
                </div>

                <div>
                  {t.availability === "AVAILABLE" ? (
                    <span className="inline-flex items-center gap-1 rounded-full bg-emerald-50 px-2.5 py-1 text-[11px] font-bold text-emerald-700">
                      <span className="h-1.5 w-1.5 rounded-full bg-emerald-500"></span>
                      Sẵn sàng
                    </span>
                  ) : t.availability === "ON_DUTY" ? (
                    <span className="inline-flex items-center gap-1 rounded-full bg-amber-50 px-2.5 py-1 text-[11px] font-bold text-amber-700">
                      <span className="h-1.5 w-1.5 rounded-full bg-amber-500"></span>
                      Đang xử lý ca
                    </span>
                  ) : (
                    <span className="inline-flex items-center gap-1 rounded-full bg-slate-100 px-2.5 py-1 text-[11px] font-bold text-slate-700">
                      Nghỉ ca
                    </span>
                  )}
                </div>
              </div>

              <div className="mt-5 grid grid-cols-2 gap-3 rounded-2xl bg-[#F8FAF9] p-3 text-xs border border-[#E1E9E6]">
                <div>
                  <span className="text-[11px] text-[#60758A]">Đánh giá chất lượng:</span>
                  <p className="font-bold text-[#102A43]">⭐ {t.rating} / 5.0</p>
                </div>
                <div>
                  <span className="text-[11px] text-[#60758A]">Tổng số ca hoàn thành:</span>
                  <p className="font-bold text-[#102A43]">{t.jobsCompleted} nhiệm vụ</p>
                </div>
              </div>
            </div>

            <div className="mt-5 flex items-center justify-between border-t border-slate-100 pt-4">
              <button
                type="button"
                onClick={() => handleToggleAvailability(t.id)}
                className="text-xs font-semibold text-[#60758A] hover:text-[#102A43]"
              >
                Đổi trạng thái ca trực ↻
              </button>

              <div className="flex gap-2">
                <a
                  href={`tel:${t.phone}`}
                  className="rounded-xl border border-[#D5E5DD] bg-white px-3 py-1.5 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
                >
                  Gọi trực tiếp
                </a>
                <Link
                  to="/maintenance"
                  className="rounded-xl bg-[#18B878] px-3 py-1.5 text-xs font-bold text-white hover:bg-[#15a26a]"
                >
                  Giao việc ngay
                </Link>
              </div>
            </div>
          </div>
        ))}
      </div>

      {/* Add Modal */}
      {isAddModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in">
            <h3 className="text-lg font-bold text-[#102A43]">Thêm Kỹ thuật viên vào Đội ngũ</h3>
            <p className="mt-1 text-xs text-[#60758A]">Đăng ký kỹ thuật viên nội bộ phục vụ sửa chữa</p>

            <form onSubmit={handleCreateTechnician} className="mt-4 space-y-3">
              <div>
                <label className="text-xs font-bold text-[#102A43]">Họ và tên *</label>
                <input
                  type="text"
                  required
                  value={newName}
                  onChange={(e) => setNewName(e.target.value)}
                  placeholder="VD: Lê Văn Lâm"
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Số điện thoại liên lạc *</label>
                <input
                  type="tel"
                  required
                  value={newPhone}
                  onChange={(e) => setNewPhone(e.target.value)}
                  placeholder="VD: 0905 111 222"
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Chuyên môn chính</label>
                <select
                  value={newSpecialty}
                  onChange={(e) => setNewSpecialty(e.target.value as any)}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                >
                  <option value="HVAC">Điều hòa, Máy lạnh & Hệ thống thông gió</option>
                  <option value="PLUMBING">Hệ thống Nước, Vòi sen, Bơm tăng áp</option>
                  <option value="ELECTRICAL">Hệ thống Điện, Aptomat & Đèn LED</option>
                  <option value="SMART_LOCK">Smart Lock, Thẻ từ & IoT Camera</option>
                  <option value="GENERAL">Kỹ thuật bảo dưỡng tòa nhà tổng hợp</option>
                </select>
              </div>

              <div className="flex justify-end gap-3 pt-3 border-t border-[#E1E9E6]">
                <button
                  type="button"
                  onClick={() => setIsAddModalOpen(false)}
                  className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a]"
                >
                  Lưu & Phân ca
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
