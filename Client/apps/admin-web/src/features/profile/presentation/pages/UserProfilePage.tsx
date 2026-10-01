import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import type { UserProfile } from "../../domain/entities/profile";
import { fetchProfile } from "../../data/datasources/profileApi";

export function UserProfilePage() {
  const [profile, setProfile] = useState<UserProfile | null>(null);
  const [isEditModalOpen, setIsEditModalOpen] = useState(false);
  const [editName, setEditName] = useState("");
  const [editPhone, setEditPhone] = useState("");
  const [editAddress, setEditAddress] = useState("");

  useEffect(() => {
    fetchProfile().then((data) => {
      setProfile(data);
      setEditName(data.displayName);
      setEditPhone(data.phone);
      setEditAddress(data.address);
    });
  }, []);

  if (!profile) return null;

  const handleSaveProfile = (e: React.FormEvent) => {
    e.preventDefault();
    setProfile({
      ...profile,
      displayName: editName,
      phone: editPhone,
      address: editAddress,
    });
    setIsEditModalOpen(false);
  };

  return (
    <div className="space-y-6">
      {/* Top Banner */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-[#18B878]">
            <span>Tài khoản & Hồ sơ</span>
            <span>•</span>
            <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[#126B57]">FE-02</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">
            Hồ sơ Cá nhân & Định danh
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Thông tin tài khoản, tài liệu định danh căn cước công dân và liên kết bảo mật mật khẩu.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Link
            to="/account/password"
            className="inline-flex items-center gap-2 rounded-xl border border-[#D5E5DD] bg-white px-4 py-2.5 text-xs font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
          >
            <svg className="h-4 w-4 text-[#126B57]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 7a2 2 0 012 2m4 0a6 6 0 01-7.743 5.743L11 17H9v2H7v2H4a1 1 0 01-1-1v-2.586a1 1 0 01.293-.707l5.964-5.964A6 6 0 1121 9z" />
            </svg>
            Đổi Mật khẩu
          </Link>
          <button
            type="button"
            onClick={() => setIsEditModalOpen(true)}
            className="inline-flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#15a26a]"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M11 5H6a2 2 0 00-2 2v11a2 2 0 002 2h11a2 2 0 002-2v-5m-1.414-9.414a2 2 0 112.828 2.828L11.828 15H9v-2.828l8.586-8.586z" />
            </svg>
            Chỉnh sửa Hồ sơ
          </button>
        </div>
      </div>

      {/* Main Profile Info Card */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        <div className="lg:col-span-4 rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-sm text-center space-y-4">
          <div className="relative mx-auto h-28 w-28">
            <img
              src={profile.avatarUrl}
              alt={profile.displayName}
              className="h-28 w-28 rounded-3xl object-cover border-4 border-[#DDF5EA] shadow-md"
            />
            <span className="absolute bottom-1 right-1 h-5 w-5 rounded-full border-2 border-white bg-[#18B878]"></span>
          </div>

          <div>
            <h2 className="text-xl font-bold text-[#102A43]">{profile.displayName}</h2>
            <p className="text-xs text-[#60758A] mt-0.5">{profile.email}</p>
            <div className="mt-2 flex justify-center gap-2">
              <span className="rounded-full bg-[#DDF5EA] px-3 py-1 text-xs font-bold text-[#126B57]">
                Vai trò: {profile.role}
              </span>
              <span className="rounded-full bg-emerald-50 px-3 py-1 text-xs font-bold text-emerald-700">
                ● Đã xác thực
              </span>
            </div>
          </div>

          <div className="border-t border-slate-100 pt-4 text-left text-xs text-[#60758A] space-y-2">
            <div>
              <span className="font-bold text-[#102A43]">Số điện thoại: </span>
              <span>{profile.phone}</span>
            </div>
            <div>
              <span className="font-bold text-[#102A43]">Địa chỉ: </span>
              <span>{profile.address}</span>
            </div>
            <div>
              <span className="font-bold text-[#102A43]">Giới thiệu: </span>
              <span>{profile.bio}</span>
            </div>
          </div>
        </div>

        {/* Identity Documents / CCCD Card */}
        <div className="lg:col-span-8 rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-sm space-y-5">
          <div className="flex items-center justify-between border-b border-[#E1E9E6] pb-4">
            <div>
              <h3 className="text-base font-bold text-[#102A43]">Hồ sơ Căn Cước Công Dân (CCCD)</h3>
              <p className="text-xs text-[#60758A]">Tài liệu định danh điện tử gắn chip phục vụ quản lý lưu trú</p>
            </div>
            <span className="inline-flex items-center gap-1.5 rounded-full bg-emerald-50 px-3 py-1 text-xs font-bold text-emerald-700">
              <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 13l4 4L19 7" />
              </svg>
              Xác thực Bộ Công An
            </span>
          </div>

          <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
            <div className="rounded-2xl border border-[#E1E9E6] bg-[#F8FAF9] p-4">
              <span className="text-[11px] font-bold uppercase text-[#60758A]">Số định danh cá nhân</span>
              <p className="mt-1 font-mono text-base font-bold text-[#102A43]">{profile.identityNo}</p>
            </div>
            <div className="rounded-2xl border border-[#E1E9E6] bg-[#F8FAF9] p-4">
              <span className="text-[11px] font-bold uppercase text-[#60758A]">Ngày cấp</span>
              <p className="mt-1 font-medium text-xs text-[#102A43]">{profile.identityIssuedDate}</p>
            </div>
            <div className="rounded-2xl border border-[#E1E9E6] bg-[#F8FAF9] p-4">
              <span className="text-[11px] font-bold uppercase text-[#60758A]">Nơi cấp</span>
              <p className="mt-1 font-medium text-xs text-[#102A43]">{profile.identityIssuedPlace}</p>
            </div>
          </div>

          {/* Simulated Card Preview */}
          <div className="rounded-2xl border-2 border-dashed border-[#D5E5DD] bg-[#F4F8F6] p-6 text-center">
            <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-2xl bg-white text-[#18B878] shadow-sm">
              <svg className="h-6 w-6" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10 6H5a2 2 0 00-2 2v9a2 2 0 002 2h14a2 2 0 002-2V8a2 2 0 00-2-2h-5m-4 0V5a2 2 0 114 0v1m-4 0a2 2 0 104 0m-5 8a2 2 0 100-4 2 2 0 000 4zm0 0c1.306 0 2.417.835 2.83 2M9 14a3.001 3.001 0 00-2.83 2M15 11h3m-3 4h2" />
              </svg>
            </div>
            <p className="mt-2 text-xs font-bold text-[#102A43]">Ảnh chụp CCCD 2 mặt đã được lưu trữ mã hóa</p>
            <p className="mt-1 text-[11px] text-[#60758A]">
              Tuân thủ quy định bảo vệ dữ liệu cá nhân Nghị định 13/2023/NĐ-CP
            </p>
          </div>
        </div>
      </div>

      {/* Edit Profile Modal */}
      {isEditModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in">
            <h3 className="text-lg font-bold text-[#102A43]">Chỉnh sửa Thông tin Cá nhân</h3>

            <form onSubmit={handleSaveProfile} className="mt-4 space-y-3">
              <div>
                <label className="text-xs font-bold text-[#102A43]">Tên hiển thị *</label>
                <input
                  type="text"
                  required
                  value={editName}
                  onChange={(e) => setEditName(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Số điện thoại</label>
                <input
                  type="tel"
                  value={editPhone}
                  onChange={(e) => setEditPhone(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Địa chỉ thường trú</label>
                <input
                  type="text"
                  value={editAddress}
                  onChange={(e) => setEditAddress(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="flex justify-end gap-3 pt-3 border-t border-[#E1E9E6]">
                <button
                  type="button"
                  onClick={() => setIsEditModalOpen(false)}
                  className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a]"
                >
                  Lưu thay đổi
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
