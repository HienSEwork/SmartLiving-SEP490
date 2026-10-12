// FE-01 Authentication — domain types and rules shared by the data and presentation layers.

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
}

export interface Session {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
  user: AuthUser;
}

export interface RegisterInput {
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
 * Technicians get only their maintenance screens (FE-10, FE-12). Service providers use the mobile app.
 */
export const WEB_PORTAL_ROLES: readonly Role[] = ["OWNER", "ADMIN", "RESIDENT", "TECHNICIAN"];

/** Roles that manage properties in the portal; every other portal role sees only its own screens. */
export const MANAGEMENT_ROLES: readonly Role[] = ["OWNER", "ADMIN"];

/** Accounts registered on the web portal are Property Owner accounts. */
export const WEB_REGISTRATION_ROLE: Role = "OWNER";

export const OTP_LENGTH = 6;
export const OTP_RESEND_SECONDS = 60;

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
  success: "Operation completed successfully.", // MSG05
  confirm: "Are you sure you want to continue?", // MSG06
  forbidden: "You do not have permission to perform this action.", // MSG10
  unexpected: "An unexpected error occurred. Please try again later.", // MSG15
  offline: "Cannot reach the SmartLiving server. Please check your connection and try again.",
  sessionExpired: "Your session has expired. Please log in again.",
} as const;

export function isSessionUsable(session: Session | null, now = Date.now()): session is Session {
  return !!session && Date.parse(session.refreshTokenExpiresAt) > now;
}

/** True while the access token has at least `marginMs` of life left. */
export function isAccessTokenFresh(session: Session, now = Date.now(), marginMs = 30_000): boolean {
  return Date.parse(session.accessTokenExpiresAt) - now > marginMs;
}
