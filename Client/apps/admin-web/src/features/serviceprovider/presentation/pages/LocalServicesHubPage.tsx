import { useState, useEffect, useMemo } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../../../auth";
import { providerApi } from "../../data/providerApi";
import type {
  ServiceProviderItem,
  LocalServiceItem,
  ServiceOrderItem,
  ServiceCategory,
  ServiceOrderRequest,
} from "../../domain/provider";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { formatMoney } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

interface Props {
  initialTab?: "services" | "providers" | "orders";
}

const CATEGORY_TABS: { key: ServiceCategory | "ALL"; label: string }[] = [
  { key: "ALL", label: t("Tất cả dịch vụ") },
  { key: "WATER_DELIVERY", label: t("Giao nước uống") },
  { key: "LAUNDRY", label: t("Giặt sấy lấy liền") },
  { key: "CLEANING", label: t("Vệ sinh dọn phòng") },
  { key: "MOTORBIKE", label: t("Cứu hộ xe máy") },
  { key: "FOOD_GROCERY", label: t("Thực phẩm sạch") },
];

export function LocalServicesHubPage({ initialTab = "services" }: Props) {
  const { getAccessToken, user } = useAuth();
  const [activeTab, setActiveTab] = useState<"services" | "providers" | "orders">(initialTab);
  const [providers, setProviders] = useState<ServiceProviderItem[]>([]);
  const [services, setServices] = useState<LocalServiceItem[]>([]);
  const [orders, setOrders] = useState<ServiceOrderItem[]>([]);
  const orderPage = usePagination(orders, 20);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState("");
  const [reload, setReload] = useState(0);

  // Filters
  const [searchQuery, setSearchQuery] = useState("");
  const [selectedCategory, setSelectedCategory] = useState<ServiceCategory | "ALL">("ALL");

  // Modals
  const [selectedServiceToOrder, setSelectedServiceToOrder] = useState<LocalServiceItem | null>(null);

  // Order form state
  const [orderForm, setOrderForm] = useState<ServiceOrderRequest>({
    serviceId: "",
    roomNumber: "P.201",
    residentName: t("Nguyễn Văn Hưng"),
    residentPhone: "0912345678",
    deliverySlot: t("Hôm nay, trong 30-45 phút tới"),
    quantity: 1,
    notes: "",
  });

  const [toastMessage, setToastMessage] = useState<string | null>(null);
  const showToast = (msg: string) => {
    setToastMessage(msg);
    setTimeout(() => setToastMessage(null), 3500);
  };

  useEffect(() => {
    async function loadData() {
      setLoading(true);
      setLoadError("");
      try {
        const token = await getAccessToken();
        const [pvData, srvData, ordData] = await Promise.all([
          providerApi.listProviders(token),
          providerApi.listServices(token),
          providerApi.listOrders(),
        ]);
        setProviders(pvData.map(provider => ({ ...provider, activeServicesCount: srvData.filter(service => service.providerId === provider.id).length })));
        setServices(srvData.map(service => ({ ...service,
          providerName: pvData.find(provider => provider.id === service.providerId)?.businessName ?? t("Nhà cung cấp"),
          providerPhone: pvData.find(provider => provider.id === service.providerId)?.phone ?? "",
        })));
        setOrders(ordData);
      } catch (err) {
        setProviders([]); setServices([]);
        setLoadError(err instanceof Error ? err.message : t("Không thể tải dữ liệu. Vui lòng thử lại."));
      } finally {
        setLoading(false);
      }
    }
    loadData();
  }, [getAccessToken, reload]);

  // Filtered Services
  const filteredServices = useMemo(() => {
    return services.filter((s) => {
      const matchCategory = selectedCategory === "ALL" || s.category === selectedCategory;
      const matchSearch =
        s.name.toLowerCase().includes(searchQuery.toLowerCase()) ||
        s.providerName.toLowerCase().includes(searchQuery.toLowerCase()) ||
        (s.description && s.description.toLowerCase().includes(searchQuery.toLowerCase()));
      return matchCategory && matchSearch;
    });
  }, [services, selectedCategory, searchQuery]);
  const servicePage = usePagination(filteredServices, 12);

  // Filtered Providers
  const filteredProviders = useMemo(() => {
    return providers.filter((p) => {
      return (
        p.businessName.toLowerCase().includes(searchQuery.toLowerCase()) ||
        p.address.toLowerCase().includes(searchQuery.toLowerCase()) ||
        p.phone.includes(searchQuery)
      );
    });
  }, [providers, searchQuery]);
  const providerPage = usePagination(filteredProviders, 12);

  const handleOrderSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedServiceToOrder) return;
    const created = await providerApi.createOrder({
      ...orderForm,
      serviceId: selectedServiceToOrder.id,
    });
    setOrders((prev) => [created, ...prev]);
    setSelectedServiceToOrder(null);
    showToast(t("Đã gửi yêu cầu {0} cho phòng {1}!", created.serviceName, created.roomNumber));
  };

  return (
    <div className="space-y-6">
      {/* Toast */}
      {toastMessage && (
        <div className="fixed bottom-6 right-6 z-50 flex items-center gap-3 rounded-2xl bg-slate-900 px-5 py-3.5 text-white shadow-2xl transition-all">
          <svg className="h-5 w-5 text-emerald-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 13l4 4L19 7" />
          </svg>
          <span className="text-sm font-semibold">{toastMessage}</span>
        </div>
      )}

      {/* Header */}
      <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div>
          <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-brand-700">
            <span>HỆ THỐNG DỊCH VỤ NGOẠI KHU</span>
            <span>•</span>
            <span>LOCAL COMMERCE & ESSENTIAL SERVICES</span>
          </div>
          <h1 className="page-title mt-1">
            {t("Dịch vụ Thiết yếu & Đối tác Địa phương")}
          </h1>
          <p className="mt-1 text-sm text-slate-500">
            {t("Mạng lưới đối tác giao nước, giặt sấy, vệ sinh phòng và cứu hộ xe máy liên kết trực tiếp cho cư dân SmartLiving.")}
          </p>
        </div>

        <div className="flex items-center gap-3">
          {user?.role === "ADMIN" && <Link
            to="/provider-profile"
            className="flex items-center gap-2 rounded-xl bg-brand-600 px-4 py-2.5 text-sm font-bold text-white shadow-sm transition-all hover:bg-brand-700 hover:shadow"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
            </svg>
            {t("Quản lý hồ sơ nhà cung cấp")}
          </Link>}
        </div>
      </div>

      {loadError && <div role="alert" className="rounded-xl bg-red-50 p-4 text-red-800">{loadError}<button onClick={() => setReload(value => value + 1)} className="ml-3 underline">{t("Thử lại")}</button></div>}
      {/* Main Tab Navigation */}
      <div className="flex border-b border-slate-200">
        <button
          onClick={() => setActiveTab("services")}
          className={`flex items-center gap-2 border-b-2 px-5 py-3 text-sm font-bold transition-all ${
            activeTab === "services"
              ? "border-brand-500 text-brand-700"
              : "border-transparent text-slate-500 hover:text-slate-900"
          }`}
        >
          <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M16 11V7a4 4 0 00-8 0v4M5 9h14l1 12H4L5 9z" />
          </svg>
          {t("Danh mục Dịch vụ Thiết yếu (")}{services.length})
        </button>

        <button
          onClick={() => setActiveTab("providers")}
          className={`flex items-center gap-2 border-b-2 px-5 py-3 text-sm font-bold transition-all ${
            activeTab === "providers"
              ? "border-brand-500 text-brand-700"
              : "border-transparent text-slate-500 hover:text-slate-900"
          }`}
        >
          <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4" />
          </svg>
          {t("Đối tác Xác minh (")}{providers.length})
        </button>

        <button
          onClick={() => setActiveTab("orders")}
          className={`flex items-center gap-2 border-b-2 px-5 py-3 text-sm font-bold transition-all ${
            activeTab === "orders"
              ? "border-brand-500 text-brand-700"
              : "border-transparent text-slate-500 hover:text-slate-900"
          }`}
        >
          <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2" />
          </svg>
          {t("Đơn đặt dịch vụ (")}{orders.length})
        </button>
      </div>

      {/* Filter / Search Bar */}
      <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:flex-row sm:items-center sm:justify-between">
        <div className="relative flex-1">
          <svg
            className="absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400"
            fill="none"
            viewBox="0 0 24 24"
            stroke="currentColor"
          >
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
          <input
            type="text"
            placeholder={
              activeTab === "services"
                ? t("Tìm theo tên dịch vụ (Lavie, giặt sấy, vệ sinh phòng...)")
                : activeTab === "providers"
                ? t("Tìm theo tên đại lý, số điện thoại, địa chỉ...")
                : t("Tìm theo số phòng hoặc tên cư dân...")
            }
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            className="w-full rounded-xl border border-slate-200 py-2 pl-10 pr-4 text-sm text-slate-900 placeholder-slate-500 focus:border-brand-500 focus:outline-none"
          />
        </div>

        {activeTab === "services" && (
          <div className="flex flex-wrap gap-1.5">
            {CATEGORY_TABS.map((cat) => (
              <button
                key={cat.key}
                onClick={() => setSelectedCategory(cat.key)}
                className={`rounded-full px-3 py-1 text-xs font-bold transition-all ${
                  selectedCategory === cat.key
                    ? "bg-brand-600 text-white shadow-sm"
                    : "bg-slate-50 text-slate-500 hover:bg-slate-200 hover:text-slate-900"
                }`}
              >
                {cat.label}
              </button>
            ))}
          </div>
        )}
      </div>

      {/* TAB 1: Services Catalog */}
      {activeTab === "services" && (
        <>
        <div className="grid grid-cols-1 gap-5 md:grid-cols-2 lg:grid-cols-3">
          {loading ? (
            <div className="col-span-full py-16 text-center text-sm text-slate-500">
              {t("Đang tải danh mục dịch vụ...")}
            </div>
          ) : filteredServices.length === 0 ? (
            <div className="col-span-full py-16 text-center text-sm text-slate-500">
              {t("Không tìm thấy dịch vụ nào phù hợp với bộ lọc.")}
            </div>
          ) : (
            servicePage.items.map((service) => (
              <div
                key={service.id}
                className="flex flex-col justify-between rounded-3xl border border-slate-200 bg-white p-5 shadow-sm transition-all hover:border-brand-500 hover:shadow-md"
              >
                <div>
                  <div className="flex items-start justify-between gap-2">
                    <span className="rounded-full bg-brand-50 px-2.5 py-0.5 text-[11px] font-bold text-brand-700">
                      {service.category === "WATER_DELIVERY"
                        ? t("Nước uống")
                        : service.category === "LAUNDRY"
                        ? t("Giặt sấy")
                        : service.category === "CLEANING"
                        ? t("Vệ sinh phòng")
                        : service.category === "MOTORBIKE"
                        ? t("Cứu hộ xe máy")
                        : t("Tiện ích")}
                    </span>
                    {service.popularTag && (
                      <span className="rounded-full bg-amber-100 px-2 py-0.5 text-[10px] font-bold text-amber-800">
                        {service.popularTag}
                      </span>
                    )}
                  </div>

                  <h3 className="mt-3 text-base font-black text-slate-900 leading-snug">
                    {service.name}
                  </h3>

                  <p className="mt-2 text-xs text-slate-500 line-clamp-2 leading-relaxed">
                    {service.description}
                  </p>

                  <div className="mt-4 rounded-2xl bg-slate-50 p-3 text-xs">
                    <div className="flex items-center justify-between text-slate-500">
                      <span>{t("Đơn vị cung ứng:")}</span>
                      <span className="font-semibold text-slate-900 truncate max-w-[150px]">
                        {service.providerName}
                      </span>
                    </div>
                    <div className="mt-1 flex items-center justify-between text-slate-500">
                      <span>{t("Thời gian giao hàng:")}</span>
                      <span className="font-bold text-brand-700">{service.deliveryEstimate}</span>
                    </div>
                  </div>
                </div>

                <div className="mt-5 border-t border-slate-50 pt-4">
                  <div className="flex items-baseline justify-between">
                    <div>
                      <div className="text-[11px] font-semibold text-slate-500">{t("Bảng giá niêm yết:")}</div>
                      <div className="text-lg font-black text-slate-900">
                        {formatMoney(service.priceFrom)}
                        <span className="text-xs font-normal text-slate-500"> / {service.unit}</span>
                      </div>
                    </div>

                    <button
                      onClick={() => {
                        setSelectedServiceToOrder(service);
                        setOrderForm({
                          serviceId: service.id,
                          roomNumber: "P.201",
                          residentName: t("Nguyễn Văn Hưng"),
                          residentPhone: "0912345678",
                          deliverySlot: t("Giao ngay trong 30 phút"),
                          quantity: 1,
                          notes: "",
                        });
                      }}
                      className="rounded-xl bg-brand-600 px-3.5 py-2 text-xs font-bold text-white shadow-sm transition-all hover:bg-brand-700"
                    >
                      {t("Đặt dịch vụ ngay")}
                    </button>
                  </div>
                </div>
              </div>
            ))
          )}
        </div>
        <Pagination state={servicePage} unit={t("dịch vụ")} />
        </>
      )}

      {/* TAB 2: Verified Providers Directory */}
      {activeTab === "providers" && (
        <>
        <div className="grid grid-cols-1 gap-5 md:grid-cols-2 lg:grid-cols-3">
          {providerPage.items.map((provider) => (
            <div
              key={provider.id}
              className="flex flex-col justify-between rounded-3xl border border-slate-200 bg-white p-5 shadow-sm transition-all hover:shadow-md"
            >
              <div>
                <div className="flex items-center justify-between">
                  <span className="flex items-center gap-1 rounded-full bg-emerald-50 px-2.5 py-0.5 text-xs font-bold text-emerald-800 border border-emerald-200">
                    <svg className="h-3.5 w-3.5 text-emerald-600" fill="currentColor" viewBox="0 0 20 20">
                      <path fillRule="evenodd" d="M10 18a8 8 0 100-16 8 8 0 000 16zm3.707-9.293a1 1 0 00-1.414-1.414L9 10.586 7.707 9.293a1 1 0 00-1.414 1.414l2 2a1 1 0 001.414 0l4-4z" clipRule="evenodd" />
                    </svg>
                    {t("Đã xác minh uy tín")}
                  </span>
                  <div className="flex items-center gap-1 font-bold text-amber-500 text-xs">
                    ★ {provider.rating} ({provider.reviewCount})
                  </div>
                </div>

                <h3 className="mt-3 text-base font-black text-slate-900">
                  {provider.businessName}
                </h3>
                <p className="mt-1 text-xs text-slate-500 line-clamp-2">
                  {provider.description}
                </p>

                <div className="mt-4 space-y-1.5 border-t border-slate-50 pt-3 text-xs text-slate-500">
                  <div className="flex items-center gap-2">
                    <svg className="h-4 w-4 shrink-0 text-slate-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M17.657 16.657L13.414 20.9a1.998 1.998 0 01-2.827 0l-4.244-4.243a8 8 0 1111.314 0z" />
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 11a3 3 0 11-6 0 3 3 0 016 0z" />
                    </svg>
                    <span className="truncate">{provider.address}</span>
                  </div>
                  <div className="flex items-center gap-2">
                    <svg className="h-4 w-4 shrink-0 text-slate-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
                    </svg>
                    <span>{provider.operatingHours}</span>
                  </div>
                  <div className="flex items-center gap-2">
                    <svg className="h-4 w-4 shrink-0 text-slate-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M3 5a2 2 0 012-2h3.28a1 1 0 01.948.684l1.498 4.493a1 1 0 01-.502 1.21l-2.257 1.13a11.042 11.042 0 005.516 5.516l1.13-2.257a1 1 0 011.21-.502l4.493 1.498a1 1 0 01.684.949V19a2 2 0 01-2 2h-1C9.716 21 3 14.284 3 6V5z" />
                    </svg>
                    <span className="font-bold text-slate-900">{provider.phone}</span>
                  </div>
                </div>
              </div>

              <div className="mt-5 border-t border-slate-50 pt-4 flex gap-2">
                <a
                  href={`tel:${provider.phone}`}
                  className="flex flex-1 items-center justify-center gap-1.5 rounded-xl border border-slate-200 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50"
                >
                  {t("Gọi điện đặt hàng")}
                </a>
                <button
                  onClick={() => {
                    setActiveTab("services");
                    setSearchQuery(provider.businessName);
                  }}
                  className="flex flex-1 items-center justify-center gap-1.5 rounded-xl bg-brand-600 py-2 text-xs font-bold text-white hover:bg-brand-700"
                >
                  Xem {provider.activeServicesCount} {t("dịch vụ")}
                </button>
              </div>
            </div>
          ))}
        </div>
        <Pagination state={providerPage} unit={t("nhà cung cấp")} />
        </>
      )}

      {/* TAB 3: Service Orders Tracker */}
      {activeTab === "orders" && (
        <div className="overflow-hidden rounded-3xl border border-slate-200 bg-white shadow-sm">
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm text-slate-900">
              <thead className="border-b border-slate-200 bg-slate-50 text-xs font-bold uppercase tracking-wider text-slate-500">
                <tr>
                  <th className="px-5 py-3.5">{t("Mã đơn & Thời gian")}</th>
                  <th className="px-5 py-3.5">{t("Dịch vụ yêu cầu")}</th>
                  <th className="px-5 py-3.5">{t("Phòng & Cư dân")}</th>
                  <th className="px-5 py-3.5">{t("Thời gian giao")}</th>
                  <th className="px-5 py-3.5">{t("Tổng tiền")}</th>
                  <th className="px-5 py-3.5">{t("Trạng thái")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200">
                {orderPage.items.map((ord) => (
                  <tr key={ord.id} className="transition-colors hover:bg-slate-50">
                    <td className="px-5 py-3.5">
                      <div className="font-mono text-xs font-bold text-slate-900">{ord.id}</div>
                      <div className="text-[11px] text-slate-500">
                        {new Date(ord.createdAt).toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" })}
                      </div>
                    </td>
                    <td className="px-5 py-3.5">
                      <div className="font-bold text-slate-900">{ord.serviceName}</div>
                      <div className="text-xs text-slate-500">{ord.providerName}</div>
                    </td>
                    <td className="px-5 py-3.5">
                      <span className="rounded bg-brand-50 px-2 py-0.5 text-xs font-bold text-brand-700">
                        {ord.roomNumber}
                      </span>
                      <div className="mt-1 text-xs font-medium text-slate-900">
                        {ord.residentName} ({ord.residentPhone})
                      </div>
                    </td>
                    <td className="px-5 py-3.5 text-xs text-slate-900 font-medium">
                      {ord.deliverySlot}
                    </td>
                    <td className="px-5 py-3.5 font-bold text-slate-900">
                      {formatMoney(ord.totalPrice)}
                    </td>
                    <td className="px-5 py-3.5">
                      {ord.status === "DELIVERING" && (
                        <span className="inline-flex items-center gap-1.5 rounded-full bg-blue-50 px-2.5 py-0.5 text-xs font-bold text-blue-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-blue-500 animate-pulse"></span>
                          {t("Đang giao hàng")}
                        </span>
                      )}
                      {ord.status === "COMPLETED" && (
                        <span className="inline-flex items-center gap-1.5 rounded-full bg-emerald-50 px-2.5 py-0.5 text-xs font-bold text-emerald-700">
                          {t("Hoàn tất")}
                        </span>
                      )}
                      {ord.status === "PENDING" && (
                        <span className="inline-flex items-center gap-1.5 rounded-full bg-amber-50 px-2.5 py-0.5 text-xs font-bold text-amber-700">
                          {t("Chờ điều phối")}
                        </span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination state={orderPage} unit={t("đơn dịch vụ")} />
        </div>
      )}

      {/* MODAL 1: Order Service Modal */}
      {selectedServiceToOrder && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-lg rounded-3xl bg-white p-6 shadow-2xl">
            <div className="flex items-center justify-between border-b border-slate-200 pb-4">
              <div>
                <h3 className="text-lg font-black text-slate-900">{t("Đặt dịch vụ tiện ích")}</h3>
                <p className="text-xs text-brand-700 font-semibold">{selectedServiceToOrder.providerName}</p>
              </div>
              <button
                onClick={() => setSelectedServiceToOrder(null)}
                className="rounded-full p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <form onSubmit={handleOrderSubmit} className="mt-4 space-y-4">
              <div className="rounded-2xl bg-slate-50 p-3.5">
                <div className="font-bold text-slate-900">{selectedServiceToOrder.name}</div>
                <div className="mt-1 text-xs text-slate-500">
                  {t("Đơn giá:")} <span className="font-bold text-slate-900">{formatMoney(selectedServiceToOrder.priceFrom)}</span> / {selectedServiceToOrder.unit}
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold uppercase text-slate-500">{t("Phòng giao hàng *")}</label>
                  <select
                    value={orderForm.roomNumber}
                    onChange={(e) => setOrderForm({ ...orderForm, roomNumber: e.target.value })}
                    className="mt-1 w-full rounded-xl border border-slate-200 bg-white px-3 py-2 text-sm font-semibold text-slate-900 focus:border-brand-500 focus:outline-none"
                  >
                    <option value="P.101">{t("Phòng 101")}</option>
                    <option value="P.102">{t("Phòng 102")}</option>
                    <option value="P.104">{t("Phòng 104")}</option>
                    <option value="P.201">{t("Phòng 201")}</option>
                    <option value="P.203">{t("Phòng 203")}</option>
                    <option value="P.301">{t("Phòng 301")}</option>
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-bold uppercase text-slate-500">{t("Số lượng *")}</label>
                  <input
                    type="number"
                    min={1}
                    max={20}
                    value={orderForm.quantity}
                    onChange={(e) => setOrderForm({ ...orderForm, quantity: Math.max(1, Number(e.target.value)) })}
                    className="mt-1 w-full rounded-xl border border-slate-200 px-3.5 py-2 text-sm text-slate-900 focus:border-brand-500 focus:outline-none"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold uppercase text-slate-500">{t("Tên người nhận *")}</label>
                  <input
                    type="text"
                    required
                    value={orderForm.residentName}
                    onChange={(e) => setOrderForm({ ...orderForm, residentName: e.target.value })}
                    className="mt-1 w-full rounded-xl border border-slate-200 px-3.5 py-2 text-sm text-slate-900 focus:border-brand-500 focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase text-slate-500">{t("Số điện thoại *")}</label>
                  <input
                    type="tel"
                    required
                    value={orderForm.residentPhone}
                    onChange={(e) => setOrderForm({ ...orderForm, residentPhone: e.target.value })}
                    className="mt-1 w-full rounded-xl border border-slate-200 px-3.5 py-2 text-sm text-slate-900 focus:border-brand-500 focus:outline-none"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold uppercase text-slate-500">{t("Khung giờ giao *")}</label>
                <input
                  type="text"
                  required
                  value={orderForm.deliverySlot}
                  onChange={(e) => setOrderForm({ ...orderForm, deliverySlot: e.target.value })}
                  placeholder={t("Ví dụ: Giao ngay trong 30 phút, hoặc sau 17:00")}
                  className="mt-1 w-full rounded-xl border border-slate-200 px-3.5 py-2 text-sm text-slate-900 focus:border-brand-500 focus:outline-none"
                />
              </div>

              <div>
                <label className="block text-xs font-bold uppercase text-slate-500">{t("Ghi chú cho đối tác")}</label>
                <textarea
                  rows={2}
                  value={orderForm.notes || ""}
                  onChange={(e) => setOrderForm({ ...orderForm, notes: e.target.value })}
                  placeholder={t("Ví dụ: Bấm chuông cửa phòng, đổi vỏ bình cũ...")}
                  className="mt-1 w-full rounded-xl border border-slate-200 p-3 text-sm text-slate-900 focus:border-brand-500 focus:outline-none"
                />
              </div>

              <div className="flex items-center justify-between rounded-2xl bg-brand-50/50 p-3">
                <span className="text-xs font-semibold text-brand-700">{t("Ước tính tổng tiền:")}</span>
                <span className="text-base font-black text-slate-900">
                  {formatMoney(selectedServiceToOrder.priceFrom * orderForm.quantity)}
                </span>
              </div>

              <div className="mt-6 flex justify-end gap-3 border-t border-slate-200 pt-4">
                <button
                  type="button"
                  onClick={() => setSelectedServiceToOrder(null)}
                  className="rounded-xl border border-slate-200 px-4 py-2 text-sm font-semibold text-slate-900 hover:bg-slate-50"
                >
                  {t("Hủy")}
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-brand-600 px-5 py-2 text-sm font-bold text-white shadow transition-colors hover:bg-brand-700"
                >
                  {t("Xác nhận đặt đơn")}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

    </div>
  );
}
