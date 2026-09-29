// Client-side checks mirroring the server rules so users get instant feedback. The API remains authoritative.

import { OTP_LENGTH } from "../domain/auth";

export type FieldErrors<K extends string> = Partial<Record<K, string>>;

export const required = (value: string, label: string) => (value.trim() ? undefined : `The ${label} field is required.`); // MSG02

export function validateEmail(value: string): string | undefined {
  if (!value.trim()) return required(value, "email");
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.trim()) ? undefined : "Invalid input. Please check again."; // MSG03
}

/** BR-03: at least 8 characters with both letters and numbers. */
export function validatePassword(value: string, label = "password"): string | undefined {
  if (!value) return required(value, label);
  if (value.length < 8 || value.length > 128 || !/\p{L}/u.test(value) || !/\d/.test(value)) {
    return "Password must be at least 8 characters and contain both letters and numbers.";
  }
  return undefined;
}

export const validateConfirmation = (password: string, confirmation: string) =>
  password === confirmation ? undefined : "Password confirmation does not match.";

export function validatePhone(value: string): string | undefined {
  if (!value.trim()) return undefined; // optional
  return /^\+?\d{8,15}$/.test(value.trim()) ? undefined : "Invalid input. Please check again.";
}

export const validateOtp = (value: string) =>
  new RegExp(`^\\d{${OTP_LENGTH}}$`).test(value) ? undefined : `Enter the ${OTP_LENGTH}-digit code from the email.`;

export function hasErrors<K extends string>(errors: FieldErrors<K>): boolean {
  return Object.values(errors).some(Boolean);
}
