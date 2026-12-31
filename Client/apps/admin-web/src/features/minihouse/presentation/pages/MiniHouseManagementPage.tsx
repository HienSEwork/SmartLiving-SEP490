import { WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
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
import { loadProvinces, type Province } from "../../data/adminUnits";
import { AddressFields } from "../components/AddressFields";
import { formatDateTime } from "../../../../shared/lib/format";
import { useToastMessage } from "../../../../shared/ui/Toaster";
import { t } from "../../../../shared/i18n/language";
import { hasAllowedContent } from "../../../../shared/lib/fileType";

const VERIFICATION_LABEL: Record<string, string> = {
  DRAFT: t("Nháp"),
  PENDING: t("Chờ duyệt"),
  VERIFIED: t("Đã xác minh"),
  REJECTED: t("Bị từ chối"),
};

const DOCUMENT_KIND_LABEL: Record<string, string> = {
  Ownership: t("Sổ đỏ / giấy tờ sở hữu"),
  BusinessLicense: t("Giấy phép kinh doanh"),
  FireSafety: t("Chứng nhận PCCC"),
  Other: t("Tài liệu khác"),
};

/** "PDF", "JPG"… from the extension of the stored file (the private storage key is not shown to the user). */
function fileTypeLabel(fileUrl: string): string {
  const ext = fileUrl.split("?")[0].split(".").pop()?.toUpperCase();
  return ext && ext.length <= 4 ? ext : t("tệp");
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

/** Documents can change only before a decision or after a rejection; the API enforces the same rule. */
const documentsEditable = (house: MiniHouse) => ["DRAFT", "REJECTED"].includes(verificationOf(house));

const sameText = (a?: string | null, b?: string | null) => (a ?? "").trim().toLowerCase() === (b ?? "").trim().toLowerCase();

/** Stored with the house, so it is the Vietnamese name in both languages. */
const DEFAULT_CITY = "Cần Thơ";

export function MiniHouseManagementPage() {
  const { user, getAccessToken } = useAuth();

  const [provinces, setProvinces] = useState<Province[]>([]);
  useEffect(() => {
    let current = true;
    // Without the list the form still shows and saves what was typed before.
    loadProvinces().then((list) => { if (current) setProvinces(list); }).catch(() => undefined);
    return () => { current = false; };
  }, []);

  const [miniHouses, setMiniHouses] = useState<MiniHouse[]>([]);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);

  // Filters
  const [searchTerm, setSearchTerm] = useState("");
  const [cityFilter, setCityFilter] = useState("all");
  const [statusFilter, setStatusFilter] = useState("all");

  // Alerts
  const [alert, setAlert] = useState<{ type: "success" | "error"; text: string } | null>(null);
  useToastMessage(alert, () => setAlert(null));

  // Modal state (create vs edit)
  const [modalOpen, setModalOpen] = useState(false);
  const [editingHouse, setEditingHouse] = useState<MiniHouse | null>(null);

  // Form fields
  const [name, setName] = useState("");
  const [address, setAddress] = useState("");
  const [ward, setWard] = useState("");
  const [district, setDistrict] = useState("");
  const [city, setCity] = useState(DEFAULT_CITY);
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
  useToastMessage(docsAlert, () => setDocsAlert(null));

  // Owners manage their houses; administrators only view them and review their documents.
  const isOwner = user?.role === "OWNER";
  const isAdmin = user?.role === "ADMIN";

  // Administrator review of a Mini-House waiting for verification
  const [rejectReason, setRejectReason] = useState("");
  const [rejecting, setRejecting] = useState(false);

  // Houses saved before the merger keep their old province name until the owner updates them.
  const cityOptions = [...new Set([...provinces.map((p) => p.name), ...miniHouses.map((h) => h.city ?? "").filter(Boolean)])]
    .sort((a, b) => a.localeCompare(b, "vi"));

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
      setAlert({ type: "error", text: err.message || t("Không thể tải danh sách nhà trọ.") });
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
    setCity(DEFAULT_CITY);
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
    setCity(house.city || DEFAULT_CITY);
    setLatitude(house.latitude != null ? String(house.latitude) : "");
    setLongitude(house.longitude != null ? String(house.longitude) : "");
    setDescription(house.description || "");
    setModalOpen(true);
  }

  // BR-11: the verification covers the address, so a verified house that moves has to be reviewed again.
  const losesVerification = !!editingHouse && verificationOf(editingHouse) === "VERIFIED"
    && !(sameText(address, editingHouse.address) && sameText(ward, editingHouse.ward) && sameText(city, editingHouse.city));

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    if (!latitude !== !longitude) {
      setAlert({ type: "error", text: t("Vui lòng nhập đủ cả vĩ độ và kinh độ, hoặc để trống cả hai.") });
      return;
    }
    setBusy(true);
    setAlert(null);

    try {
      const token = await getAccessToken();
      if (!token) {
        throw new Error(t("Vui lòng đăng nhập để thực hiện chức năng này."));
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
        setAlert({
          type: "success",
          text: losesVerification
            ? t("Đã cập nhật nhà trọ \"{0}\". Địa chỉ đã đổi nên cần gửi duyệt lại hồ sơ.", updated.name)
            : t("Đã cập nhật nhà trọ \"{0}\" thành công!", updated.name),
        });
      } else {
        const created = await createMiniHouse(payload, token);
        setMiniHouses((prev) => [created, ...prev]);
        setAlert({ type: "success", text: t("Nhà trọ \"{0}\" đã được tạo thành công!", created.name) });
      }

      setModalOpen(false);
    } catch (err: any) {
      setAlert({ type: "error", text: err.message || t("Có lỗi xảy ra khi lưu nhà trọ.") });
    } finally {
      setBusy(false);
    }
  }

  async function handleDelete(id: string) {
    setBusy(true);
    setAlert(null);
    try {
      const token = await getAccessToken();
      if (!token) throw new Error(t("Vui lòng đăng nhập."));

      const msg = await deleteMiniHouse(id, token);
      // Reloaded because deactivating also withdraws a file that was waiting for review.
      await loadData();
      setAlert({ type: "success", text: msg || t("Nhà trọ đã được chuyển sang trạng thái ngưng hoạt động.") });
      setConfirmDeleteId(null);
    } catch (err: any) {
      // Close the confirmation so the reason (occupied rooms, active contracts) is not hidden behind it.
      setConfirmDeleteId(null);
      setAlert({ type: "error", text: err.message || t("Không thể vô hiệu hoá nhà trọ.") });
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
      if (!token) throw new Error(t("Vui lòng đăng nhập."));
      const updated = await activateMiniHouse(id, token);
      setMiniHouses((prev) => prev.map((h) => (h.id === updated.id ? { ...h, ...updated } : h)));
      setAlert({ type: "success", text: t("Nhà trọ \"{0}\" đã hoạt động trở lại.", updated.name) });
    } catch (err: any) {
      setAlert({ type: "error", text: err.message || t("Không thể kích hoạt lại nhà trọ.") });
    } finally {
      setBusy(false);
    }
  }

  async function handleReview(approved: boolean) {
    if (!docsModalHouse) return;
    if (!approved && !rejectReason.trim()) {
      setDocsAlert({ type: "error", text: t("Vui lòng nhập lý do từ chối.") });
      return;
    }
    setUploadBusy(true);
    setDocsAlert(null);
    try {
      const token = await getAccessToken();
      if (!token) throw new Error(t("Vui lòng đăng nhập."));
      const updated = await reviewMiniHouse(docsModalHouse.id, approved, rejectReason, token);
      setDocsModalHouse({ ...docsModalHouse, ...updated });
      setMiniHouses((prev) => prev.map((h) => (h.id === updated.id ? { ...h, ...updated } : h)));
      setRejecting(false);
      setRejectReason("");
      setDocsAlert({
        type: "success",
        text: approved ? t("Đã duyệt nhà trọ. Chủ trọ sẽ nhận được thông báo.") : t("Đã từ chối hồ sơ. Chủ trọ sẽ nhận được thông báo kèm lý do."),
      });
    } catch (err: any) {
      setDocsAlert({ type: "error", text: err.message || t("Không thể xét duyệt nhà trọ.") });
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
      if (!token) throw new Error(t("Vui lòng đăng nhập."));
      const list = await fetchMiniHouseDocuments(house.id, token);
      setDocsList(list);
    } catch (err: any) {
      setDocsAlert({ type: "error", text: err.message || t("Không thể tải tài liệu của nhà trọ.") });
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
      setDocsAlert({ type: "error", text: t("Vui lòng chọn tệp tin hoặc nhập đường dẫn tài liệu.") });
      return;
    }
    if (uploadFile && uploadFile.size > 10 * 1024 * 1024) {
      setDocsAlert({ type: "error", text: t("Dung lượng tệp tối đa cho phép là 10 MB.") });
      return;
    }
    if (uploadFile && !(await hasAllowedContent(uploadFile, ["application/pdf", "image/jpeg", "image/png", "image/webp"]))) {
      setDocsAlert({ type: "error", text: t("Tệp không đúng định dạng (có thể đã bị đổi đuôi). Tài liệu phải là tệp PDF hoặc ảnh (JPG, PNG, WEBP).") });
      return;
    }

    if (!uploadFile && !/^https?:\/\/[^/\s]+/i.test(uploadUrl.trim())) {
      setDocsAlert({ type: "error", text: t("Đường dẫn tài liệu phải bắt đầu bằng https:// hoặc http://. Nếu là tệp trên máy, hãy bấm Chọn tệp.") });
      return;
    }

    setUploadBusy(true);
    setDocsAlert(null);
    try {
      const token = await getAccessToken();
      if (!token) throw new Error(t("Vui lòng đăng nhập."));

      const newDoc = await uploadMiniHouseDocument(
        docsModalHouse.id,
        uploadKind,
        uploadFile || uploadUrl.trim(),
        token
      );
      setDocsList((prev) => [newDoc, ...prev]);
      setDocsAlert({ type: "success", text: t("Đã tải lên tài liệu pháp lý thành công!") });
      setUploadUrl("");
      setUploadFile(null);
    } catch (err: any) {
      setDocsAlert({ type: "error", text: err.message || t("Không thể tải lên tài liệu.") });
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
      if (!token) throw new Error(t("Vui lòng đăng nhập."));
      const url = await openMiniHouseDocumentFile(docsModalHouse.id, doc.id, token);
      if (tab) tab.location.href = url;
      else window.location.assign(url);
      window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (err: any) {
      tab?.close();
      setDocsAlert({ type: "error", text: err.message || t("Không mở được tài liệu.") });
    }
  }

  async function handleDeleteDoc(docId: string) {
    if (!docsModalHouse) return;
    setUploadBusy(true);
    setDocsAlert(null);
    try {
      const token = await getAccessToken();
      if (!token) throw new Error(t("Vui lòng đăng nhập."));

      await deleteMiniHouseDocument(docsModalHouse.id, docId, token);
      setDocsList((prev) => prev.filter((d) => d.id !== docId));
      setDocsAlert({ type: "success", text: t("Đã xoá tài liệu thành công.") });
    } catch (err: any) {
      setDocsAlert({ type: "error", text: err.message || t("Không thể xoá tài liệu.") });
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
      if (!token) throw new Error(t("Vui lòng đăng nhập."));

      const updated = await submitMiniHouseForVerification(docsModalHouse.id, token);
      setDocsModalHouse(updated);
      setMiniHouses((prev) => prev.map((h) => (h.id === updated.id ? { ...h, ...updated } : h)));
      setDocsAlert({
        type: "success",
        text: t("Nhà trọ đã được gửi phê duyệt thành công! Admin sẽ tiến hành kiểm định hồ sơ."),
      });
    } catch (err: any) {
      setDocsAlert({ type: "error", text: err.message || t("Không thể gửi yêu cầu phê duyệt.") });
    } finally {
      setUploadBusy(false);
    }
  }

  // Calculate overview metrics
  const housePage = usePagination(miniHouses, 20);
  const totalBuildings = miniHouses.length;
  const activeBuildings = miniHouses.filter((h) => h.status !== "Inactive").length;
  // Rooms of a closed house cannot be rented, so they are neither vacant nor part of the occupancy rate.
  const openHouses = miniHouses.filter((h) => h.status !== "Inactive");
  const totalRooms = openHouses.reduce((acc, h) => acc + (h.roomCount || 0), 0);
  const totalOccupied = openHouses.reduce((acc, h) => acc + (h.occupiedRooms || 0), 0);
  const occupancyRate = totalRooms > 0 ? Math.round((totalOccupied / totalRooms) * 100) : 0;

  return (
    <div className="space-y-6">
      {/* ━━━━━━━━━━━━━━━━━━━━
          PAGE HEADER & BREADCRUMBS
          ━━━━━━━━━━━━━━━━━━━━ */}
      <WorkspaceHeading title={t("Nhà trọ")} description={t("Thông tin nhà trọ, số phòng và tình trạng xác minh hồ sơ.")} actions={isOwner && (
        <button
            type="button"
            onClick={openCreateModal}
            className="inline-flex items-center justify-center gap-2 rounded-xl bg-brand-600 px-6 py-3 text-xs font-bold text-white shadow-sm transition-all hover:bg-brand-700 active:scale-95 shrink-0"
          >
            <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5}>
              <line x1="12" y1="5" x2="12" y2="19" />
              <line x1="5" y1="12" x2="19" y2="12" />
            </svg>
            <span>{t("Thêm nhà trọ")}</span>
          </button>
      )} />

      {/* ━━━━━━━━━━━━━━━━━━━━
          ALERTS
          ━━━━━━━━━━━━━━━━━━━━ */}

      {/* ━━━━━━━━━━━━━━━━━━━━
          METRIC KPI TILES
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="grid grid-cols-2 gap-4 sm:grid-cols-4">
        <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-slate-400">{t("Số nhà trọ")}</span>
          <div className="mt-2 text-2xl font-extrabold text-slate-900">{totalBuildings} {t("nhà trọ")}</div>
          <span className="text-[11px] text-emerald-600 font-semibold">{activeBuildings} {t("đang hoạt động")}</span>
        </div>

        <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-slate-400">{t("Tổng số phòng")}</span>
          <div className="mt-2 text-2xl font-extrabold text-slate-900">{totalRooms} {t("phòng")}</div>
          <span className="text-[11px] text-slate-500">{t("Tổng số phòng lưu trú")}</span>
        </div>

        <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-slate-400">{t("Phòng đang thuê")}</span>
          <div className="mt-2 text-2xl font-extrabold text-brand-600">{totalOccupied} {t("phòng")}</div>
          <span className="text-[11px] text-slate-500">{totalRooms - totalOccupied} {t("phòng trống")}</span>
        </div>

        <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-slate-400">{t("Tỷ lệ lấp đầy")}</span>
          <div className="mt-2 text-2xl font-extrabold text-brand-600">{occupancyRate}%</div>
          <div className="mt-1.5 h-1.5 w-full rounded-full bg-slate-100 overflow-hidden">
            <div className="h-full bg-brand-600 rounded-full transition-all" style={{ width: `${occupancyRate}%` }} />
          </div>
        </div>
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          SEARCH & FILTER TOOLBAR
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="flex flex-col sm:flex-row items-center justify-between gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-xs">
        <div className="flex items-center gap-2.5 w-full sm:w-80 rounded-xl border border-slate-200 px-3.5 py-2">
          <svg className="h-4 w-4 text-brand-600" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
            <circle cx="11" cy="11" r="8" />
            <line x1="21" y1="21" x2="16.65" y2="16.65" />
          </svg>
          <input
            type="text"
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            placeholder={t("Tìm theo tên, địa chỉ…")}
            className="w-full border-0 bg-transparent p-0 text-xs font-semibold text-slate-900 placeholder-slate-400 focus:outline-none"
          />
        </div>

        <div className="flex flex-wrap items-center gap-3 w-full sm:w-auto">
          <div className="flex items-center gap-2">
            <label className="text-xs font-bold text-slate-500">{t("Thành phố:")}</label>
            <select
              value={cityFilter}
              onChange={(e) => setCityFilter(e.target.value)}
              className="rounded-xl border border-slate-200 bg-white px-3 py-1.5 text-xs font-semibold text-slate-900 focus:outline-none cursor-pointer"
            >
              <option value="all">{t("Tất cả thành phố")}</option>
              {cityOptions.map((c) => <option key={c} value={c}>{c}</option>)}
            </select>
          </div>

          <div className="flex items-center gap-2">
            <label className="text-xs font-bold text-slate-500">{t("Trạng thái:")}</label>
            <select
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              className="rounded-xl border border-slate-200 bg-white px-3 py-1.5 text-xs font-semibold text-slate-900 focus:outline-none cursor-pointer"
            >
              <option value="all">{t("Tất cả trạng thái")}</option>
              <option value="Active">{t("Đang hoạt động")}</option>
              <option value="Inactive">{t("Ngừng hoạt động")}</option>
              <option value="Verified">{t("Đã xác minh")}</option>
              <option value="Pending">{t("Chờ duyệt")}</option>
              <option value="Rejected">{t("Bị từ chối")}</option>
              <option value="Draft">{t("Nháp")}</option>
            </select>
          </div>
        </div>
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          PROPERTY CARDS LIST
          ━━━━━━━━━━━━━━━━━━━━ */}
      {loading ? (
        <div className="p-12 text-center text-xs text-slate-400 animate-pulse">{t("Đang tải danh sách nhà trọ…")}</div>
      ) : miniHouses.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-12 text-center">
          <p className="text-sm font-bold text-slate-900">{t("Không có nhà trọ nào phù hợp bộ lọc")}</p>
          <p className="mt-1 text-xs text-slate-500">{t("Hãy đổi điều kiện tìm kiếm hoặc thêm nhà trọ mới.")}</p>
        </div>
      ) : (
        <div>
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3">
          {housePage.items.map((house) => {
            const occPct = house.roomCount > 0 ? Math.round((house.occupiedRooms / house.roomCount) * 100) : 0;
            const isInactive = house.status === "Inactive";
            const verification = String(house.verificationStatus).toUpperCase();

            return (
              <div
                key={house.id}
                className={`flex flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-soft transition-all hover:border-brand-600/30 hover:shadow-card ${
                  isInactive ? "bg-slate-50 [&_img]:grayscale" : ""
                }`}
              >
                <div className="relative aspect-[2/1] w-full overflow-hidden bg-sky-50">
                  <img
                    src={house.image || "/loi-ve/dashboard-art/rooms.svg"}
                    alt={house.name}
                    loading="lazy"
                    className={house.image ? "h-full w-full object-cover" : "h-full w-full object-contain p-4"}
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
                        ? t("✓ Đã xác minh")
                        : verification === "PENDING"
                        ? t("⏳ Chờ xác minh")
                        : verification === "REJECTED"
                        ? t("✕ Bị từ chối")
                        : t("Nháp")}
                    </span>
                    {isInactive && (
                      <span className="inline-flex items-center rounded-full bg-slate-700 px-2.5 py-0.5 text-[10px] font-bold text-white">
                        {t("Ngừng hoạt động")}
                      </span>
                    )}
                  </div>
                  <span className="shrink-0 rounded-full bg-white/95 px-2.5 py-0.5 text-[11px] font-semibold text-brand-700 shadow-sm">
                    {house.city || t("Việt Nam")}
                  </span>
                  </div>
                </div>

                <div className="flex flex-1 flex-col p-4">
                  <h3 className="break-words text-lg font-semibold text-slate-900" title={house.name}>{house.name}</h3>
                  <p className="mt-1 flex items-center gap-1 text-[11px] text-slate-500" title={[house.address, house.ward, house.district, house.city].filter(Boolean).join(", ")}>
                    <svg className="h-3 w-3 shrink-0 text-brand-600" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} aria-hidden="true">
                      <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" />
                      <circle cx="12" cy="10" r="3" />
                    </svg>
                    <span className="truncate">{[house.address, house.ward, house.district].filter(Boolean).join(", ")}</span>
                  </p>
                  {verification === "REJECTED" && house.rejectReason ? (
                    <p className="mt-2 line-clamp-2 rounded-md bg-red-50 px-2 py-1 text-[11px] text-red-700" title={house.rejectReason}>
                      {t("Lý do từ chối:")} {house.rejectReason}
                    </p>
                  ) : house.description && (
                    <p className="mt-2 line-clamp-2 text-[11px] leading-relaxed text-slate-500">{house.description}</p>
                  )}

                  {/* Occupancy */}
                  <div className="mt-3">
                    <div className="mb-1 flex items-center justify-between text-[11px] font-bold text-slate-900">
                      <span>{t("Đang thuê")} {house.occupiedRooms}/{house.roomCount} {t("phòng")}</span>
                      <span className="text-brand-600">{occPct}%</span>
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
                    {isOwner && isInactive && (
                      <p className="rounded-lg bg-slate-100 px-3 py-2 text-center text-xs font-semibold text-slate-600">
                        {t("Kích hoạt lại để quản lý phòng")}
                      </p>
                    )}
                    {isOwner && !isInactive && (
                      <Link
                        to={`/rooms?miniHouseId=${house.id}`}
                        className="block rounded-lg bg-brand-600 px-3 py-2 text-center text-xs font-bold text-white hover:bg-brand-700"
                      >
                        {t("Xem phòng trọ")}
                      </Link>
                    )}
                    <div className={`grid gap-1.5 ${isOwner ? "grid-cols-3" : "grid-cols-1"}`}>
                        <button
                          type="button"
                          onClick={() => openDocsModal(house)}
                          title={t("Tài liệu pháp lý & gửi duyệt")}
                          className="rounded-lg border border-blue-200 bg-blue-50 px-2 py-1.5 text-[11px] font-bold text-brand-600 hover:bg-blue-100"
                        >
                          {t("Hồ sơ")}
                        </button>
                        {isOwner && (<>
                        <button
                          type="button"
                          onClick={() => openEditModal(house)}
                          disabled={verification === "PENDING"}
                          title={verification === "PENDING" ? t("Hồ sơ đang chờ duyệt nên chưa sửa được thông tin") : undefined}
                          className="rounded-lg border border-slate-200 px-2 py-1.5 text-[11px] font-semibold text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-40"
                        >
                          {t("Sửa")}
                        </button>
                        {isInactive ? (
                          <button
                            type="button"
                            onClick={() => handleActivate(house.id)}
                            disabled={busy}
                            title={t("Cho nhà trọ hoạt động trở lại")}
                            className="rounded-lg border border-emerald-200 px-2 py-1.5 text-[11px] font-semibold text-emerald-700 hover:bg-emerald-50 disabled:opacity-40"
                          >
                            {t("Kích hoạt")}
                          </button>
                        ) : (
                          <button
                            type="button"
                            onClick={() => setConfirmDeleteId(house.id)}
                            title={t("Ngừng hoạt động")}
                            className="rounded-lg border border-red-200 px-2 py-1.5 text-[11px] font-semibold text-red-600 hover:bg-red-50"
                          >
                            {t("Ngừng")}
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
        <Pagination state={housePage} unit={t("nhà trọ")} className="mt-2" />
        </div>
      )}

      {/* ━━━━━━━━━━━━━━━━━━━━
          CREATE / EDIT MODAL
          ━━━━━━━━━━━━━━━━━━━━ */}
      {modalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 backdrop-blur-xs p-4 overflow-y-auto">
          <div className="relative w-full max-w-xl rounded-3xl bg-white p-6 sm:p-8 shadow-2xl animate-in fade-in zoom-in-95">
            <h3 className="text-xl font-bold text-slate-900">
              {editingHouse ? t("Sửa thông tin nhà trọ") : t("Thêm nhà trọ mới")}
            </h3>
            <p className="text-xs text-slate-500 mt-1">
              {editingHouse
                ? t("Cập nhật thông tin, địa chỉ và toạ độ của nhà trọ.")
                : t("Nhập thông tin nhà trọ để bắt đầu thêm phòng và xếp cư dân.")}
            </p>

            <form onSubmit={handleSubmit} className="mt-6 space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-900 mb-1">
                  {t("Tên nhà trọ")} <span className="text-red-500">*</span>
                </label>
                <input
                  required
                  type="text"
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  placeholder={t("VD: Nhà trọ Hoa Sen")}
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-slate-900 focus:border-brand-600 focus:outline-none"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-900 mb-1">
                  {t("Địa chỉ")} <span className="text-red-500">*</span>
                </label>
                <input
                  required
                  type="text"
                  value={address}
                  onChange={(e) => setAddress(e.target.value)}
                  placeholder={t("VD: 56 Nguyễn Thị Minh Khai")}
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-slate-900 focus:border-brand-600 focus:outline-none"
                />
              </div>

              <AddressFields provinces={provinces} city={city} ward={ward} district={district}
                onCity={setCity} onWard={setWard} onDistrict={setDistrict} />

              {losesVerification && (
                <p role="alert" className="rounded-xl border border-amber-200 bg-amber-50 px-3.5 py-2.5 text-xs font-semibold text-amber-800">
                  {t("Nhà trọ này đã được xác minh tại địa chỉ cũ. Lưu địa chỉ mới sẽ đưa hồ sơ về Nháp và bạn cần gửi duyệt lại.")}
                </p>
              )}

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-slate-900 mb-1">{t("Vĩ độ")}</label>
                  <input
                    type="number"
                    step="0.000001"
                    value={latitude}
                    onChange={(e) => setLatitude(e.target.value)}
                    placeholder="VD: 10.0299"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-slate-900 focus:border-brand-600 focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-900 mb-1">{t("Kinh độ")}</label>
                  <input
                    type="number"
                    step="0.000001"
                    value={longitude}
                    onChange={(e) => setLongitude(e.target.value)}
                    placeholder="VD: 105.7706"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-slate-900 focus:border-brand-600 focus:outline-none"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-900 mb-1">{t("Mô tả")}</label>
                <textarea
                  rows={3}
                  value={description}
                  onChange={(e) => setDescription(e.target.value)}
                  placeholder={t("Tiện ích nổi bật, an ninh, chỗ để xe, điện mặt trời…")}
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-slate-900 focus:border-brand-600 focus:outline-none"
                />
              </div>

              <div className="flex justify-end gap-3 pt-3">
                <button
                  type="button"
                  disabled={busy}
                  onClick={() => setModalOpen(false)}
                  className="rounded-full border border-slate-300 px-5 py-2 text-xs font-bold text-slate-700 hover:bg-slate-50 transition-colors"
                >
                  {t("Huỷ")}
                </button>
                <button
                  type="submit"
                  disabled={busy}
                  className="rounded-full bg-brand-600 px-6 py-2 text-xs font-bold text-white shadow-sm hover:bg-brand-700 transition-all disabled:opacity-50"
                >
                  {busy ? t("Đang lưu…") : editingHouse ? t("Cập nhật nhà trọ") : t("Lưu nhà trọ")}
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
                  <h3 className="text-xl font-bold text-slate-900">{docsModalHouse.name}</h3>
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
                <p className="mt-1 text-xs text-slate-500">
                  {t("Tài liệu pháp lý, giấy tờ sở hữu & quy trình phê duyệt nhà trọ.")}
                </p>
                {verificationOf(docsModalHouse) === "REJECTED" && docsModalHouse.rejectReason && (
                  <p className="mt-2 rounded-lg bg-red-50 px-3 py-2 text-xs text-red-700">
                    <b>{t("Lý do từ chối:")}</b> {docsModalHouse.rejectReason}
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


            {/* Document list */}
            <div className="mt-5 space-y-3">
              <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500">
                {t("Danh sách tài liệu đã tải lên (")}{docsList.length})
              </h4>

              {loadingDocs ? (
                <div className="p-4 text-center text-xs text-slate-400 animate-pulse">{t("Đang tải tài liệu...")}</div>
              ) : docsList.length === 0 ? (
                <div className="rounded-xl border border-dashed border-slate-200 p-6 text-center text-xs text-slate-500">
                  {isOwner
                    ? t("Chưa có tài liệu nào. Vui lòng tải lên ít nhất một giấy tờ pháp lý để gửi phê duyệt.")
                    : t("Chủ trọ chưa tải lên tài liệu nào.")}
                </div>
              ) : (
                <div className="space-y-2 max-h-52 overflow-y-auto pr-1">
                  {docsList.map((doc) => (
                    <div
                      key={doc.id}
                      className="flex items-center justify-between rounded-xl border border-slate-200 bg-slate-50/70 p-3 text-xs"
                    >
                      <div className="flex items-center gap-2.5">
                        <span className="rounded-md bg-white px-2 py-0.5 text-[10px] font-bold text-brand-600 border border-slate-200">
                          {DOCUMENT_KIND_LABEL[doc.kind] ?? doc.kind}
                        </span>
                        {isLinkedDocument(doc) ? (
                          <a
                            href={doc.fileUrl}
                            target="_blank"
                            rel="noreferrer"
                            className="font-semibold text-slate-800 hover:text-brand-600 hover:underline flex items-center gap-1"
                          >
                            <span className="truncate max-w-[240px] sm:max-w-xs">{doc.fileUrl}</span>
                            <ExternalIcon />
                          </a>
                        ) : (
                          <button
                            type="button"
                            onClick={() => handleOpenDoc(doc)}
                            title={t("Mở tệp (chỉ chủ trọ và quản trị viên xem được)")}
                            className="font-semibold text-slate-800 hover:text-brand-600 hover:underline flex items-center gap-1 text-left"
                          >
                            <span className="truncate max-w-[240px] sm:max-w-xs">
                              {t("Tệp đã tải lên (")}{fileTypeLabel(doc.fileUrl)}) · {formatDateTime(doc.uploadedAt)}
                            </span>
                            <ExternalIcon />
                          </button>
                        )}
                      </div>

                      {isOwner && documentsEditable(docsModalHouse) && (
                        <button
                          type="button"
                          disabled={uploadBusy}
                          onClick={() => handleDeleteDoc(doc.id)}
                          className="text-xs font-semibold text-red-600 hover:underline disabled:opacity-50"
                        >
                          {t("Xoá")}
                        </button>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </div>

            {/* Upload form: only the owner files documents, and only while they can still change */}
            {isOwner && documentsEditable(docsModalHouse) && (
            <form onSubmit={handleUploadDoc} className="mt-5 rounded-2xl border border-slate-200 bg-slate-50/50 p-4 space-y-3">
              <h4 className="text-xs font-bold text-slate-900">{t("Tải lên tài liệu mới")}</h4>
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5">
                <div>
                  <label className="block text-[11px] font-bold text-slate-600 mb-1">{t("Loại tài liệu")}</label>
                  <select
                    value={uploadKind}
                    onChange={(e) => setUploadKind(e.target.value)}
                    className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs font-semibold text-slate-800 focus:outline-none"
                  >
                    <option value="Ownership">{t("Giấy tờ sở hữu (Sổ đỏ)")}</option>
                    <option value="BusinessLicense">{t("Giấy phép kinh doanh")}</option>
                    <option value="FireSafety">{t("Chứng nhận PCCC")}</option>
                    <option value="Other">{t("Tài liệu khác")}</option>
                  </select>
                </div>

                <div className="sm:col-span-2">
                  <label className="block text-[11px] font-bold text-slate-600 mb-1">{t("Chọn tệp tin hoặc nhập URL")}</label>
                  <div className="flex gap-2">
                    <input
                      type="text"
                      value={uploadUrl}
                      onChange={(e) => {
                        setUploadUrl(e.target.value);
                        setUploadFile(null);
                      }}
                      placeholder={t("https://... hoặc chọn file ->")}
                      className="w-full rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs font-semibold text-slate-800 focus:outline-none"
                    />
                    <label className="rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs font-bold text-slate-700 hover:bg-slate-100 cursor-pointer shrink-0">
                      {t("Chọn tệp")}
                      <input
                        type="file"
                        accept=".pdf,.jpg,.jpeg,.png,.webp,application/pdf,image/jpeg,image/png,image/webp"
                        title={t("PDF hoặc ảnh JPG, PNG, WEBP, tối đa 10 MB")}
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
                  {uploadBusy ? t("Đang tải lên...") : t("Tải lên tài liệu")}
                </button>
              </div>
            </form>
            )}

            {isAdmin && verificationOf(docsModalHouse) === "PENDING" && (
              <div className="mt-5 rounded-2xl border border-amber-200 bg-amber-50/60 p-4">
                <h4 className="text-xs font-bold text-slate-900">{t("Xét duyệt hồ sơ")}</h4>
                <p className="mt-1 text-xs text-slate-600">{t("Kiểm tra các tài liệu ở trên rồi duyệt hoặc từ chối. Chủ trọ sẽ nhận được thông báo.")}</p>
                {rejecting && (
                  <textarea
                    value={rejectReason}
                    onChange={(e) => setRejectReason(e.target.value)}
                    maxLength={300}
                    rows={3}
                    placeholder={t("Lý do từ chối (bắt buộc, tối đa 300 ký tự)")}
                    className="mt-3 w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-xs focus:outline-none focus:ring-2 focus:ring-red-100"
                  />
                )}
                <div className="mt-3 flex flex-wrap justify-end gap-2">
                  {rejecting ? (
                    <>
                      <button type="button" disabled={uploadBusy} onClick={() => setRejecting(false)}
                        className="rounded-full border border-slate-300 bg-white px-4 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50">
                        {t("Huỷ")}
                      </button>
                      <button type="button" disabled={uploadBusy} onClick={() => handleReview(false)}
                        className="rounded-full bg-red-600 px-5 py-2 text-xs font-bold text-white hover:bg-red-700 disabled:opacity-50">
                        {t("Xác nhận từ chối")}
                      </button>
                    </>
                  ) : (
                    <>
                      <button type="button" disabled={uploadBusy} onClick={() => setRejecting(true)}
                        className="rounded-full border border-red-200 bg-white px-4 py-2 text-xs font-bold text-red-600 hover:bg-red-50">
                        {t("Từ chối")}
                      </button>
                      <button type="button" disabled={uploadBusy} onClick={() => handleReview(true)}
                        className="rounded-full bg-emerald-600 px-5 py-2 text-xs font-bold text-white hover:bg-emerald-700 disabled:opacity-50">
                        {t("Duyệt nhà trọ")}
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
                    ⏳ {isAdmin ? t("Hồ sơ đang chờ bạn xét duyệt.") : t("Hồ sơ đang chờ quản trị viên xét duyệt. Tài liệu tạm khoá trong thời gian này.")}
                  </span>
                ) : docsModalHouse.verificationStatus === "Verified" ? (
                  <span className="text-emerald-700 font-semibold">
                    {t("✓ Nhà trọ đã được xác minh. Tài liệu được giữ làm căn cứ; hồ sơ chỉ mở lại khi đổi địa chỉ.")}
                  </span>
                ) : docsModalHouse.status === "Inactive" ? (
                  <span>{t("Nhà trọ đang ngừng hoạt động. Hãy kích hoạt lại trước khi gửi duyệt.")}</span>
                ) : isOwner ? (
                  <span>{t("Cần ít nhất 1 giấy tờ sở hữu, giấy phép kinh doanh hoặc chứng nhận PCCC để gửi duyệt.")}</span>
                ) : (
                  <span>{t("Chủ trọ chưa gửi hồ sơ để duyệt.")}</span>
                )}
              </div>

              {isOwner && documentsEditable(docsModalHouse) && docsModalHouse.status !== "Inactive" && (
                <button
                  type="button"
                  disabled={uploadBusy || !docsList.some((doc) => doc.kind !== "Other")}
                  onClick={handleSubmitVerification}
                  className="rounded-full bg-brand-600 px-6 py-2.5 text-xs font-bold text-white shadow-sm hover:bg-brand-700 transition-all disabled:opacity-50 shrink-0"
                >
                  {t("Gửi yêu cầu phê duyệt")}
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
            <h3 className="text-base font-bold text-red-600">{t("Xác nhận vô hiệu hoá nhà trọ")}</h3>
            <p className="mt-2 text-xs text-slate-600">
              {t("Bạn có chắc chắn muốn chuyển nhà trọ này sang trạng thái ngưng hoạt động? Nhà trọ sẽ không nhận thêm hợp đồng hay cư dân, và hồ sơ đang chờ duyệt sẽ được rút lại. Lưu ý: chỉ ngừng được khi không còn người ở, không còn cư dân chờ nhận phòng và không còn hợp đồng đang hiệu lực.")}
            </p>

            <div className="mt-5 flex justify-end gap-3">
              <button
                type="button"
                disabled={busy}
                onClick={() => setConfirmDeleteId(null)}
                className="rounded-full border border-slate-300 px-4 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50"
              >
                {t("Huỷ bỏ")}
              </button>
              <button
                type="button"
                disabled={busy}
                onClick={() => handleDelete(confirmDeleteId)}
                className="rounded-full bg-red-600 px-5 py-2 text-xs font-bold text-white hover:bg-red-700 disabled:opacity-50"
              >
                {busy ? t("Đang xử lý...") : t("Xác nhận vô hiệu hoá")}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
