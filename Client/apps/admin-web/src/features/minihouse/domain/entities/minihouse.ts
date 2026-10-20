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
  "Mini-house": "Nhà trọ",
  Room: "Phòng trọ",
  Apartment: "Căn hộ",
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

/** "4.500.000đ" */
export const formatVnd = (value: number) => `${value.toLocaleString("vi-VN")}đ`;
