export interface DiscoveryService {
  id: string; placeId: string; name: string; description: string | null; categoryId: string; categoryName: string;
  providerId: string; providerName: string; phone: string; address: string;
  priceFrom: number | null; priceTo: number | null; priceNote: string | null; openingHours: string | null;
  imageUrl: string | null; photos?: Array<{ id: string; kind: string }>; servicePhotoIds?: string[]; latitude: number; longitude: number; distanceMeters: number | null; source: "SmartLiving";
}
export interface NearbySearchParams { latitude: number; longitude: number; radiusMeters: number; keyword: string; categoryId: string }
export interface DiscoveryCategory { id: string; name: string; isActive: boolean; sortOrder: number }
export interface DiscoveryLocation { latitude: number; longitude: number; label: string }
export interface DiscoveryAddress extends DiscoveryLocation { id: string }
export class DiscoveryError extends Error { constructor(message: string, public status: number, public field?: string) { super(message); } }
