/** AwaitingSponsor: the owner who invited the station must confirm the listing before an administrator reviews it. */
export type ListingStatus = "Draft" | "AwaitingSponsor" | "Pending" | "Published" | "Unpublished" | "Rejected";
export interface LocalService {
  id: string; providerId: string; categoryId: string; name: string; description: string | null;
  priceFrom: number | null; priceTo: number | null; priceNote: string | null; openingHours: string | null;
  imageUrl: string | null; publishStatus: ListingStatus; rejectReason: string | null;
  reviewedBy: string | null; reviewedAt: string | null; latitude: number | null; longitude: number | null;
  createdAt: string; updatedAt: string;
  /** Owner who confirmed this version of the listing, for stations invited by an owner. */
  sponsorConfirmedBy?: string | null; sponsorConfirmedAt?: string | null;
}
/** A listing of a station the signed-in owner invited. */
export interface SponsoredLocalService { service: LocalService; providerName: string; providerAddress: string }
export type LocalServiceInput = Pick<LocalService, "categoryId" | "name" | "description" | "priceFrom" | "priceTo" | "priceNote" | "openingHours" | "imageUrl" | "latitude" | "longitude"> & {
  /** The full ordered list of the service's photos; leaving it out keeps the current ones. */
  photoIds?: string[];
};
export interface ServiceCategory { id: string; code: string; name: string; icon: string | null; sortOrder: number; isActive: boolean }
export type CategoryInput = Omit<ServiceCategory, "id">;
export interface ServiceNotice { id: string; title: string; content: string; referenceType: string | null }
export class LocalServiceError extends Error { constructor(message: string, public field?: string) { super(message); } }
