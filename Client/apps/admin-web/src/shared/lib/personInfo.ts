import { t } from "../i18n/language";

/**
 * UC-08 rules for a person's name and phone, the same as the Core API (PersonInfoRules). Every form that enters them for an
 * account (My profile, the technician invitation) uses these, so a value accepted once is never refused later.
 */
export const NAME_LENGTH = { min: 2, max: 150 } as const;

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

/** Why a non-empty name is refused, or null when it is valid. `label` names the field, e.g. "Họ tên". */
export function nameProblem(value: string, label: string): string | null {
  const name = collapseSpaces(value);
  if (name.length < NAME_LENGTH.min || name.length > NAME_LENGTH.max)
    return t("{0} phải từ {1} đến {2} ký tự.", label, NAME_LENGTH.min, NAME_LENGTH.max);
  if (!NAME_PATTERN.test(name) || !/\p{L}/u.test(name)) return t("Tên chỉ gồm chữ, số, khoảng trắng và các ký tự . , ' ( ) & -");
  return null;
}

/** Why a non-empty phone is refused (Vietnamese number), or null when it is valid. */
export function phoneProblem(value: string): string | null {
  return PHONE_PATTERN.test(normalizePhone(value)) ? null : t("Số điện thoại Việt Nam: 0 hoặc +84 theo sau là 9 chữ số.");
}
