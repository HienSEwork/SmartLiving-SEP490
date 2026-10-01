export type PropertyType = "all" | "minihouse" | "room" | "apartment";

export type VerificationStatus = "VERIFIED" | "PENDING" | "REJECTED";

export interface MiniHouse {
  id: string;
  name: string;
  address: string;
  district?: string;
  city?: string;
  verificationStatus: VerificationStatus;
  roomCount: number;
  occupiedRooms: number;
  image?: string;
  priceFrom?: number;
  tags?: string[];
  description?: string;
  amenities?: string[];
}

export interface PropertyListingItem {
  id: string;
  type: "Mini-house" | "Room" | "Apartment";
  title: string;
  miniHouseName?: string;
  address: string;
  district: string;
  city: string;
  beds: number;
  baths: number;
  area: number;
  price: number;
  deposit: number;
  image: string;
  gallery: string[];
  status: "AVAILABLE" | "OCCUPIED" | "MAINTENANCE" | "RESERVED";
  featured?: boolean;
  rating: number;
  reviewsCount: number;
  ecoScore: number;
  amenities: string[];
  description: string;
}

export interface PropertyFilterState {
  keyword: string;
  city: string;
  type: PropertyType;
  priceRange: [number, number];
  beds: string;
  amenities: string[];
  sortBy: "recommended" | "price-asc" | "price-desc" | "area-desc";
}
