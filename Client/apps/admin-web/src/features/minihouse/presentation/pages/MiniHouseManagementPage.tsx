import { useEffect, useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useAuth } from "../../../auth/presentation/AuthProvider";
import {
  createMiniHouse,
  deleteMiniHouse,
  deleteMiniHouseDocument,
  fetchMiniHouseDocuments,
  fetchMiniHouses,
  submitMiniHouseForVerification,
  updateMiniHouse,
  uploadMiniHouseDocument,
  type CreateMiniHousePayload,
  type MiniHouseDocumentItem,
  type UpdateMiniHousePayload,
} from "../../data/datasources/minihouseApi";
import type { MiniHouse } from "../../domain/entities/minihouse";

export function MiniHouseManagementPage() {
  const { user, getAccessToken } = useAuth();

  const [miniHouses, setMiniHouses] = useState<MiniHouse[]>([]);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);

  // Filters
  const [searchTerm, setSearchTerm] = useState("");
  const [cityFilter, setCityFilter] = useState("all");
  const [statusFilter, setStatusFilter] = useState("all");
  const [myHousesOnly, setMyHousesOnly] = useState(false);

  // Alerts
  const [alert, setAlert] = useState<{ type: "success" | "error"; text: string } | null>(null);

  // Modal state (create vs edit)
  const [modalOpen, setModalOpen] = useState(false);
  const [editingHouse, setEditingHouse] = useState<MiniHouse | null>(null);

  // Form fields
  const [name, setName] = useState("");
  const [address, setAddress] = useState("");
  const [ward, setWard] = useState("");
  const [district, setDistrict] = useState("");
  const [city, setCity] = useState("Cần Thơ");
  const [latitude, setLatitude] = useState<string>("");
  const [longitude, setLongitude] = useState<string>("");
  const [description, setDescription] = useState("");

  // Deactivate confirmation modal
  const [confirmDeleteId, setConfirmDeleteId] = useState<string | null>(null);

  // Documents & Verification Modal
  const [docsModalHouse, setDocsModalHouse] = useState<MiniHouse | null>(null);
  const [docsList, setDocsList] = useState<MiniHouseDocumentItem[]>([]);
  const [loadingDocs, setLoadingDocs] = useState(false);
  const [uploadKind, setUploadKind] = useState("Ownership");
  const [uploadUrl, setUploadUrl] = useState("");
  const [uploadFile, setUploadFile] = useState<File | null>(null);
  const [uploadBusy, setUploadBusy] = useState(false);
  const [docsAlert, setDocsAlert] = useState<{ type: "success" | "error"; text: string } | null>(null);

  const isOwnerOrAdmin = user?.role === "OWNER" || user?.role === "ADMIN";

  async function loadData() {
    setLoading(true);
    try {
      const token = await getAccessToken();
      const data = await fetchMiniHouses(
        {
          city: cityFilter,
          status: statusFilter,
          search: searchTerm,
          myHouses: myHousesOnly,
        },
        token ?? undefined
      );
      setMiniHouses(data);
    } catch (err: any) {
      setAlert({ type: "error", text: err.message || "Không thể tải danh sách toà nhà." });
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadData();
  }, [cityFilter, statusFilter, myHousesOnly]);

  // Debounced search
  useEffect(() => {
    const timer = setTimeout(() => {
      loadData();
    }, 350);
    return () => clearTimeout(timer);
  }, [searchTerm]);

  function openCreateModal() {
    setEditingHouse(null);
    setName("");
    setAddress("");
    setWard("");
    setDistrict("");
    setCity("Cần Thơ");
    setLatitude("");
    setLongitude("");
    setDescription("");
    setModalOpen(true);
  }

  function openEditModal(house: MiniHouse) {
    setEditingHouse(house);
    setName(house.name);
    setAddress(house.address);
    setWard(house.ward || "");
    setDistrict(house.district || "");
    setCity(house.city || "Cần Thơ");
    setLatitude(house.latitude ? String(house.latitude) : "");
    setLongitude(house.longitude ? String(house.longitude) : "");
    setDescription(house.description || "");
    setModalOpen(true);
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setAlert(null);

    try {
      const token = await getAccessToken();
      if (!token) {
        throw new Error("Vui lòng đăng nhập để thực hiện chức năng này.");
      }

      const payload: CreateMiniHousePayload | UpdateMiniHousePayload = {
        name: name.trim(),
        address: address.trim(),
        ward: ward.trim() || undefined,
        district: district.trim() || undefined,
        city: city.trim() || undefined,
        latitude: latitude ? parseFloat(latitude) : undefined,
        longitude: longitude ? parseFloat(longitude) : undefined,
        description: description.trim() || undefined,
      };

      if (editingHouse) {
        const updated = await updateMiniHouse(editingHouse.id, payload, token);
        setMiniHouses((prev) => prev.map((h) => (h.id === updated.id ? { ...h, ...updated } : h)));
        setAlert({ type: "success", text: `Đã cập nhật toà nhà "${updated.name}" thành công!` });
      } else {
        const created = await createMiniHouse(payload, token);
        setMiniHouses((prev) => [created, ...prev]);
        setAlert({ type: "success", text: `Toà nhà "${created.name}" đã được tạo thành công!` });
      }

      setModalOpen(false);
    } catch (err: any) {
      setAlert({ type: "error", text: err.message || "Có lỗi xảy ra khi lưu toà nhà." });
    } finally {
      setBusy(false);
    }
  }

  async function handleDelete(id: string) {
    setBusy(true);
    setAlert(null);
    try {
      const token = await getAccessToken();
      if (!token) throw new Error("Vui lòng đăng nhập.");

      const msg = await deleteMiniHouse(id, token);
      setMiniHouses((prev) =>
        prev.map((h) => (h.id === id ? { ...h, status: "Inactive" } : h))
      );
      setAlert({ type: "success", text: msg || "Toà nhà đã được chuyển sang trạng thái ngưng hoạt động." });
      setConfirmDeleteId(null);
    } catch (err: any) {
      setAlert({ type: "error", text: err.message || "Không thể vô hiệu hoá toà nhà." });
    } finally {
      setBusy(false);
    }
  }

  async function openDocsModal(house: MiniHouse) {
    setDocsModalHouse(house);
    setDocsAlert(null);
    setUploadUrl("");
    setUploadFile(null);
    setLoadingDocs(true);
    try {
      const token = await getAccessToken();
      if (!token) throw new Error("Vui lòng đăng nhập.");
      const list = await fetchMiniHouseDocuments(house.id, token);
      setDocsList(list);
    } catch (err: any) {
      setDocsAlert({ type: "error", text: err.message || "Không thể tải tài liệu của toà nhà." });
    } finally {
      setLoadingDocs(false);
    }
  }

  // `?house=<id>` (e.g. from a notification link) opens that Mini-House's documents & verification once the list is loaded.
  const [searchParams, setSearchParams] = useSearchParams();
  const linkedHouse = searchParams.get("house");
  useEffect(() => {
    const house = linkedHouse ? miniHouses.find((h) => h.id === linkedHouse) : undefined;
    if (house && docsModalHouse?.id !== house.id) openDocsModal(house);
    // openDocsModal is recreated each render; only react to the link and the loaded list.
  }, [linkedHouse, miniHouses]);

  function closeDocsModal() {
    setDocsModalHouse(null);
    if (linkedHouse) setSearchParams({}, { replace: true });
  }

  async function handleUploadDoc(e: FormEvent) {
    e.preventDefault();
    if (!docsModalHouse) return;

    if (!uploadFile && !uploadUrl.trim()) {
      setDocsAlert({ type: "error", text: "Vui lòng chọn tệp tin hoặc nhập đường dẫn tài liệu." });
      return;
    }

    setUploadBusy(true);
    setDocsAlert(null);
    try {
      const token = await getAccessToken();
      if (!token) throw new Error("Vui lòng đăng nhập.");

      const newDoc = await uploadMiniHouseDocument(
        docsModalHouse.id,
        uploadKind,
        uploadFile || uploadUrl.trim(),
        token
      );
      setDocsList((prev) => [newDoc, ...prev]);
      setDocsAlert({ type: "success", text: "Đã tải lên tài liệu pháp lý thành công!" });
      setUploadUrl("");
      setUploadFile(null);
    } catch (err: any) {
      setDocsAlert({ type: "error", text: err.message || "Không thể tải lên tài liệu." });
    } finally {
      setUploadBusy(false);
    }
  }

  async function handleDeleteDoc(docId: string) {
    if (!docsModalHouse) return;
    setUploadBusy(true);
    setDocsAlert(null);
    try {
      const token = await getAccessToken();
      if (!token) throw new Error("Vui lòng đăng nhập.");

      await deleteMiniHouseDocument(docsModalHouse.id, docId, token);
      setDocsList((prev) => prev.filter((d) => d.id !== docId));
      setDocsAlert({ type: "success", text: "Đã xoá tài liệu thành công." });
    } catch (err: any) {
      setDocsAlert({ type: "error", text: err.message || "Không thể xoá tài liệu." });
    } finally {
      setUploadBusy(false);
    }
  }

  async function handleSubmitVerification() {
    if (!docsModalHouse) return;
    setUploadBusy(true);
    setDocsAlert(null);
    try {
      const token = await getAccessToken();
      if (!token) throw new Error("Vui lòng đăng nhập.");

      const updated = await submitMiniHouseForVerification(docsModalHouse.id, token);
      setDocsModalHouse(updated);
      setMiniHouses((prev) => prev.map((h) => (h.id === updated.id ? { ...h, ...updated } : h)));
      setDocsAlert({
        type: "success",
        text: "Toà nhà đã được gửi phê duyệt thành công! Admin sẽ tiến hành kiểm định hồ sơ.",
      });
      setAlert({
        type: "success",
        text: `Toà nhà "${updated.name}" đã được chuyển sang trạng thái Chờ duyệt (Pending).`,
      });
    } catch (err: any) {
      setDocsAlert({ type: "error", text: err.message || "Không thể gửi yêu cầu phê duyệt." });
    } finally {
      setUploadBusy(false);
    }
  }

  // Calculate overview metrics
  const totalBuildings = miniHouses.length;
  const activeBuildings = miniHouses.filter((h) => h.status !== "Inactive").length;
  const totalRooms = miniHouses.reduce((acc, h) => acc + (h.roomCount || 0), 0);
  const totalOccupied = miniHouses.reduce((acc, h) => acc + (h.occupiedRooms || 0), 0);
  const occupancyRate = totalRooms > 0 ? Math.round((totalOccupied / totalRooms) * 100) : 0;

  return (
    <div className="space-y-6">
      {/* ━━━━━━━━━━━━━━━━━━━━
          PAGE HEADER & BREADCRUMBS
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 rounded-3xl border border-[#E1E9E6] bg-white p-6 sm:p-8 shadow-card">
        <div>
          <nav className="flex items-center gap-2 text-xs text-[#8F9CA9] mb-2" aria-label="Breadcrumb">
            <Link to="/dashboard" className="hover:text-[#123B35]">
              Dashboard
            </Link>
            <span>›</span>
            <span className="font-semibold text-[#126B57]">Property Management</span>
            <span>›</span>
            <span className="text-[#123B35] font-bold">Mini-Houses</span>
          </nav>
          <div className="flex items-center gap-2.5">
            <span className="text-xs font-bold uppercase tracking-wider text-[#126B57] bg-emerald-50 px-2.5 py-0.5 rounded-full">
              FE-03
            </span>
            <h1 className="text-2xl sm:text-3xl font-extrabold text-[#123B35]">
              Mini-House Properties
            </h1>
          </div>
          <p className="mt-1.5 text-xs text-[#60758A]">
            Quản lý toà nhà mini, tài liệu pháp lý (Sổ đỏ, PCCC), gửi phê duyệt và trạng thái vận hành.
          </p>
        </div>

        {isOwnerOrAdmin && (
          <button
            type="button"
            onClick={openCreateModal}
            className="inline-flex items-center justify-center gap-2 rounded-full bg-[#126B57] px-6 py-3 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#0E5A49] active:scale-95 shrink-0"
          >
            <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5}>
              <line x1="12" y1="5" x2="12" y2="19" />
              <line x1="5" y1="12" x2="19" y2="12" />
            </svg>
            <span>Add New Mini-House</span>
          </button>
        )}
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          ALERTS
          ━━━━━━━━━━━━━━━━━━━━ */}
      {alert && (
        <div
          className={`flex items-center justify-between rounded-2xl border px-4 py-3 text-xs font-semibold ${
            alert.type === "success"
              ? "border-emerald-200 bg-emerald-50 text-emerald-800"
              : "border-red-200 bg-red-50 text-red-800"
          }`}
        >
          <span>{alert.text}</span>
          <button
            type="button"
            onClick={() => setAlert(null)}
            className="text-xs font-bold hover:underline ml-4"
          >
            Đóng
          </button>
        </div>
      )}

      {/* ━━━━━━━━━━━━━━━━━━━━
          METRIC KPI TILES
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="grid grid-cols-2 gap-4 sm:grid-cols-4">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Total Properties</span>
          <div className="mt-2 text-2xl font-extrabold text-[#123B35]">{totalBuildings} Buildings</div>
          <span className="text-[11px] text-emerald-600 font-semibold">{activeBuildings} đang hoạt động</span>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Total Room Capacity</span>
          <div className="mt-2 text-2xl font-extrabold text-[#123B35]">{totalRooms} Units</div>
          <span className="text-[11px] text-[#60758A]">Tổng số phòng lưu trú</span>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Occupied Units</span>
          <div className="mt-2 text-2xl font-extrabold text-[#2563EB]">{totalOccupied} Rented</div>
          <span className="text-[11px] text-[#60758A]">{totalRooms - totalOccupied} phòng trống</span>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Occupancy Rate</span>
          <div className="mt-2 text-2xl font-extrabold text-[#126B57]">{occupancyRate}%</div>
          <div className="mt-1.5 h-1.5 w-full rounded-full bg-slate-100 overflow-hidden">
            <div className="h-full bg-[#126B57] rounded-full transition-all" style={{ width: `${occupancyRate}%` }} />
          </div>
        </div>
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          SEARCH & FILTER TOOLBAR
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="flex flex-col sm:flex-row items-center justify-between gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-xs">
        <div className="flex items-center gap-2.5 w-full sm:w-80 rounded-xl border border-slate-200 px-3.5 py-2">
          <svg className="h-4 w-4 text-[#126B57]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
            <circle cx="11" cy="11" r="8" />
            <line x1="21" y1="21" x2="16.65" y2="16.65" />
          </svg>
          <input
            type="text"
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            placeholder="Search by name, address..."
            className="w-full border-0 bg-transparent p-0 text-xs font-semibold text-[#123B35] placeholder-slate-400 focus:outline-none"
          />
        </div>

        <div className="flex flex-wrap items-center gap-3 w-full sm:w-auto">
          {user?.role === "OWNER" && (
            <label className="flex items-center gap-2 text-xs font-semibold text-[#123B35] cursor-pointer">
              <input
                type="checkbox"
                checked={myHousesOnly}
                onChange={(e) => setMyHousesOnly(e.target.checked)}
                className="rounded border-slate-300 text-[#126B57] focus:ring-[#126B57]"
              />
              <span>My Properties Only</span>
            </label>
          )}

          <div className="flex items-center gap-2">
            <label className="text-xs font-bold text-[#60758A]">City:</label>
            <select
              value={cityFilter}
              onChange={(e) => setCityFilter(e.target.value)}
              className="rounded-xl border border-slate-200 bg-white px-3 py-1.5 text-xs font-semibold text-[#123B35] focus:outline-none cursor-pointer"
            >
              <option value="all">All Cities</option>
              <option value="Cần Thơ">Cần Thơ</option>
              <option value="Đà Nẵng">Đà Nẵng</option>
              <option value="Hồ Chí Minh">Hồ Chí Minh</option>
              <option value="Hà Nội">Hà Nội</option>
            </select>
          </div>

          <div className="flex items-center gap-2">
            <label className="text-xs font-bold text-[#60758A]">Status:</label>
            <select
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              className="rounded-xl border border-slate-200 bg-white px-3 py-1.5 text-xs font-semibold text-[#123B35] focus:outline-none cursor-pointer"
            >
              <option value="all">All Statuses</option>
              <option value="Active">Active</option>
              <option value="Inactive">Inactive</option>
              <option value="Verified">Verified</option>
              <option value="Pending">Pending</option>
              <option value="Draft">Draft</option>
            </select>
          </div>
        </div>
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          PROPERTY CARDS LIST
          ━━━━━━━━━━━━━━━━━━━━ */}
      {loading ? (
        <div className="p-12 text-center text-xs text-[#8F9CA9] animate-pulse">Loading properties...</div>
      ) : miniHouses.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-12 text-center">
          <p className="text-sm font-bold text-[#123B35]">No mini-houses match your filter</p>
          <p className="mt-1 text-xs text-slate-500">Try adjusting your search criteria or add a new property.</p>
        </div>
      ) : (
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
          {miniHouses.map((house) => {
            const occPct = house.roomCount > 0 ? Math.round((house.occupiedRooms / house.roomCount) * 100) : 0;
            const isInactive = house.status === "Inactive";

            return (
              <div
                key={house.id}
                className={`overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white shadow-soft transition-all hover:border-[#126B57]/30 hover:shadow-card ${
                  isInactive ? "opacity-60 bg-slate-50" : ""
                }`}
              >
                <div className="relative aspect-[16/8] w-full overflow-hidden bg-slate-100">
                  <img
                    src={house.image || "/assets/properties/garden-mini-house.jpg"}
                    alt={house.name}
                    className="h-full w-full object-cover"
                  />
                  <div className="absolute top-3 left-3 flex flex-wrap gap-1.5">
                    <span
                      className={`inline-flex items-center gap-1 rounded-full px-3 py-1 text-[11px] font-bold text-white shadow-sm backdrop-blur-xs ${
                        house.verificationStatus === "Verified" || house.verificationStatus === "VERIFIED"
                          ? "bg-emerald-900/90"
                          : house.verificationStatus === "Pending" || house.verificationStatus === "PENDING"
                          ? "bg-amber-800/90"
                          : house.verificationStatus === "Rejected" || house.verificationStatus === "REJECTED"
                          ? "bg-red-800/90"
                          : "bg-slate-800/90"
                      }`}
                    >
                      {house.verificationStatus === "Verified" || house.verificationStatus === "VERIFIED"
                        ? "✓ Verified"
                        : house.verificationStatus === "Pending" || house.verificationStatus === "PENDING"
                        ? "⏳ Pending Verification"
                        : house.verificationStatus === "Rejected" || house.verificationStatus === "REJECTED"
                        ? "✕ Rejected"
                        : "Draft"}
                    </span>
                    {isInactive && (
                      <span className="inline-flex items-center rounded-full bg-slate-700 px-2.5 py-1 text-[10px] font-bold text-white">
                        Inactive
                      </span>
                    )}
                  </div>
                  <div className="absolute top-3 right-3">
                    <span className="inline-flex items-center gap-1 rounded-full bg-white/95 px-3 py-1 text-xs font-extrabold text-[#126B57] shadow-sm">
                      {house.city || "Việt Nam"}
                    </span>
                  </div>
                </div>

                <div className="p-6">
                  <div className="flex items-start justify-between gap-2">
                    <div>
                      <h3 className="text-lg font-bold text-[#123B35]">{house.name}</h3>
                      <p className="text-xs text-[#60758A] mt-1 flex items-center gap-1">
                        <svg className="h-3.5 w-3.5 text-[#126B57] shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                          <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" />
                          <circle cx="12" cy="10" r="3" />
                        </svg>
                        <span>
                          {house.address}
                          {house.ward ? `, ${house.ward}` : ""}
                          {house.district ? `, ${house.district}` : ""}
                          {house.city ? `, ${house.city}` : ""}
                        </span>
                      </p>
                    </div>
                  </div>

                  {house.description && (
                    <p className="mt-2.5 text-xs text-slate-600 line-clamp-2">{house.description}</p>
                  )}

                  {/* Occupancy Bar */}
                  <div className="mt-5 rounded-xl bg-[#F8FBF9] p-3.5 border border-slate-100">
                    <div className="flex items-center justify-between text-xs font-bold text-[#123B35] mb-1.5">
                      <span>Occupancy: {house.occupiedRooms} / {house.roomCount} Rooms</span>
                      <span className="text-[#126B57]">{occPct}%</span>
                    </div>
                    <div className="h-2 w-full rounded-full bg-slate-200 overflow-hidden">
                      <div
                        className={`h-full rounded-full transition-all ${
                          occPct > 85 ? "bg-emerald-600" : occPct > 50 ? "bg-blue-600" : "bg-amber-500"
                        }`}
                        style={{ width: `${occPct}%` }}
                      />
                    </div>
                  </div>

                  {/* Actions */}
                  <div className="mt-5 flex flex-wrap items-center justify-between gap-2 pt-4 border-t border-[#E1E9E6]">
                    <div className="flex items-center gap-2">
                      {isOwnerOrAdmin && (
                        <>
                          <button
                            type="button"
                            onClick={() => openDocsModal(house)}
                            className="inline-flex items-center gap-1 rounded-lg border border-emerald-300 bg-emerald-50 px-3 py-1.5 text-xs font-bold text-[#126B57] hover:bg-emerald-100 transition-colors"
                          >
                            <svg className="h-3.5 w-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                              <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
                              <polyline points="14 2 14 8 20 8" />
                              <line x1="16" y1="13" x2="8" y2="13" />
                              <line x1="16" y1="17" x2="8" y2="17" />
                            </svg>
                            <span>Tài liệu & Duyệt</span>
                          </button>
                          <button
                            type="button"
                            onClick={() => openEditModal(house)}
                            className="rounded-lg border border-slate-200 px-3 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50 transition-colors"
                          >
                            Edit
                          </button>
                          {!isInactive && (
                            <button
                              type="button"
                              onClick={() => setConfirmDeleteId(house.id)}
                              className="rounded-lg border border-red-200 px-3 py-1.5 text-xs font-semibold text-red-600 hover:bg-red-50 transition-colors"
                            >
                              Deactivate
                            </button>
                          )}
                        </>
                      )}
                    </div>

                    <div className="flex items-center gap-2">
                      <Link
                        to={`/rooms?miniHouseId=${house.id}`}
                        className="rounded-full bg-[#126B57] px-4 py-2 text-xs font-bold text-white shadow-xs hover:bg-[#0E5A49] transition-all"
                      >
                        Manage Rooms →
                      </Link>
                    </div>
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      )}

      {/* ━━━━━━━━━━━━━━━━━━━━
          CREATE / EDIT MODAL
          ━━━━━━━━━━━━━━━━━━━━ */}
      {modalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 backdrop-blur-xs p-4 overflow-y-auto">
          <div className="relative w-full max-w-xl rounded-3xl bg-white p-6 sm:p-8 shadow-2xl animate-in fade-in zoom-in-95">
            <h3 className="text-xl font-bold text-[#123B35]">
              {editingHouse ? "Edit Mini-House" : "Register New Mini-House"}
            </h3>
            <p className="text-xs text-[#60758A] mt-1">
              {editingHouse
                ? "Update your property details, address, and coordinates."
                : "Add your building details to start listing rooms and assigning residents."}
            </p>

            <form onSubmit={handleSubmit} className="mt-6 space-y-4">
              <div>
                <label className="block text-xs font-bold text-[#123B35] mb-1">
                  Building Name <span className="text-red-500">*</span>
                </label>
                <input
                  required
                  type="text"
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  placeholder="e.g. SmartLiving Lotus Residence"
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-[#123B35] mb-1">
                  Street Address <span className="text-red-500">*</span>
                </label>
                <input
                  required
                  type="text"
                  value={address}
                  onChange={(e) => setAddress(e.target.value)}
                  placeholder="e.g. 56 Nguyen Thi Minh Khai"
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                />
              </div>

              <div className="grid grid-cols-3 gap-3">
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">Ward</label>
                  <input
                    type="text"
                    value={ward}
                    onChange={(e) => setWard(e.target.value)}
                    placeholder="e.g. Xuân Khánh"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">District</label>
                  <input
                    type="text"
                    value={district}
                    onChange={(e) => setDistrict(e.target.value)}
                    placeholder="e.g. Ninh Kiều"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">City</label>
                  <select
                    value={city}
                    onChange={(e) => setCity(e.target.value)}
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  >
                    <option value="Cần Thơ">Cần Thơ</option>
                    <option value="Đà Nẵng">Đà Nẵng</option>
                    <option value="Hồ Chí Minh">Hồ Chí Minh</option>
                    <option value="Hà Nội">Hà Nội</option>
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">Latitude</label>
                  <input
                    type="number"
                    step="0.000001"
                    value={latitude}
                    onChange={(e) => setLatitude(e.target.value)}
                    placeholder="e.g. 10.0299"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">Longitude</label>
                  <input
                    type="number"
                    step="0.000001"
                    value={longitude}
                    onChange={(e) => setLongitude(e.target.value)}
                    placeholder="e.g. 105.7706"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-[#123B35] mb-1">Description</label>
                <textarea
                  rows={3}
                  value={description}
                  onChange={(e) => setDescription(e.target.value)}
                  placeholder="Key amenities, security systems, parking and solar features..."
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                />
              </div>

              <div className="flex justify-end gap-3 pt-3">
                <button
                  type="button"
                  disabled={busy}
                  onClick={() => setModalOpen(false)}
                  className="rounded-full border border-slate-300 px-5 py-2 text-xs font-bold text-slate-700 hover:bg-slate-50 transition-colors"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={busy}
                  className="rounded-full bg-[#126B57] px-6 py-2 text-xs font-bold text-white shadow-sm hover:bg-[#0E5A49] transition-all disabled:opacity-50"
                >
                  {busy ? "Saving..." : editingHouse ? "Update Mini-House" : "Save Mini-House"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* ━━━━━━━━━━━━━━━━━━━━
          LEGAL DOCUMENTS & VERIFICATION MODAL
          ━━━━━━━━━━━━━━━━━━━━ */}
      {docsModalHouse && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 backdrop-blur-xs p-4 overflow-y-auto">
          <div className="relative w-full max-w-2xl rounded-3xl bg-white p-6 sm:p-8 shadow-2xl animate-in fade-in zoom-in-95">
            <div className="flex items-start justify-between border-b border-slate-100 pb-4">
              <div>
                <div className="flex items-center gap-2">
                  <h3 className="text-xl font-bold text-[#123B35]">{docsModalHouse.name}</h3>
                  <span
                    className={`rounded-full px-2.5 py-0.5 text-[10px] font-bold text-white ${
                      docsModalHouse.verificationStatus === "Verified" || docsModalHouse.verificationStatus === "VERIFIED"
                        ? "bg-emerald-600"
                        : docsModalHouse.verificationStatus === "Pending" || docsModalHouse.verificationStatus === "PENDING"
                        ? "bg-amber-600"
                        : docsModalHouse.verificationStatus === "Rejected" || docsModalHouse.verificationStatus === "REJECTED"
                        ? "bg-red-600"
                        : "bg-slate-600"
                    }`}
                  >
                    {docsModalHouse.verificationStatus}
                  </span>
                </div>
                <p className="mt-1 text-xs text-[#60758A]">
                  Tài liệu pháp lý, giấy tờ sở hữu & quy trình phê duyệt toà nhà.
                </p>
              </div>
              <button
                type="button"
                onClick={closeDocsModal}
                className="rounded-full p-1.5 text-slate-400 hover:bg-slate-100 hover:text-slate-600"
              >
                ✕
              </button>
            </div>

            {docsAlert && (
              <div
                className={`mt-4 rounded-xl border px-3.5 py-2.5 text-xs font-semibold ${
                  docsAlert.type === "success"
                    ? "border-emerald-200 bg-emerald-50 text-emerald-800"
                    : "border-red-200 bg-red-50 text-red-800"
                }`}
              >
                {docsAlert.text}
              </div>
            )}

            {/* Document list */}
            <div className="mt-5 space-y-3">
              <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                Danh sách tài liệu đã tải lên ({docsList.length})
              </h4>

              {loadingDocs ? (
                <div className="p-4 text-center text-xs text-slate-400 animate-pulse">Đang tải tài liệu...</div>
              ) : docsList.length === 0 ? (
                <div className="rounded-xl border border-dashed border-slate-200 p-6 text-center text-xs text-slate-500">
                  Chưa có tài liệu nào. Vui lòng tải lên ít nhất một giấy tờ pháp lý để gửi phê duyệt.
                </div>
              ) : (
                <div className="space-y-2 max-h-52 overflow-y-auto pr-1">
                  {docsList.map((doc) => (
                    <div
                      key={doc.id}
                      className="flex items-center justify-between rounded-xl border border-slate-200 bg-slate-50/70 p-3 text-xs"
                    >
                      <div className="flex items-center gap-2.5">
                        <span className="rounded-md bg-white px-2 py-0.5 text-[10px] font-bold text-[#126B57] border border-slate-200">
                          {doc.kind}
                        </span>
                        <a
                          href={doc.fileUrl}
                          target="_blank"
                          rel="noreferrer"
                          className="font-semibold text-slate-800 hover:text-[#126B57] hover:underline flex items-center gap-1"
                        >
                          <span className="truncate max-w-[240px] sm:max-w-xs">{doc.fileUrl}</span>
                          <svg className="h-3 w-3 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                            <path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6" />
                            <polyline points="15 3 21 3 21 9" />
                            <line x1="10" y1="14" x2="21" y2="3" />
                          </svg>
                        </a>
                      </div>

                      <button
                        type="button"
                        disabled={uploadBusy}
                        onClick={() => handleDeleteDoc(doc.id)}
                        className="text-xs font-semibold text-red-600 hover:underline disabled:opacity-50"
                      >
                        Xoá
                      </button>
                    </div>
                  ))}
                </div>
              )}
            </div>

            {/* Upload form */}
            <form onSubmit={handleUploadDoc} className="mt-5 rounded-2xl border border-slate-200 bg-slate-50/50 p-4 space-y-3">
              <h4 className="text-xs font-bold text-[#123B35]">Tải lên tài liệu mới</h4>
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5">
                <div>
                  <label className="block text-[11px] font-bold text-slate-600 mb-1">Loại tài liệu</label>
                  <select
                    value={uploadKind}
                    onChange={(e) => setUploadKind(e.target.value)}
                    className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs font-semibold text-slate-800 focus:outline-none"
                  >
                    <option value="Ownership">Giấy tờ sở hữu (Sổ đỏ)</option>
                    <option value="BusinessLicense">Giấy phép kinh doanh</option>
                    <option value="FireSafety">Chứng nhận PCCC</option>
                    <option value="Other">Tài liệu khác</option>
                  </select>
                </div>

                <div className="sm:col-span-2">
                  <label className="block text-[11px] font-bold text-slate-600 mb-1">Chọn tệp tin hoặc nhập URL</label>
                  <div className="flex gap-2">
                    <input
                      type="text"
                      value={uploadUrl}
                      onChange={(e) => {
                        setUploadUrl(e.target.value);
                        setUploadFile(null);
                      }}
                      placeholder="https://... hoặc chọn file ->"
                      className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs font-semibold text-slate-800 focus:outline-none"
                    />
                    <label className="rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs font-bold text-slate-700 hover:bg-slate-100 cursor-pointer shrink-0">
                      Browse
                      <input
                        type="file"
                        className="hidden"
                        onChange={(e) => {
                          if (e.target.files?.[0]) {
                            setUploadFile(e.target.files[0]);
                            setUploadUrl(e.target.files[0].name);
                          }
                        }}
                      />
                    </label>
                  </div>
                </div>
              </div>

              <div className="flex justify-end pt-1">
                <button
                  type="submit"
                  disabled={uploadBusy}
                  className="rounded-full bg-slate-800 px-4 py-1.5 text-xs font-bold text-white hover:bg-slate-900 disabled:opacity-50"
                >
                  {uploadBusy ? "Đang tải lên..." : "Tải lên tài liệu"}
                </button>
              </div>
            </form>

            {/* Submit for Verification Action */}
            <div className="mt-6 flex flex-col sm:flex-row items-center justify-between gap-3 border-t border-slate-100 pt-5">
              <div className="text-xs text-slate-600">
                {docsModalHouse.verificationStatus === "Pending" ? (
                  <span className="text-amber-700 font-semibold">
                    ⏳ Toà nhà đang trong danh sách chờ Admin xét duyệt hồ sơ.
                  </span>
                ) : docsModalHouse.verificationStatus === "Verified" ? (
                  <span className="text-emerald-700 font-semibold">
                    ✓ Toà nhà đã được duyệt chính thức và niêm yết trên hệ thống.
                  </span>
                ) : (
                  <span>Yêu cầu tối thiểu 1 tài liệu pháp lý hợp lệ để gửi phê duyệt.</span>
                )}
              </div>

              {(docsModalHouse.verificationStatus === "Draft" ||
                docsModalHouse.verificationStatus === "Rejected") && (
                <button
                  type="button"
                  disabled={uploadBusy || docsList.length === 0}
                  onClick={handleSubmitVerification}
                  className="rounded-full bg-[#126B57] px-6 py-2.5 text-xs font-bold text-white shadow-sm hover:bg-[#0E5A49] transition-all disabled:opacity-50 shrink-0"
                >
                  Gửi yêu cầu phê duyệt
                </button>
              )}
            </div>
          </div>
        </div>
      )}

      {/* ━━━━━━━━━━━━━━━━━━━━
          DEACTIVATE CONFIRMATION MODAL
          ━━━━━━━━━━━━━━━━━━━━ */}
      {confirmDeleteId && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 backdrop-blur-xs p-4">
          <div className="relative w-full max-w-md rounded-2xl bg-white p-6 shadow-2xl animate-in fade-in zoom-in-95">
            <h3 className="text-base font-bold text-red-600">Xác nhận vô hiệu hoá toà nhà</h3>
            <p className="mt-2 text-xs text-slate-600">
              Bạn có chắc chắn muốn chuyển toà nhà này sang trạng thái ngưng hoạt động? Hành động này sẽ ẩn toà nhà khỏi danh sách cho thuê. Lưu ý: toà nhà chỉ có thể vô hiệu hoá khi không còn phòng đang có người ở.
            </p>

            <div className="mt-5 flex justify-end gap-3">
              <button
                type="button"
                disabled={busy}
                onClick={() => setConfirmDeleteId(null)}
                className="rounded-full border border-slate-300 px-4 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50"
              >
                Huỷ bỏ
              </button>
              <button
                type="button"
                disabled={busy}
                onClick={() => handleDelete(confirmDeleteId)}
                className="rounded-full bg-red-600 px-5 py-2 text-xs font-bold text-white hover:bg-red-700 disabled:opacity-50"
              >
                {busy ? "Đang xử lý..." : "Xác nhận vô hiệu hoá"}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
