/** AwaitingSponsor is a retired step (owners confirming invited providers' listings); such listings now wait as Pending. */
export type ListingStatus = "Draft" | "AwaitingSponsor" | "Pending" | "Published" | "Unpublished" | "Rejected";
export interface LocalService {
  id: string; providerId: string; categoryId: string; name: string; description: string | null;
  priceFrom: number | null; priceTo: number | null; priceNote: string | null; openingHours: string | null;
  imageUrl: string | null; publishStatus: ListingStatus; rejectReason: string | null;
  reviewedBy: string | null; reviewedAt: string | null; latitude: number | null; longitude: number | null;
  /** Own address of the service; null when it uses the one stored on an older provider profile. */
  address: string | null;
  createdAt: string; updatedAt: string;
  /** Owner who confirmed this version of the listing, for providers invited by an owner. */
  sponsorConfirmedBy?: string | null; sponsorConfirmedAt?: string | null;
  /** Every category of the service, the main one (categoryId) first. */
  categoryIds: string[];
}
export type LocalServiceInput = Pick<LocalService, "categoryIds" | "name" | "description" | "priceFrom" | "priceTo" | "priceNote" | "openingHours" | "imageUrl" | "latitude" | "longitude" | "address"> & {
  /** The full ordered list of the service's photos; leaving it out keeps the current ones. */
  photoIds?: string[];
};
export interface ServiceCategory { id: string; code: string; name: string; icon: string | null; sortOrder: number; isActive: boolean }
export type CategoryInput = Omit<ServiceCategory, "id">;
export interface ServiceNotice { id: string; title: string; content: string; referenceType: string | null }
export class LocalServiceError extends Error { constructor(message: string, public field?: string) { super(message); } }
