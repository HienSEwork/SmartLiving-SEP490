import { useState, useEffect, useMemo } from "react";
import { useAuth } from "../../../auth";
import { providerApi } from "../../data/providerApi";
import type {
  ServiceProviderItem,
  LocalServiceItem,
  ServiceOrderItem,
  ServiceCategory,
  ServiceOrderRequest,
} from "../../domain/provider";

interface Props {
  initialTab?: "services" | "providers" | "orders";
}

const CATEGORY_TABS: { key: ServiceCategory | "ALL"; label: string }[] = [
  { key: "ALL", label: "Tất cả dịch vụ" },
  { key: "WATER_DELIVERY", label: "Giao nước uống" },
  { key: "LAUNDRY", label: "Giặt sấy lấy liền" },
  { key: "CLEANING", label: "Vệ sinh dọn phòng" },
  { key: "MOTORBIKE", label: "Cứu hộ xe máy" },
  { key: "FOOD_GROCERY", label: "Thực phẩm sạch" },
];

export function LocalServicesHubPage({ initialTab = "services" }: Props) {
  const { getAccessToken } = useAuth();
  const [activeTab, setActiveTab] = useState<"services" | "providers" | "orders">(initialTab);
  const [providers, setProviders] = useState<ServiceProviderItem[]>([]);
  const [services, setServices] = useState<LocalServiceItem[]>([]);
  const [orders, setOrders] = useState<ServiceOrderItem[]>([]);
  const [loading, setLoading] = useState(true);

  // Filters
  const [searchQuery, setSearchQuery] = useState("");
  const [selectedCategory, setSelectedCategory] = useState<ServiceCategory | "ALL">("ALL");

  // Modals
  const [selectedServiceToOrder, setSelectedServiceToOrder] = useState<LocalServiceItem | null>(null);
  const [isRegisterProviderOpen, setIsRegisterProviderOpen] = useState(false);

  // Order form state
  const [orderForm, setOrderForm] = useState<ServiceOrderRequest>({
    serviceId: "",
    roomNumber: "P.201",
    residentName: "Nguyễn Văn Hưng",
    residentPhone: "0912345678",
    deliverySlot: "Hôm nay, trong 30-45 phút tới",
    quantity: 1,
    notes: "",
  });

  // Register provider form
  const [providerForm, setProviderForm] = useState({
    businessName: "",
    phone: "",
    address: "",
    description: "",
    operatingHours: "08:00 - 20:00",
  });

  const [toastMessage, setToastMessage] = useState<string | null>(null);
  const showToast = (msg: string) => {
    setToastMessage(msg);
    setTimeout(() => setToastMessage(null), 3500);
  };

  useEffect(() => {
    async function loadData() {
      setLoading(true);
      try {
        const token = await getAccessToken();
        const [pvData, srvData, ordData] = await Promise.all([
          providerApi.listProviders(token),
          providerApi.listServices(token),
          providerApi.listOrders(),
        ]);
        setProviders(pvData);
        setServices(srvData);
        setOrders(ordData);
      } catch (err) {
        console.error("Failed to load local services data", err);
      } finally {
        setLoading(false);
      }
    }
    loadData();
  }, [getAccessToken]);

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

  const handleOrderSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedServiceToOrder) return;
    const created = await providerApi.createOrder({
      ...orderForm,
      serviceId: selectedServiceToOrder.id,
    });
    setOrders((prev) => [created, ...prev]);
    setSelectedServiceToOrder(null);
    showToast(`Đã gửi yêu cầu ${created.serviceName} cho phòng ${created.roomNumber}!`);
  };

  const handleRegisterProvider = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!providerForm.businessName || !providerForm.phone) return;
    const created = await providerApi.registerProvider({
      ...providerForm,
      status: "VERIFIED",
      operatingHours: providerForm.operatingHours,
    });
    setProviders((prev) => [created, ...prev]);
    setIsRegisterProviderOpen(false);
    setProviderForm({ businessName: "", phone: "", address: "", description: "", operatingHours: "08:00 - 20:00" });
    showToast(`Đã đăng ký thành công đối tác: ${created.businessName}`);
  };

  return (
    <div className="space-y-6">
      {/* Toast */}
      {toastMessage && (
        <div className="fixed bottom-6 right-6 z-50 flex items-center gap-3 rounded-2xl bg-[#123B35] px-5 py-3.5 text-white shadow-2xl transition-all">
          <svg className="h-5 w-5 text-[#20B982]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 13l4 4L19 7" />
          </svg>
          <span className="text-sm font-semibold">{toastMessage}</span>
        </div>
      )}

      {/* Header */}
      <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div>
          <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-[#126B57]">
            <span>HỆ THỐNG DỊCH VỤ NGOẠI KHU (FE-17 & FE-18)</span>
            <span>•</span>
            <span>LOCAL COMMERCE & ESSENTIAL SERVICES</span>
          </div>
          <h1 className="mt-1 text-2xl font-black text-[#102A43] sm:text-3xl">
            Dịch vụ Thiết yếu & Đối tác Địa phương
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Mạng lưới đối tác giao nước, giặt sấy, vệ sinh phòng và cứu hộ xe máy liên kết trực tiếp cho cư dân SmartLiving.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <button
            onClick={() => setIsRegisterProviderOpen(true)}
            className="flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-sm font-bold text-white shadow-sm transition-all hover:bg-[#15a26a] hover:shadow"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
            </svg>
            Đăng ký Đối tác Cung ứng
          </button>
        </div>
      </div>

      {/* Main Tab Navigation */}
      <div className="flex border-b border-[#E1E9E6]">
        <button
          onClick={() => setActiveTab("services")}
          className={`flex items-center gap-2 border-b-2 px-5 py-3 text-sm font-bold transition-all ${
            activeTab === "services"
              ? "border-[#18B878] text-[#126B57]"
              : "border-transparent text-[#60758A] hover:text-[#102A43]"
          }`}
        >
          <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M16 11V7a4 4 0 00-8 0v4M5 9h14l1 12H4L5 9z" />
          </svg>
          Danh mục Dịch vụ Thiết yếu ({services.length})
        </button>

        <button
          onClick={() => setActiveTab("providers")}
          className={`flex items-center gap-2 border-b-2 px-5 py-3 text-sm font-bold transition-all ${
            activeTab === "providers"
              ? "border-[#18B878] text-[#126B57]"
              : "border-transparent text-[#60758A] hover:text-[#102A43]"
          }`}
        >
          <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4" />
          </svg>
          Đối tác Xác minh ({providers.length})
        </button>

        <button
          onClick={() => setActiveTab("orders")}
          className={`flex items-center gap-2 border-b-2 px-5 py-3 text-sm font-bold transition-all ${
            activeTab === "orders"
              ? "border-[#18B878] text-[#126B57]"
              : "border-transparent text-[#60758A] hover:text-[#102A43]"
          }`}
        >
          <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2" />
          </svg>
          Đơn đặt dịch vụ ({orders.length})
        </button>
      </div>

      {/* Filter / Search Bar */}
      <div className="flex flex-col gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm sm:flex-row sm:items-center sm:justify-between">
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
                ? "Tìm theo tên dịch vụ (Lavie, giặt sấy, vệ sinh phòng...)"
                : activeTab === "providers"
                ? "Tìm theo tên đại lý, số điện thoại, địa chỉ..."
                : "Tìm theo số phòng hoặc tên cư dân..."
            }
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            className="w-full rounded-xl border border-[#E1E9E6] py-2 pl-10 pr-4 text-sm text-[#102A43] placeholder-[#60758A] focus:border-[#18B878] focus:outline-none"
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
                    ? "bg-[#126B57] text-white shadow-sm"
                    : "bg-[#F4F8F6] text-[#60758A] hover:bg-[#E1E9E6] hover:text-[#102A43]"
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
        <div className="grid grid-cols-1 gap-5 md:grid-cols-2 lg:grid-cols-3">
          {loading ? (
            <div className="col-span-full py-16 text-center text-sm text-[#60758A]">
              Đang tải danh mục dịch vụ...
            </div>
          ) : filteredServices.length === 0 ? (
            <div className="col-span-full py-16 text-center text-sm text-[#60758A]">
              Không tìm thấy dịch vụ nào phù hợp với bộ lọc.
            </div>
          ) : (
            filteredServices.map((service) => (
              <div
                key={service.id}
                className="flex flex-col justify-between rounded-3xl border border-[#E1E9E6] bg-white p-5 shadow-sm transition-all hover:border-[#18B878] hover:shadow-md"
              >
                <div>
                  <div className="flex items-start justify-between gap-2">
                    <span className="rounded-full bg-[#EEF7F2] px-2.5 py-0.5 text-[11px] font-bold text-[#126B57]">
                      {service.category === "WATER_DELIVERY"
                        ? "Nước uống"
                        : service.category === "LAUNDRY"
                        ? "Giặt sấy"
                        : service.category === "CLEANING"
                        ? "Vệ sinh phòng"
                        : service.category === "MOTORBIKE"
                        ? "Cứu hộ xe máy"
                        : "Tiện ích"}
                    </span>
                    {service.popularTag && (
                      <span className="rounded-full bg-amber-100 px-2 py-0.5 text-[10px] font-bold text-amber-800">
                        {service.popularTag}
                      </span>
                    )}
                  </div>

                  <h3 className="mt-3 text-base font-black text-[#102A43] leading-snug">
                    {service.name}
                  </h3>

                  <p className="mt-2 text-xs text-[#60758A] line-clamp-2 leading-relaxed">
                    {service.description}
                  </p>

                  <div className="mt-4 rounded-2xl bg-[#F8FAF9] p-3 text-xs">
                    <div className="flex items-center justify-between text-[#60758A]">
                      <span>Đơn vị cung ứng:</span>
                      <span className="font-semibold text-[#102A43] truncate max-w-[150px]">
                        {service.providerName}
                      </span>
                    </div>
                    <div className="mt-1 flex items-center justify-between text-[#60758A]">
                      <span>Thời gian giao hàng:</span>
                      <span className="font-bold text-[#126B57]">{service.deliveryEstimate}</span>
                    </div>
                  </div>
                </div>

                <div className="mt-5 border-t border-[#F4F8F6] pt-4">
                  <div className="flex items-baseline justify-between">
                    <div>
                      <div className="text-[11px] font-semibold text-[#60758A]">Bảng giá niêm yết:</div>
                      <div className="text-lg font-black text-[#123B35]">
                        {service.priceFrom.toLocaleString("vi-VN")} ₫
                        <span className="text-xs font-normal text-[#60758A]"> / {service.unit}</span>
                      </div>
                    </div>

                    <button
                      onClick={() => {
                        setSelectedServiceToOrder(service);
                        setOrderForm({
                          serviceId: service.id,
                          roomNumber: "P.201",
                          residentName: "Nguyễn Văn Hưng",
                          residentPhone: "0912345678",
                          deliverySlot: "Giao ngay trong 30 phút",
                          quantity: 1,
                          notes: "",
                        });
                      }}
                      className="rounded-xl bg-[#18B878] px-3.5 py-2 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#15a26a]"
                    >
                      Đặt dịch vụ ngay
                    </button>
                  </div>
                </div>
              </div>
            ))
          )}
        </div>
      )}

      {/* TAB 2: Verified Providers Directory */}
      {activeTab === "providers" && (
        <div className="grid grid-cols-1 gap-5 md:grid-cols-2 lg:grid-cols-3">
          {filteredProviders.map((provider) => (
            <div
              key={provider.id}
              className="flex flex-col justify-between rounded-3xl border border-[#E1E9E6] bg-white p-5 shadow-sm transition-all hover:shadow-md"
            >
              <div>
                <div className="flex items-center justify-between">
                  <span className="flex items-center gap-1 rounded-full bg-emerald-50 px-2.5 py-0.5 text-xs font-bold text-emerald-800 border border-emerald-200">
                    <svg className="h-3.5 w-3.5 text-emerald-600" fill="currentColor" viewBox="0 0 20 20">
                      <path fillRule="evenodd" d="M10 18a8 8 0 100-16 8 8 0 000 16zm3.707-9.293a1 1 0 00-1.414-1.414L9 10.586 7.707 9.293a1 1 0 00-1.414 1.414l2 2a1 1 0 001.414 0l4-4z" clipRule="evenodd" />
                    </svg>
                    Đã xác minh uy tín
                  </span>
                  <div className="flex items-center gap-1 font-bold text-amber-500 text-xs">
                    ★ {provider.rating} ({provider.reviewCount})
                  </div>
                </div>

                <h3 className="mt-3 text-base font-black text-[#102A43]">
                  {provider.businessName}
                </h3>
                <p className="mt-1 text-xs text-[#60758A] line-clamp-2">
                  {provider.description}
                </p>

                <div className="mt-4 space-y-1.5 border-t border-[#F4F8F6] pt-3 text-xs text-[#60758A]">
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
                    <span className="font-bold text-[#102A43]">{provider.phone}</span>
                  </div>
                </div>
              </div>

              <div className="mt-5 border-t border-[#F4F8F6] pt-4 flex gap-2">
                <a
                  href={`tel:${provider.phone}`}
                  className="flex flex-1 items-center justify-center gap-1.5 rounded-xl border border-[#E1E9E6] py-2 text-xs font-bold text-[#102A43] hover:bg-slate-50"
                >
                  Gọi điện đặt hàng
                </a>
                <button
                  onClick={() => {
                    setActiveTab("services");
                    setSearchQuery(provider.businessName);
                  }}
                  className="flex flex-1 items-center justify-center gap-1.5 rounded-xl bg-[#126B57] py-2 text-xs font-bold text-white hover:bg-[#123B35]"
                >
                  Xem {provider.activeServicesCount} dịch vụ
                </button>
              </div>
            </div>
          ))}
        </div>
      )}

      {/* TAB 3: Service Orders Tracker */}
      {activeTab === "orders" && (
        <div className="overflow-hidden rounded-3xl border border-[#E1E9E6] bg-white shadow-sm">
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm text-[#102A43]">
              <thead className="border-b border-[#E1E9E6] bg-[#F8FAF9] text-xs font-bold uppercase tracking-wider text-[#60758A]">
                <tr>
                  <th className="px-5 py-3.5">Mã đơn & Thời gian</th>
                  <th className="px-5 py-3.5">Dịch vụ yêu cầu</th>
                  <th className="px-5 py-3.5">Phòng & Cư dân</th>
                  <th className="px-5 py-3.5">Thời gian giao</th>
                  <th className="px-5 py-3.5">Tổng tiền</th>
                  <th className="px-5 py-3.5">Trạng thái</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#E1E9E6]">
                {orders.map((ord) => (
                  <tr key={ord.id} className="transition-colors hover:bg-[#F8FAF9]">
                    <td className="px-5 py-3.5">
                      <div className="font-mono text-xs font-bold text-[#102A43]">{ord.id}</div>
                      <div className="text-[11px] text-[#60758A]">
                        {new Date(ord.createdAt).toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" })}
                      </div>
                    </td>
                    <td className="px-5 py-3.5">
                      <div className="font-bold text-[#102A43]">{ord.serviceName}</div>
                      <div className="text-xs text-[#60758A]">{ord.providerName}</div>
                    </td>
                    <td className="px-5 py-3.5">
                      <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-xs font-bold text-[#126B57]">
                        {ord.roomNumber}
                      </span>
                      <div className="mt-1 text-xs font-medium text-[#102A43]">
                        {ord.residentName} ({ord.residentPhone})
                      </div>
                    </td>
                    <td className="px-5 py-3.5 text-xs text-[#102A43] font-medium">
                      {ord.deliverySlot}
                    </td>
                    <td className="px-5 py-3.5 font-bold text-[#123B35]">
                      {ord.totalPrice.toLocaleString("vi-VN")} ₫
                    </td>
                    <td className="px-5 py-3.5">
                      {ord.status === "DELIVERING" && (
                        <span className="inline-flex items-center gap-1.5 rounded-full bg-blue-50 px-2.5 py-0.5 text-xs font-bold text-blue-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-blue-500 animate-pulse"></span>
                          Đang giao hàng
                        </span>
                      )}
                      {ord.status === "COMPLETED" && (
                        <span className="inline-flex items-center gap-1.5 rounded-full bg-emerald-50 px-2.5 py-0.5 text-xs font-bold text-emerald-700">
                          Hoàn tất
                        </span>
                      )}
                      {ord.status === "PENDING" && (
                        <span className="inline-flex items-center gap-1.5 rounded-full bg-amber-50 px-2.5 py-0.5 text-xs font-bold text-amber-700">
                          Chờ điều phối
                        </span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* MODAL 1: Order Service Modal */}
      {selectedServiceToOrder && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-lg rounded-3xl bg-white p-6 shadow-2xl">
            <div className="flex items-center justify-between border-b border-[#E1E9E6] pb-4">
              <div>
                <h3 className="text-lg font-black text-[#102A43]">Đặt dịch vụ tiện ích</h3>
                <p className="text-xs text-[#126B57] font-semibold">{selectedServiceToOrder.providerName}</p>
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
              <div className="rounded-2xl bg-[#F8FAF9] p-3.5">
                <div className="font-bold text-[#102A43]">{selectedServiceToOrder.name}</div>
                <div className="mt-1 text-xs text-[#60758A]">
                  Đơn giá: <span className="font-bold text-[#123B35]">{selectedServiceToOrder.priceFrom.toLocaleString("vi-VN")} ₫</span> / {selectedServiceToOrder.unit}
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold uppercase text-[#60758A]">Phòng giao hàng *</label>
                  <select
                    value={orderForm.roomNumber}
                    onChange={(e) => setOrderForm({ ...orderForm, roomNumber: e.target.value })}
                    className="mt-1 w-full rounded-xl border border-[#E1E9E6] bg-white px-3 py-2 text-sm font-semibold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  >
                    <option value="P.101">Phòng 101</option>
                    <option value="P.102">Phòng 102</option>
                    <option value="P.104">Phòng 104</option>
                    <option value="P.201">Phòng 201</option>
                    <option value="P.203">Phòng 203</option>
                    <option value="P.301">Phòng 301</option>
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-bold uppercase text-[#60758A]">Số lượng *</label>
                  <input
                    type="number"
                    min={1}
                    max={20}
                    value={orderForm.quantity}
                    onChange={(e) => setOrderForm({ ...orderForm, quantity: Math.max(1, Number(e.target.value)) })}
                    className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold uppercase text-[#60758A]">Tên người nhận *</label>
                  <input
                    type="text"
                    required
                    value={orderForm.residentName}
                    onChange={(e) => setOrderForm({ ...orderForm, residentName: e.target.value })}
                    className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase text-[#60758A]">Số điện thoại *</label>
                  <input
                    type="tel"
                    required
                    value={orderForm.residentPhone}
                    onChange={(e) => setOrderForm({ ...orderForm, residentPhone: e.target.value })}
                    className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Khung giờ giao *</label>
                <input
                  type="text"
                  required
                  value={orderForm.deliverySlot}
                  onChange={(e) => setOrderForm({ ...orderForm, deliverySlot: e.target.value })}
                  placeholder="Ví dụ: Giao ngay trong 30 phút, hoặc sau 17:00"
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Ghi chú cho đối tác</label>
                <textarea
                  rows={2}
                  value={orderForm.notes || ""}
                  onChange={(e) => setOrderForm({ ...orderForm, notes: e.target.value })}
                  placeholder="Ví dụ: Bấm chuông cửa phòng, đổi vỏ bình cũ..."
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] p-3 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="flex items-center justify-between rounded-2xl bg-[#DDF5EA]/50 p-3">
                <span className="text-xs font-semibold text-[#126B57]">Ước tính tổng tiền:</span>
                <span className="text-base font-black text-[#123B35]">
                  {(selectedServiceToOrder.priceFrom * orderForm.quantity).toLocaleString("vi-VN")} ₫
                </span>
              </div>

              <div className="mt-6 flex justify-end gap-3 border-t border-[#E1E9E6] pt-4">
                <button
                  type="button"
                  onClick={() => setSelectedServiceToOrder(null)}
                  className="rounded-xl border border-[#E1E9E6] px-4 py-2 text-sm font-semibold text-[#102A43] hover:bg-slate-50"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2 text-sm font-bold text-white shadow transition-colors hover:bg-[#15a26a]"
                >
                  Xác nhận đặt đơn
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL 2: Register New Provider */}
      {isRegisterProviderOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-lg rounded-3xl bg-white p-6 shadow-2xl">
            <div className="flex items-center justify-between border-b border-[#E1E9E6] pb-4">
              <h3 className="text-lg font-black text-[#102A43]">Đăng ký Đối tác Cung ứng Mới</h3>
              <button
                onClick={() => setIsRegisterProviderOpen(false)}
                className="rounded-full p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <form onSubmit={handleRegisterProvider} className="mt-4 space-y-4">
              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Tên cơ sở / Hộ kinh doanh *</label>
                <input
                  type="text"
                  required
                  value={providerForm.businessName}
                  onChange={(e) => setProviderForm({ ...providerForm, businessName: e.target.value })}
                  placeholder="Ví dụ: Tiệm Giặt Sấy Eco Wash Thảo Điền"
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold uppercase text-[#60758A]">Hotline đặt hàng *</label>
                  <input
                    type="tel"
                    required
                    value={providerForm.phone}
                    onChange={(e) => setProviderForm({ ...providerForm, phone: e.target.value })}
                    placeholder="0908123456"
                    className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase text-[#60758A]">Khung giờ mở cửa</label>
                  <input
                    type="text"
                    value={providerForm.operatingHours}
                    onChange={(e) => setProviderForm({ ...providerForm, operatingHours: e.target.value })}
                    className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Địa chỉ kinh doanh *</label>
                <input
                  type="text"
                  required
                  value={providerForm.address}
                  onChange={(e) => setProviderForm({ ...providerForm, address: e.target.value })}
                  placeholder="Số nhà, đường, phường, quận..."
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Mô tả dịch vụ & Cam kết</label>
                <textarea
                  rows={2}
                  value={providerForm.description}
                  onChange={(e) => setProviderForm({ ...providerForm, description: e.target.value })}
                  placeholder="Ghi rõ mặt hàng chủ lực, phạm vi phục vụ..."
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] p-3 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="mt-6 flex justify-end gap-3 border-t border-[#E1E9E6] pt-4">
                <button
                  type="button"
                  onClick={() => setIsRegisterProviderOpen(false)}
                  className="rounded-xl border border-[#E1E9E6] px-4 py-2 text-sm font-semibold text-[#102A43] hover:bg-slate-50"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2 text-sm font-bold text-white shadow transition-colors hover:bg-[#15a26a]"
                >
                  Xác nhận liên kết
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
