// Client-side checks mirroring the server rules so users get instant feedback. The API remains authoritative.

import { OTP_LENGTH } from "../domain/auth";

export type FieldErrors<K extends string> = Partial<Record<K, string>>;

export const required = (value: string, label: string) => (value.trim() ? undefined : `Vui lòng nhập ${label}.`); // MSG02

export function validateEmail(value: string): string | undefined {
  if (!value.trim()) return required(value, "email");
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.trim()) ? undefined : "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại."; // MSG03
}

/** BR-03: at least 8 characters with both letters and numbers. */
export function validatePassword(value: string, label = "mật khẩu"): string | undefined {
  if (!value) return required(value, label);
  if (value.length < 8 || value.length > 128 || !/\p{L}/u.test(value) || !/\d/.test(value)) {
    return "Mật khẩu phải có ít nhất 8 ký tự, gồm cả chữ và số.";
  }
  return undefined;
}

export const validateConfirmation = (password: string, confirmation: string) =>
  password === confirmation ? undefined : "Mật khẩu xác nhận không khớp.";

export function validatePhone(value: string): string | undefined {
  if (!value.trim()) return undefined; // optional
  return /^\+?\d{8,15}$/.test(value.trim()) ? undefined : "Số điện thoại không hợp lệ. Vui lòng kiểm tra lại.";
}

export const validateOtp = (value: string) =>
  new RegExp(`^\\d{${OTP_LENGTH}}$`).test(value) ? undefined : `Nhập mã ${OTP_LENGTH} chữ số trong email.`;

export function hasErrors<K extends string>(errors: FieldErrors<K>): boolean {
  return Object.values(errors).some(Boolean);
}
