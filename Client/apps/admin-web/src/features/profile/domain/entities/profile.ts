// FE-02 Profile Management — domain types and client-side validation (the Core API re-checks everything).

import { t } from "../../../../shared/i18n/language";

export type Gender = "Male" | "Female" | "Other";
export type IdentityDocType = "IdCard" | "Passport" | "StudentCard" | "Other";
export type IdentityDocStatus = "Uploaded" | "Reviewed" | "Rejected";

export interface UserProfile {
  id: string;
  email: string;
  displayName: string;
  phone: string | null;
  role: string;
  /** Absolute URL, or a path relative to the gateway API base that needs the bearer token. */
  avatarUrl: string | null;
  dateOfBirth: string | null; // yyyy-MM-dd
  gender: Gender | null;
  address: string | null;
}

export interface UpdateProfileInput {
  displayName: string;
  phone: string;
  dateOfBirth: string;
  gender: Gender | "";
  address: string;
}

export interface IdentityDocument {
  id: string;
  docType: IdentityDocType;
  status: IdentityDocStatus;
  uploadedAt: string;
  reviewedAt: string | null;
  /** A replacement ID card (second one on) that the managing owner verifies. */
  requiresReview: boolean;
  rejectReason: string | null;
}

/** Owner: a resident's replacement ID card to verify, with the card it replaces. */
export interface IdentityReview {
  id: string;
  residentName: string;
  residentPhone: string | null;
  status: IdentityDocStatus;
  uploadedAt: string;
  reviewedAt: string | null;
  rejectReason: string | null;
  previousDocumentId: string | null;
  previousUploadedAt: string | null;
}

/** Same limits as IdentityReviewService on the server. */
export const IDENTITY_REJECT_REASON = { min: 5, max: 300 } as const;

/** Status shown to the resident: replacement ID cards wait for, then show, the owner's decision. */
export function identityStatusLabel(doc: Pick<IdentityDocument, "status" | "requiresReview">): string {
  if (doc.requiresReview) {
    if (doc.status === "Uploaded") return t("Chờ chủ trọ xác minh");
    if (doc.status === "Reviewed") return t("Chủ trọ đã xác minh");
    return t("Bị chủ trọ từ chối");
  }
  return DOC_STATUS_LABELS[doc.status] ?? doc.status;
}

export const GENDER_LABELS: Record<Gender, string> = { Male: "Nam", Female: t("Nữ"), Other: t("Khác") };

export const DOC_TYPE_LABELS: Record<IdentityDocType, string> = {
  IdCard: "CCCD / CMND",
  Passport: t("Hộ chiếu"),
  StudentCard: t("Thẻ sinh viên"),
  Other: t("Giấy tờ khác"),
};

export const DOC_STATUS_LABELS: Record<IdentityDocStatus, string> = {
  Uploaded: t("Đã tải lên"),
  Reviewed: t("Đã xác minh"),
  Rejected: t("Bị từ chối"),
};

/** BR-08 limits, mirrored from the Core API. */
export const AVATAR_RULE = { types: ["image/jpeg", "image/png", "image/webp"], maxBytes: 2 * 1024 * 1024, label: t("JPEG, PNG hoặc WebP, tối đa 2 MB") };
export const IDENTITY_DOC_RULE = { types: ["image/jpeg", "image/png", "application/pdf"], maxBytes: 5 * 1024 * 1024, label: t("JPEG, PNG hoặc PDF, tối đa 5 MB") };

export type FieldErrors = Partial<Record<keyof UpdateProfileInput, string>>;

/** Same limits as ProfileService (BR-07). */
export const PROFILE_RULES = {
  name: { min: 2, max: 150 },
  address: { min: 5, max: 300 },
  age: { min: 16, max: 120 },
  maxIdentityDocuments: 10,
} as const;

/** Trims and collapses runs of whitespace, like the Core API does before saving. */
export function collapseSpaces(value: string): string {
  return value.trim().replace(/\s+/g, " ");
}

/** Removes the separators people commonly type in phone numbers (spaces, dots, dashes). */
export function normalizePhone(value: string): string {
  return value.replace(/[\s.-]/g, "");
}

const NAME_PATTERN = /^[\p{L}\p{M}\p{Nd} .,'()&-]+$/u;
const PHONE_PATTERN = /^(0\d{9}|\+84\d{9})$/;

function yearsAgo(today: Date, years: number): Date {
  return new Date(today.getFullYear() - years, today.getMonth(), today.getDate());
}

/** BR-07: same rules as ProfileService.UpdateAsync. */
export function validateProfile(input: UpdateProfileInput, today = new Date()): FieldErrors {
  const errors: FieldErrors = {};
  const { name, address, age } = PROFILE_RULES;

  const displayName = collapseSpaces(input.displayName);
  if (!displayName) errors.displayName = t("Vui lòng nhập tên hiển thị.");
  else if (displayName.length < name.min || displayName.length > name.max)
    errors.displayName = t("Tên hiển thị phải từ {0} đến {1} ký tự.", name.min, name.max);
  else if (!NAME_PATTERN.test(displayName) || !/\p{L}/u.test(displayName))
    errors.displayName = t("Tên chỉ gồm chữ, số, khoảng trắng và các ký tự . , ' ( ) & -");

  const phone = normalizePhone(input.phone);
  if (phone && !PHONE_PATTERN.test(phone)) errors.phone = t("Số điện thoại Việt Nam: 0 hoặc +84 theo sau là 9 chữ số.");

  if (input.dateOfBirth) {
    const dob = new Date(`${input.dateOfBirth}T00:00:00`);
    const midnight = new Date(today.getFullYear(), today.getMonth(), today.getDate());
    if (Number.isNaN(dob.getTime())) errors.dateOfBirth = t("Ngày sinh không hợp lệ.");
    else if (dob > midnight) errors.dateOfBirth = t("Ngày sinh không được ở tương lai.");
    else if (dob > yearsAgo(midnight, age.min) || dob < yearsAgo(midnight, age.max))
      errors.dateOfBirth = t("Tuổi phải từ {0} đến {1}.", age.min, age.max);
  }

  const addr = collapseSpaces(input.address);
  if (addr) {
    if (addr.length < address.min || addr.length > address.max) errors.address = t("Địa chỉ thường trú phải từ {0} đến {1} ký tự.", address.min, address.max);
    else if (/[<>]/.test(addr)) errors.address = t("Địa chỉ thường trú không được chứa ký tự < hoặc >.");
  }
  return errors;
}

/** True when saving `input` would not change `profile` (after the same normalisation as the server). */
export function isUnchanged(profile: UserProfile, input: UpdateProfileInput): boolean {
  return (
    collapseSpaces(input.displayName) === profile.displayName &&
    (normalizePhone(input.phone) || null) === profile.phone &&
    (input.dateOfBirth || null) === profile.dateOfBirth &&
    (input.gender || null) === profile.gender &&
    (collapseSpaces(input.address) || null) === profile.address
  );
}

/** Returns an error message, or null when the file satisfies the rule. */
export function validateFile(file: File | null, rule: { types: string[]; maxBytes: number; label: string }): string | null {
  if (!file) return t("Vui lòng chọn một tệp.");
  if (file.size === 0) return t("Tệp đang trống.");
  if (!rule.types.includes(file.type) || file.size > rule.maxBytes) return t("Tệp phải là {0}.", rule.label);
  return null;
}
