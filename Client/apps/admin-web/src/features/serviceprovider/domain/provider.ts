export type ServiceCategory =
  | "WATER_DELIVERY"
  | "LAUNDRY"
  | "CLEANING"
  | "MOTORBIKE"
  | "FOOD_GROCERY"
  | "OTHER";

export type ProviderStatus = "VERIFIED" | "PENDING" | "SUSPENDED";
export type ServicePublishStatus = "PUBLISHED" | "UNPUBLISHED";
export type OrderStatus = "PENDING" | "ACCEPTED" | "DELIVERING" | "COMPLETED" | "CANCELLED";

export interface ServiceProviderItem {
  id: string;
  businessName: string;
  phone: string;
  address: string;
  latitude?: number;
  longitude?: number;
  description?: string;
  status: ProviderStatus;
  rating: number;
  reviewCount: number;
  activeServicesCount: number;
  operatingHours: string;
  verifiedAt?: string;
}

export interface LocalServiceItem {
  id: string;
  providerId: string;
  providerName: string;
  providerPhone: string;
  category: ServiceCategory;
  name: string;
  description?: string;
  priceFrom: number;
  priceTo?: number;
  unit: string;
  openingHours?: string;
  publishStatus: ServicePublishStatus;
  deliveryEstimate: string;
  popularTag?: string;
}

export interface ServiceOrderRequest {
  serviceId: string;
  roomNumber: string;
  residentName: string;
  residentPhone: string;
  deliverySlot: string;
  quantity: number;
  notes?: string;
}

export interface ServiceOrderItem {
  id: string;
  serviceId: string;
  serviceName: string;
  providerName: string;
  roomNumber: string;
  residentName: string;
  residentPhone: string;
  deliverySlot: string;
  quantity: number;
  totalPrice: number;
  status: OrderStatus;
  notes?: string;
  createdAt: string;
}
