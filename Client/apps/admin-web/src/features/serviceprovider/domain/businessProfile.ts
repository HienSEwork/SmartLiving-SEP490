/** Inactive = paused by the provider (it can resume); Suspended = suspended by an administrator with a reason. */
export type BusinessProfileStatus = "Draft" | "Pending" | "Approved" | "Rejected" | "Inactive" | "Suspended";
export interface BusinessProfile {
  id: string;
  businessName: string;
  phone: string;
  address: string;
  latitude: number | null;
  longitude: number | null;
  description: string | null;
  operatingHours: string | null;
  status: BusinessProfileStatus;
  rejectReason: string | null;
  suspendReason?: string | null;
  suspendedAt?: string | null;
  /** Administrator or owner whose invitation code created the profile; null for profiles created before invitations. */
  invitedBy?: string | null;
  invitedByName?: string | null;
  createdAt: string;
  updatedAt: string;
}
export type BusinessProfileInput = Pick<BusinessProfile, "businessName" | "phone" | "address" | "latitude" | "longitude" | "description" | "operatingHours">;

/** One-time code an owner with a verified Mini-House or an administrator gives a business so it can create its profile. */
export interface ProviderInvitation {
  id: string;
  code: string;
  note: string | null;
  status: "Pending" | "Accepted" | "Revoked" | "Expired";
  createdAt: string;
  expiresAt: string;
  usedAt: string | null;
  usedByBusinessName: string | null;
}
export class BusinessProfileError extends Error {
  constructor(message: string, public field?: string) { super(message); }
}

export interface ProviderNotice {
  id: string;
  title: string;
  content: string;
  referenceType: string | null;
  referenceId: string | null;
  createdAt: string;
}
