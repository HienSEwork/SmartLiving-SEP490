import { t } from "../../../shared/i18n/language";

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

export const PROFILE_STATUS_LABEL: Record<BusinessProfileStatus, string> = {
  Draft: t("Bản nháp"), Pending: t("Chờ duyệt"), Approved: t("Đã duyệt"),
  Rejected: t("Bị từ chối"), Inactive: t("Tạm ngưng"), Suspended: t("Bị đình chỉ"),
};

function comparablePhone(phone: string): string {
  const digits = phone.replace(/\D/g, "");
  return digits.startsWith("84") && digits.length >= 11 ? "0" + digits.slice(2) : digits;
}

function metersBetween(a: BusinessProfile, b: BusinessProfile): number {
  if (a.latitude === null || a.longitude === null || b.latitude === null || b.longitude === null) return Infinity;
  const rad = Math.PI / 180, dLat = (b.latitude - a.latitude) * rad, dLon = (b.longitude - a.longitude) * rad;
  const h = Math.sin(dLat / 2) ** 2 + Math.cos(a.latitude * rad) * Math.cos(b.latitude * rad) * Math.sin(dLon / 2) ** 2;
  return 6371000 * 2 * Math.atan2(Math.sqrt(Math.min(1, h)), Math.sqrt(Math.max(0, 1 - h)));
}

/** Signs of a spam or copied registration, shown to the administrator before a decision. */
export function profileWarnings(profile: BusinessProfile, all: BusinessProfile[]): string[] {
  return all.filter((other) => other.id !== profile.id && other.status !== "Suspended").flatMap((other) => [
    ...(comparablePhone(other.phone) === comparablePhone(profile.phone)
      ? [t("Trùng số điện thoại với nhà cung cấp \"{0}\" ({1}).", other.businessName, PROFILE_STATUS_LABEL[other.status] ?? other.status)] : []),
    ...(metersBetween(profile, other) < 30 ? [t("Ghim cách cơ sở \"{0}\" chưa tới 30 m.", other.businessName)] : []),
  ]);
}
