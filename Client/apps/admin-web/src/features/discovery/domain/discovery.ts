export type AmenityCategory =
  | "BUS_METRO"
  | "MART"
  | "HOSPITAL"
  | "COFFEE_WORK"
  | "LAUNDRY"
  | "EDUCATION"
  | "BANK"
  | "OTHER";

export interface PropertyLocation {
  id: string;
  name: string;
  code: string;
  address: string;
  district: string;
  latitude: number;
  longitude: number;
  totalRooms: number;
}

export interface NearbyAmenity {
  placeId: string;
  name: string;
  category: AmenityCategory;
  address: string;
  latitude: number;
  longitude: number;
  distanceMeters: number;
  walkingMinutes: number;
  source: "OpenStreetMap" | "GooglePlaces" | "SmartLivingVerified";
  rating?: number;
  isOpenNow?: boolean;
  notes?: string;
}

export interface NearbySearchParams {
  latitude: number;
  longitude: number;
  radiusMeters?: number;
  category?: AmenityCategory | "ALL";
}
