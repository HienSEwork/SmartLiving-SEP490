import { t } from "../../../../shared/i18n/language";

export type VerificationStatus =
  | "Draft"
  | "Pending"
  | "Verified"
  | "Rejected"
  | "VERIFIED"
  | "PENDING"
  | "REJECTED";

export interface MiniHouse {
  id: string;
  ownerId?: string;
  name: string;
  address: string;
  ward?: string;
  district?: string;
  city?: string;
  latitude?: number;
  longitude?: number;
  verificationStatus: VerificationStatus;
  rejectReason?: string;
  status?: "Active" | "Inactive" | string;
  roomCount: number;
  occupiedRooms: number;
  image?: string;
  priceFrom?: number;
  tags?: string[];
  description?: string;
  amenities?: string[];
  createdAt?: string;
  updatedAt?: string;
}


export type ListingKind = "Mini-house" | "Room" | "Apartment";

/** Vietnamese label of a listing kind, as shown on the public site. */
export const LISTING_KIND_LABEL: Record<ListingKind, string> = {
  "Mini-house": t("Nhà trọ"),
  Room: t("Phòng trọ"),
  Apartment: t("Căn hộ"),
};

export interface PropertyListingItem {
  id: string;
  type: ListingKind;
  title: string;
  miniHouseName?: string;
  address: string;
  district: string;
  city: string;
  beds: number;
  baths: number;
  /** Floor area in m². */
  area: number;
  /** Monthly rent in VND. */
  price: number;
  /** Deposit in VND. */
  deposit: number;
  image: string;
  gallery: string[];
  status: "AVAILABLE" | "OCCUPIED" | "MAINTENANCE" | "RESERVED";
  featured?: boolean;
  rating: number;
  reviewsCount: number;
  amenities: string[];
  description: string;
  host: { name: string; verified: boolean; rating: number; reviewsCount: number };
}

export type PropertySort = "popular" | "price-asc" | "price-desc" | "area-desc";

/** Full amount up to 12 digits ("4.500.000đ"); longer amounts are shown in billions ("1.234,5 Bđ"). */
export const formatAmount = (value: number) =>
  Math.abs(value) >= 1e12
    ? `${(value / 1e9).toLocaleString("vi-VN", { maximumFractionDigits: 1 })} B`
    : value.toLocaleString("vi-VN");

export const formatVnd = (value: number) => t("{0} đ", formatAmount(value));
