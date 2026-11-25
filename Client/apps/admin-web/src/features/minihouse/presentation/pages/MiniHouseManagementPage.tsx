import { useEffect, useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { useAuth } from "../../../auth/presentation/AuthProvider";
import {
  createMiniHouse,
  deleteMiniHouse,
  deleteMiniHouseDocument,
  fetchMiniHouseDocuments,
  fetchMiniHouses,
  activateMiniHouse,
  isLinkedDocument,
  openMiniHouseDocumentFile,
  reviewMiniHouse,
  submitMiniHouseForVerification,
  updateMiniHouse,
  uploadMiniHouseDocument,
  type CreateMiniHousePayload,
  type MiniHouseDocumentItem,
  type UpdateMiniHousePayload,
} from "../../data/datasources/minihouseApi";
import type { MiniHouse } from "../../domain/entities/minihouse";

const VERIFICATION_LABEL: Record<string, string> = {
  DRAFT: "Nháp",
  PENDING: "Chờ duyệt",
  VERIFIED: "Đã xác minh",
  REJECTED: "Bị từ chối",
};

const DOCUMENT_KIND_LABEL: Record<string, string> = {
  Ownership: "Sổ đỏ / giấy tờ sở hữu",
  BusinessLicense: "Giấy phép kinh doanh",
  FireSafety: "Chứng nhận PCCC",
  Other: "Tài liệu khác",
};

/** "PDF", "JPG"… from the extension of the stored file (the private storage key is not shown to the user). */
function fileTypeLabel(fileUrl: string): string {
  const ext = fileUrl.split("?")[0].split(".").pop()?.toUpperCase();
  return ext && ext.length <= 4 ? ext : "tệp";
}

function ExternalIcon() {
  return (
    <svg className="h-3 w-3 shrink-0" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
      <path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6" />
      <polyline points="15 3 21 3 21 9" />
      <line x1="10" y1="14" x2="21" y2="3" />
    </svg>
  );
}

const verificationOf = (house: MiniHouse) => String(house.verificationStatus).toUpperCase();

/** Provinces and cities served: the Mekong Delta and the South. */
const CITIES = [
  "Cần Thơ", "Hồ Chí Minh", "Vĩnh Long", "An Giang", "Kiên Giang", "Sóc Trăng", "Đồng Tháp", "Hậu Giang",
  "Bến Tre", "Tiền Giang", "Trà Vinh", "Bạc Liêu", "Cà Mau", "Long An", "Bình Dương", "Đồng Nai", "Bà Rịa - Vũng Tàu",
];

export function MiniHouseManagementPage() {
  const { user, getAccessToken } = useAuth();

  const [miniHouses, setMiniHouses] = useState<MiniHouse[]>([]);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);

  // Filters
  const [searchTerm, setSearchTerm] = useState("");
  const [cityFilter, setCityFilter] = useState("all");
  const [statusFilter, setStatusFilter] = useState("all");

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

  // Owners manage their houses; administrators only view them and review their documents.
  const isOwner = user?.role === "OWNER";
  const isAdmin = user?.role === "ADMIN";

  // Administrator review of a Mini-House waiting for verification
  const [rejectReason, setRejectReason] = useState("");
  const [rejecting, setRejecting] = useState(false);

  async function loadData() {
    setLoading(true);
    try {
      const token = await getAccessToken();
      const data = await fetchMiniHouses(
        {
          city: cityFilter,
          status: statusFilter,
          search: searchTerm,
          myHouses: user?.role === "OWNER",
        },
        token ?? undefined
      );
      setMiniHouses(data);
    } catch (err: any) {
      setAlert({ type: "error", text: err.message || "Không thể tải danh sách nhà trọ." });
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadData();
  }, [cityFilter, statusFilter]);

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
        setAlert({ type: "success", text: `Đã cập nhật nhà trọ "${updated.name}" thành công!` });
      } else {
        const created = await createMiniHouse(payload, token);
        setMiniHouses((prev) => [created, ...prev]);
        setAlert({ type: "success", text: `Nhà trọ "${created.name}" đã được tạo thành công!` });
      }

      setModalOpen(false);
    } catch (err: any) {
      setAlert({ type: "error", text: err.message || "Có lỗi xảy ra khi lưu nhà trọ." });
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
      setAlert({ type: "success", text: msg || "Nhà trọ đã được chuyển sang trạng thái ngưng hoạt động." });
      setConfirmDeleteId(null);
    } catch (err: any) {
      // Close the confirmation so the reason (occupied rooms, active contracts) is not hidden behind it.
      setConfirmDeleteId(null);
      setAlert({ type: "error", text: err.message || "Không thể vô hiệu hoá nhà trọ." });
      window.scrollTo({ top: 0, behavior: "smooth" });
    } finally {
      setBusy(false);
    }
  }

  async function handleActivate(id: string) {
    setBusy(true);
    setAlert(null);
    try {
      const token = await getAccessToken();
      if (!token) throw new Error("Vui lòng đăng nhập.");
      const updated = await activateMiniHouse(id, token);
      setMiniHouses((prev) => prev.map((h) => (h.id === updated.id ? { ...h, ...updated } : h)));
      setAlert({ type: "success", text: `Nhà trọ "${updated.name}" đã hoạt động trở lại.` });
    } catch (err: any) {
      setAlert({ type: "error", text: err.message || "Không thể kích hoạt lại nhà trọ." });
    } finally {
      setBusy(false);
    }
  }

  async function handleReview(approved: boolean) {
    if (!docsModalHouse) return;
    if (!approved && !rejectReason.trim()) {
      setDocsAlert({ type: "error", text: "Vui lòng nhập lý do từ chối." });
      return;
    }
    setUploadBusy(true);
    setDocsAlert(null);
    try {
      const token = await getAccessToken();
      if (!token) throw new Error("Vui lòng đăng nhập.");
      const updated = await reviewMiniHouse(docsModalHouse.id, approved, rejectReason, token);
      setDocsModalHouse({ ...docsModalHouse, ...updated });
      setMiniHouses((prev) => prev.map((h) => (h.id === updated.id ? { ...h, ...updated } : h)));
      setRejecting(false);
      setRejectReason("");
      setDocsAlert({
        type: "success",
        text: approved ? "Đã duyệt nhà trọ. Chủ trọ sẽ nhận được thông báo." : "Đã từ chối hồ sơ. Chủ trọ sẽ nhận được thông báo kèm lý do.",
      });
    } catch (err: any) {
      setDocsAlert({ type: "error", text: err.message || "Không thể xét duyệt nhà trọ." });
    } finally {
      setUploadBusy(false);
    }
  }

  async function openDocsModal(house: MiniHouse) {
    setRejecting(false);
    setRejectReason("");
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
      setDocsAlert({ type: "error", text: err.message || "Không thể tải tài liệu của nhà trọ." });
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

  async function handleOpenDoc(doc: MiniHouseDocumentItem) {
    if (!docsModalHouse) return;
    // Open the tab now (inside the click) so the browser does not block it, then load the private file into it.
    const tab = window.open("", "_blank");
    try {
      const token = await getAccessToken();
      if (!token) throw new Error("Vui lòng đăng nhập.");
      const url = await openMiniHouseDocumentFile(docsModalHouse.id, doc.id, token);
      if (tab) tab.location.href = url;
      else window.location.assign(url);
      window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (err: any) {
      tab?.close();
      setDocsAlert({ type: "error", text: err.message || "Không mở được tài liệu." });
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
        text: "Nhà trọ đã được gửi phê duyệt thành công! Admin sẽ tiến hành kiểm định hồ sơ.",
      });
      setAlert({
        type: "success",
        text: `Nhà trọ "${updated.name}" đã được chuyển sang trạng thái Chờ duyệt.`,
      });
    } catch (err: any) {
      setDocsAlert({ type: "error", text: err.message || "Không thể gửi yêu cầu phê duyệt." });
    } finally {
      setUploadBusy(false);
    }
  }

  // Calculate overview metrics
  const housePage = usePagination(miniHouses, 20);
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
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 rounded-3xl border border-[#E2E8F0] bg-white p-6 sm:p-8 shadow-card">
        <div>
          <h1 className="text-2xl sm:text-3xl font-extrabold text-[#0F172A]">
            Danh sách nhà trọ
          </h1>
          <p className="mt-1.5 text-xs text-[#64748B]">
            Thông tin nhà trọ, giấy tờ pháp lý và trạng thái xét duyệt.
          </p>
        </div>

        {isOwner && (
          <button
            type="button"
            onClick={openCreateModal}
            className="inline-flex items-center justify-center gap-2 rounded-xl bg-[#2563EB] px-6 py-3 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#1D4ED8] active:scale-95 shrink-0"
          >
            <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5}>
              <line x1="12" y1="5" x2="12" y2="19" />
              <line x1="5" y1="12" x2="19" y2="12" />
            </svg>
            <span>Thêm nhà trọ</span>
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
        <div className="rounded-2xl border border-[#E2E8F0] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#94A3B8]">Số nhà trọ</span>
          <div className="mt-2 text-2xl font-extrabold text-[#0F172A]">{totalBuildings} nhà trọ</div>
          <span className="text-[11px] text-emerald-600 font-semibold">{activeBuildings} đang hoạt động</span>
        </div>

        <div className="rounded-2xl border border-[#E2E8F0] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#94A3B8]">Tổng số phòng</span>
          <div className="mt-2 text-2xl font-extrabold text-[#0F172A]">{totalRooms} phòng</div>
          <span className="text-[11px] text-[#64748B]">Tổng số phòng lưu trú</span>
        </div>

        <div className="rounded-2xl border border-[#E2E8F0] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#94A3B8]">Phòng đang thuê</span>
          <div className="mt-2 text-2xl font-extrabold text-[#2563EB]">{totalOccupied} phòng</div>
          <span className="text-[11px] text-[#64748B]">{totalRooms - totalOccupied} phòng trống</span>
        </div>

        <div className="rounded-2xl border border-[#E2E8F0] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#94A3B8]">Tỷ lệ lấp đầy</span>
          <div className="mt-2 text-2xl font-extrabold text-[#2563EB]">{occupancyRate}%</div>
          <div className="mt-1.5 h-1.5 w-full rounded-full bg-slate-100 overflow-hidden">
            <div className="h-full bg-[#2563EB] rounded-full transition-all" style={{ width: `${occupancyRate}%` }} />
          </div>
        </div>
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          SEARCH & FILTER TOOLBAR
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="flex flex-col sm:flex-row items-center justify-between gap-3 rounded-2xl border border-[#E2E8F0] bg-white p-4 shadow-xs">
        <div className="flex items-center gap-2.5 w-full sm:w-80 rounded-xl border border-slate-200 px-3.5 py-2">
          <svg className="h-4 w-4 text-[#2563EB]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
            <circle cx="11" cy="11" r="8" />
            <line x1="21" y1="21" x2="16.65" y2="16.65" />
          </svg>
          <input
            type="text"
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            placeholder="Tìm theo tên, địa chỉ…"
            className="w-full border-0 bg-transparent p-0 text-xs font-semibold text-[#0F172A] placeholder-slate-400 focus:outline-none"
          />
        </div>

        <div className="flex flex-wrap items-center gap-3 w-full sm:w-auto">
          <div className="flex items-center gap-2">
            <label className="text-xs font-bold text-[#64748B]">Thành phố:</label>
            <select
              value={cityFilter}
              onChange={(e) => setCityFilter(e.target.value)}
              className="rounded-xl border border-slate-200 bg-white px-3 py-1.5 text-xs font-semibold text-[#0F172A] focus:outline-none cursor-pointer"
            >
              <option value="all">Tất cả thành phố</option>
              {CITIES.map((c) => <option key={c} value={c}>{c}</option>)}
            </select>
          </div>

          <div className="flex items-center gap-2">
            <label className="text-xs font-bold text-[#64748B]">Trạng thái:</label>
            <select
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              className="rounded-xl border border-slate-200 bg-white px-3 py-1.5 text-xs font-semibold text-[#0F172A] focus:outline-none cursor-pointer"
            >
              <option value="all">Tất cả trạng thái</option>
              <option value="Active">Đang hoạt động</option>
              <option value="Inactive">Ngừng hoạt động</option>
              <option value="Verified">Đã xác minh</option>
              <option value="Pending">Chờ duyệt</option>
              <option value="Draft">Nháp</option>
            </select>
          </div>
        </div>
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          PROPERTY CARDS LIST
          ━━━━━━━━━━━━━━━━━━━━ */}
      {loading ? (
        <div className="p-12 text-center text-xs text-[#94A3B8] animate-pulse">Đang tải danh sách nhà trọ…</div>
      ) : miniHouses.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-12 text-center">
          <p className="text-sm font-bold text-[#0F172A]">Không có nhà trọ nào phù hợp bộ lọc</p>
          <p className="mt-1 text-xs text-slate-500">Hãy đổi điều kiện tìm kiếm hoặc thêm nhà trọ mới.</p>
        </div>
      ) : (
        <div>
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
          {housePage.items.map((house) => {
            const occPct = house.roomCount > 0 ? Math.round((house.occupiedRooms / house.roomCount) * 100) : 0;
            const isInactive = house.status === "Inactive";
            const verification = String(house.verificationStatus).toUpperCase();

            return (
              <div
                key={house.id}
                className={`flex flex-col overflow-hidden rounded-2xl border border-[#E2E8F0] bg-white shadow-soft transition-all hover:border-[#2563EB]/30 hover:shadow-card ${
                  isInactive ? "bg-slate-50 [&_img]:grayscale" : ""
                }`}
              >
                <div className="relative aspect-[16/10] w-full overflow-hidden bg-slate-100">
                  <img
                    src={house.image || "/assets/editorial-villa.jpg"}
                    alt={house.name}
                    loading="lazy"
                    className="h-full w-full object-cover"
                  />
                  {/* One row: status badges wrap on the left, the city stays on the right without overlapping them. */}
                  <div className="absolute inset-x-2.5 top-2.5 flex items-start justify-between gap-2">
                  <div className="flex min-w-0 flex-wrap gap-1">
                    <span
                      className={`inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-[10px] font-bold text-white shadow-sm ${
                        verification === "VERIFIED"
                          ? "bg-emerald-900/90"
                          : verification === "PENDING"
                          ? "bg-amber-800/90"
                          : verification === "REJECTED"
                          ? "bg-red-800/90"
                          : "bg-slate-800/90"
                      }`}
                    >
                      {verification === "VERIFIED"
                        ? "✓ Đã xác minh"
                        : verification === "PENDING"
                        ? "⏳ Chờ xác minh"
                        : verification === "REJECTED"
                        ? "✕ Bị từ chối"
                        : "Nháp"}
                    </span>
                    {isInactive && (
                      <span className="inline-flex items-center rounded-full bg-slate-700 px-2.5 py-0.5 text-[10px] font-bold text-white">
                        Ngừng hoạt động
                      </span>
                    )}
                  </div>
                  <span className="shrink-0 rounded-full bg-white/95 px-2.5 py-0.5 text-[11px] font-extrabold text-[#2563EB] shadow-sm">
                    {house.city || "Việt Nam"}
                  </span>
                  </div>
                </div>

                <div className="flex flex-1 flex-col p-4">
                  <h3 className="truncate text-[15px] font-bold text-[#0F172A]" title={house.name}>{house.name}</h3>
                  <p className="mt-1 flex items-center gap-1 text-[11px] text-[#64748B]" title={[house.address, house.ward, house.district, house.city].filter(Boolean).join(", ")}>
                    <svg className="h-3 w-3 shrink-0 text-[#2563EB]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
                      <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" />
                      <circle cx="12" cy="10" r="3" />
                    </svg>
                    <span className="truncate">{[house.address, house.ward, house.district].filter(Boolean).join(", ")}</span>
                  </p>
                  {verification === "REJECTED" && house.rejectReason ? (
                    <p className="mt-2 line-clamp-2 rounded-md bg-red-50 px-2 py-1 text-[11px] text-red-700" title={house.rejectReason}>
                      Lý do từ chối: {house.rejectReason}
                    </p>
                  ) : house.description && (
                    <p className="mt-2 line-clamp-2 text-[11px] leading-relaxed text-slate-500">{house.description}</p>
                  )}

                  {/* Occupancy */}
                  <div className="mt-3">
                    <div className="mb-1 flex items-center justify-between text-[11px] font-bold text-[#0F172A]">
                      <span>Đang thuê {house.occupiedRooms}/{house.roomCount} phòng</span>
                      <span className="text-[#2563EB]">{occPct}%</span>
                    </div>
                    <div className="h-1.5 w-full overflow-hidden rounded-full bg-slate-200">
                      <div
                        className={`h-full rounded-full ${occPct > 85 ? "bg-emerald-600" : occPct > 50 ? "bg-blue-600" : "bg-amber-500"}`}
                        style={{ width: `${occPct}%` }}
                      />
                    </div>
                  </div>

                  {/* Actions */}
                  <div className="mt-auto space-y-2 pt-4">
                    {isOwner && (
                      <Link
                        to={`/rooms?miniHouseId=${house.id}`}
                        className="block rounded-lg bg-[#2563EB] px-3 py-2 text-center text-xs font-bold text-white hover:bg-[#1D4ED8]"
                      >
                        Xem phòng trọ
                      </Link>
                    )}
                    <div className={`grid gap-1.5 ${isOwner ? "grid-cols-3" : "grid-cols-1"}`}>
                        <button
                          type="button"
                          onClick={() => openDocsModal(house)}
                          title="Tài liệu pháp lý & gửi duyệt"
                          className="rounded-lg border border-blue-200 bg-blue-50 px-2 py-1.5 text-[11px] font-bold text-[#2563EB] hover:bg-blue-100"
                        >
                          Hồ sơ
                        </button>
                        {isOwner && (<>
                        <button
                          type="button"
                          onClick={() => openEditModal(house)}
                          className="rounded-lg border border-slate-200 px-2 py-1.5 text-[11px] font-semibold text-slate-700 hover:bg-slate-50"
                        >
                          Sửa
                        </button>
                        {isInactive ? (
                          <button
                            type="button"
                            onClick={() => handleActivate(house.id)}
                            disabled={busy}
                            title="Cho nhà trọ hoạt động trở lại"
                            className="rounded-lg border border-emerald-200 px-2 py-1.5 text-[11px] font-semibold text-emerald-700 hover:bg-emerald-50 disabled:opacity-40"
                          >
                            Kích hoạt
                          </button>
                        ) : (
                          <button
                            type="button"
                            onClick={() => setConfirmDeleteId(house.id)}
                            title="Ngừng hoạt động"
                            className="rounded-lg border border-red-200 px-2 py-1.5 text-[11px] font-semibold text-red-600 hover:bg-red-50"
                          >
                            Ngừng
                          </button>
                        )}
                        </>)}
                    </div>
                  </div>
                </div>
              </div>
            );
          })}
        </div>
        <Pagination state={housePage} unit="nhà trọ" className="mt-2" />
        </div>
      )}

      {/* ━━━━━━━━━━━━━━━━━━━━
          CREATE / EDIT MODAL
          ━━━━━━━━━━━━━━━━━━━━ */}
      {modalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 backdrop-blur-xs p-4 overflow-y-auto">
          <div className="relative w-full max-w-xl rounded-3xl bg-white p-6 sm:p-8 shadow-2xl animate-in fade-in zoom-in-95">
            <h3 className="text-xl font-bold text-[#0F172A]">
              {editingHouse ? "Sửa thông tin nhà trọ" : "Thêm nhà trọ mới"}
            </h3>
            <p className="text-xs text-[#64748B] mt-1">
              {editingHouse
                ? "Cập nhật thông tin, địa chỉ và toạ độ của nhà trọ."
                : "Nhập thông tin nhà trọ để bắt đầu thêm phòng và xếp cư dân."}
            </p>

            <form onSubmit={handleSubmit} className="mt-6 space-y-4">
              <div>
                <label className="block text-xs font-bold text-[#0F172A] mb-1">
                  Building Name <span className="text-red-500">*</span>
                </label>
                <input
                  required
                  type="text"
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  placeholder="VD: Nhà trọ Hoa Sen"
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#0F172A] focus:border-[#2563EB] focus:outline-none"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-[#0F172A] mb-1">
                  Street Address <span className="text-red-500">*</span>
                </label>
                <input
                  required
                  type="text"
                  value={address}
                  onChange={(e) => setAddress(e.target.value)}
                  placeholder="VD: 56 Nguyễn Thị Minh Khai"
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#0F172A] focus:border-[#2563EB] focus:outline-none"
                />
              </div>

              <div className="grid grid-cols-3 gap-3">
                <div>
                  <label className="block text-xs font-bold text-[#0F172A] mb-1">Phường/Xã</label>
                  <input
                    type="text"
                    value={ward}
                    onChange={(e) => setWard(e.target.value)}
                    placeholder="VD: Xuân Khánh"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#0F172A] focus:border-[#2563EB] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-[#0F172A] mb-1">Quận/Huyện</label>
                  <input
                    type="text"
                    value={district}
                    onChange={(e) => setDistrict(e.target.value)}
                    placeholder="VD: Ninh Kiều"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#0F172A] focus:border-[#2563EB] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-[#0F172A] mb-1">Tỉnh/Thành phố</label>
                  <select
                    value={city}
                    onChange={(e) => setCity(e.target.value)}
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#0F172A] focus:border-[#2563EB] focus:outline-none"
                  >
                    {CITIES.map((c) => <option key={c} value={c}>{c}</option>)}
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-[#0F172A] mb-1">Vĩ độ</label>
                  <input
                    type="number"
                    step="0.000001"
                    value={latitude}
                    onChange={(e) => setLatitude(e.target.value)}
                    placeholder="VD: 10.0299"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#0F172A] focus:border-[#2563EB] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-[#0F172A] mb-1">Kinh độ</label>
                  <input
                    type="number"
                    step="0.000001"
                    value={longitude}
                    onChange={(e) => setLongitude(e.target.value)}
                    placeholder="VD: 105.7706"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#0F172A] focus:border-[#2563EB] focus:outline-none"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-[#0F172A] mb-1">Mô tả</label>
                <textarea
                  rows={3}
                  value={description}
                  onChange={(e) => setDescription(e.target.value)}
                  placeholder="Tiện ích nổi bật, an ninh, chỗ để xe, điện mặt trời…"
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#0F172A] focus:border-[#2563EB] focus:outline-none"
                />
              </div>

              <div className="flex justify-end gap-3 pt-3">
                <button
                  type="button"
                  disabled={busy}
                  onClick={() => setModalOpen(false)}
                  className="rounded-full border border-slate-300 px-5 py-2 text-xs font-bold text-slate-700 hover:bg-slate-50 transition-colors"
                >
                  Huỷ
                </button>
                <button
                  type="submit"
                  disabled={busy}
                  className="rounded-full bg-[#2563EB] px-6 py-2 text-xs font-bold text-white shadow-sm hover:bg-[#1D4ED8] transition-all disabled:opacity-50"
                >
                  {busy ? "Đang lưu…" : editingHouse ? "Cập nhật nhà trọ" : "Lưu nhà trọ"}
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
                  <h3 className="text-xl font-bold text-[#0F172A]">{docsModalHouse.name}</h3>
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
                    {VERIFICATION_LABEL[verificationOf(docsModalHouse)] ?? docsModalHouse.verificationStatus}
                  </span>
                </div>
                <p className="mt-1 text-xs text-[#64748B]">
                  Tài liệu pháp lý, giấy tờ sở hữu & quy trình phê duyệt nhà trọ.
                </p>
                {verificationOf(docsModalHouse) === "REJECTED" && docsModalHouse.rejectReason && (
                  <p className="mt-2 rounded-lg bg-red-50 px-3 py-2 text-xs text-red-700">
                    <b>Lý do từ chối:</b> {docsModalHouse.rejectReason}
                  </p>
                )}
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
                        <span className="rounded-md bg-white px-2 py-0.5 text-[10px] font-bold text-[#2563EB] border border-slate-200">
                          {DOCUMENT_KIND_LABEL[doc.kind] ?? doc.kind}
                        </span>
                        {isLinkedDocument(doc) ? (
                          <a
                            href={doc.fileUrl}
                            target="_blank"
                            rel="noreferrer"
                            className="font-semibold text-slate-800 hover:text-[#2563EB] hover:underline flex items-center gap-1"
                          >
                            <span className="truncate max-w-[240px] sm:max-w-xs">{doc.fileUrl}</span>
                            <ExternalIcon />
                          </a>
                        ) : (
                          <button
                            type="button"
                            onClick={() => handleOpenDoc(doc)}
                            title="Mở tệp (chỉ chủ trọ và quản trị viên xem được)"
                            className="font-semibold text-slate-800 hover:text-[#2563EB] hover:underline flex items-center gap-1 text-left"
                          >
                            <span className="truncate max-w-[240px] sm:max-w-xs">
                              Tệp đã tải lên ({fileTypeLabel(doc.fileUrl)}) · {new Date(doc.uploadedAt).toLocaleString("vi-VN", { dateStyle: "short", timeStyle: "short" })}
                            </span>
                            <ExternalIcon />
                          </button>
                        )}
                      </div>

                      <button
                        type="button"
                        disabled={uploadBusy || verificationOf(docsModalHouse) === "PENDING"}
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

            {/* Upload form (hidden while the file is under review) */}
            {verificationOf(docsModalHouse) !== "PENDING" && (
            <form onSubmit={handleUploadDoc} className="mt-5 rounded-2xl border border-slate-200 bg-slate-50/50 p-4 space-y-3">
              <h4 className="text-xs font-bold text-[#0F172A]">Tải lên tài liệu mới</h4>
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
                      Chọn tệp
                      <input
                        type="file"
                        accept=".pdf,.jpg,.jpeg,.png,.webp,application/pdf,image/jpeg,image/png,image/webp"
                        title="PDF hoặc ảnh JPG, PNG, WEBP, tối đa 10 MB"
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
            )}

            {isAdmin && verificationOf(docsModalHouse) === "PENDING" && (
              <div className="mt-5 rounded-2xl border border-amber-200 bg-amber-50/60 p-4">
                <h4 className="text-xs font-bold text-[#0F172A]">Xét duyệt hồ sơ</h4>
                <p className="mt-1 text-xs text-slate-600">Kiểm tra các tài liệu ở trên rồi duyệt hoặc từ chối. Chủ trọ sẽ nhận được thông báo.</p>
                {rejecting && (
                  <textarea
                    value={rejectReason}
                    onChange={(e) => setRejectReason(e.target.value)}
                    maxLength={300}
                    rows={3}
                    placeholder="Lý do từ chối (bắt buộc, tối đa 300 ký tự)"
                    className="mt-3 w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-xs focus:outline-none focus:ring-2 focus:ring-red-100"
                  />
                )}
                <div className="mt-3 flex flex-wrap justify-end gap-2">
                  {rejecting ? (
                    <>
                      <button type="button" disabled={uploadBusy} onClick={() => setRejecting(false)}
                        className="rounded-full border border-slate-300 bg-white px-4 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50">
                        Huỷ
                      </button>
                      <button type="button" disabled={uploadBusy} onClick={() => handleReview(false)}
                        className="rounded-full bg-red-600 px-5 py-2 text-xs font-bold text-white hover:bg-red-700 disabled:opacity-50">
                        Xác nhận từ chối
                      </button>
                    </>
                  ) : (
                    <>
                      <button type="button" disabled={uploadBusy} onClick={() => setRejecting(true)}
                        className="rounded-full border border-red-200 bg-white px-4 py-2 text-xs font-bold text-red-600 hover:bg-red-50">
                        Từ chối
                      </button>
                      <button type="button" disabled={uploadBusy} onClick={() => handleReview(true)}
                        className="rounded-full bg-emerald-600 px-5 py-2 text-xs font-bold text-white hover:bg-emerald-700 disabled:opacity-50">
                        Duyệt nhà trọ
                      </button>
                    </>
                  )}
                </div>
              </div>
            )}

            {/* Submit for Verification Action */}
            <div className="mt-6 flex flex-col sm:flex-row items-center justify-between gap-3 border-t border-slate-100 pt-5">
              <div className="text-xs text-slate-600">
                {docsModalHouse.verificationStatus === "Pending" ? (
                  <span className="text-amber-700 font-semibold">
                    ⏳ {isAdmin ? "Hồ sơ đang chờ bạn xét duyệt." : "Hồ sơ đang chờ quản trị viên xét duyệt. Tài liệu tạm khoá trong thời gian này."}
                  </span>
                ) : docsModalHouse.verificationStatus === "Verified" ? (
                  <span className="text-emerald-700 font-semibold">
                    ✓ Nhà trọ đã được duyệt chính thức và niêm yết trên hệ thống.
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
                  className="rounded-full bg-[#2563EB] px-6 py-2.5 text-xs font-bold text-white shadow-sm hover:bg-[#1D4ED8] transition-all disabled:opacity-50 shrink-0"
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
            <h3 className="text-base font-bold text-red-600">Xác nhận vô hiệu hoá nhà trọ</h3>
            <p className="mt-2 text-xs text-slate-600">
              Bạn có chắc chắn muốn chuyển nhà trọ này sang trạng thái ngưng hoạt động? Hành động này sẽ ẩn nhà trọ khỏi danh sách cho thuê. Lưu ý: nhà trọ chỉ có thể vô hiệu hoá khi không còn phòng đang có người ở và không còn hợp đồng thuê đang hiệu lực.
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
