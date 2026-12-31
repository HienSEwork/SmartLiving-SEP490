// FE-01 Authentication — domain types and rules shared by the data and presentation layers.

import { t } from "../../../shared/i18n/language";

export type Role = "RESIDENT" | "OWNER" | "TECHNICIAN" | "PROVIDER" | "ADMIN";
export type AccountStatus = "UNVERIFIED" | "ACTIVE" | "LOCKED";
export type OtpPurpose = "EMAIL_VERIFICATION" | "PASSWORD_RESET";

export interface AuthUser {
  id: string;
  email: string;
  displayName: string;
  phone: string | null;
  role: Role;
  status: AccountStatus;
  /** Still on the temporary password an owner handed over: only the password can be changed. */
  mustChangePassword?: boolean;
}

/**
 * A signed-in session as the web portal sees it. The refresh token is deliberately absent: the gateway keeps it in an
 * HttpOnly cookie that scripts (and therefore XSS) cannot read. The access token lives in memory only.
 */
export interface Session {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshTokenExpiresAt: string;
  user: AuthUser;
}

/** Accounts a guest can create; residents get theirs from their owner, technicians by invitation. */
export type RegistrationRole = "OWNER" | "PROVIDER";

export interface RegisterInput {
  role: RegistrationRole;
  fullName: string;
  email: string;
  phone: string;
  password: string;
  confirmPassword: string;
}

export interface RegisterResult {
  userId: string;
  email: string;
  status: AccountStatus;
  otpSent: boolean;
}

/**
 * Roles allowed into the web portal. Property Owners and Administrators manage everything; Residents and
 * Technicians get only their maintenance screens (FE-10, FE-12); service providers manage their profile and services.
 */
export const WEB_PORTAL_ROLES: readonly Role[] = ["OWNER", "ADMIN", "RESIDENT", "TECHNICIAN", "PROVIDER"];

/** Roles that manage properties in the portal; every other portal role sees only its own screens. */
export const MANAGEMENT_ROLES: readonly Role[] = ["OWNER", "ADMIN"];


export const OTP_LENGTH = 6;
export const OTP_RESEND_SECONDS = 60;

/** Answer to an OTP request: 0 when a new code was emailed, otherwise the seconds left before another can be sent. */
export interface OtpSendResult {
  retryAfterSeconds: number;
}

/** Countdown to show after an OTP request: the server's remaining cooldown, or a full one when a new code was sent. */
export const resendCountdown = (retryAfterSeconds: number | undefined) =>
  retryAfterSeconds && retryAfterSeconds > 0 ? retryAfterSeconds : OTP_RESEND_SECONDS;

/** Error returned by the Core API. `code` follows the Report 3 message list (MSG02, MSG07, MSG09 …). */
export class AuthError extends Error {
  constructor(
    public readonly status: number,
    public readonly code: string,
    message: string,
    public readonly field: string | null = null,
  ) {
    super(message);
    this.name = "AuthError";
  }
}

export const MESSAGES = {
  success: t("Thao tác thành công."), // MSG05
  confirm: t("Bạn có chắc muốn tiếp tục?"), // MSG06
  forbidden: t("Bạn không có quyền thực hiện thao tác này."), // MSG10
  unexpected: t("Đã có lỗi xảy ra. Vui lòng thử lại sau."), // MSG15
  offline: t("Không kết nối được máy chủ SmartLiving. Vui lòng kiểm tra mạng và thử lại."),
  sessionExpired: t("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại."),
} as const;

export function isSessionUsable(session: Session | null, now = Date.now()): session is Session {
  return !!session && Date.parse(session.refreshTokenExpiresAt) > now;
}

/** True while the access token has at least `marginMs` of life left. */
export function isAccessTokenFresh(session: Session, now = Date.now(), marginMs = 30_000): boolean {
  return Date.parse(session.accessTokenExpiresAt) - now > marginMs;
}
