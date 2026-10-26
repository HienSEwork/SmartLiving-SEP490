// FE-01 Authentication — HTTP data source for /api/v1/auth.

import {
  AuthError,
  MESSAGES,
  type AuthUser,
  type OtpPurpose,
  type RegisterInput,
  type RegisterResult,
  type Session,
  WEB_REGISTRATION_ROLE,
} from "../domain/auth";
import { GATEWAY_API_URL } from "../../../shared/api/gateway";

export const API_URL: string = GATEWAY_API_URL;

interface Envelope<T> {
  success: boolean;
  data: T;
  message: string | null;
  code?: string;
  field?: string | null;
}

export interface ApiResult<T> {
  data: T;
  message: string | null;
}

async function call<T>(path: string, method: string, body?: unknown, accessToken?: string): Promise<ApiResult<T>> {
  const headers: Record<string, string> = { Accept: "application/json" };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`;

  let response: Response;
  try {
    response = await fetch(`${API_URL}/auth${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new AuthError(0, "NETWORK", MESSAGES.offline);
  }

  const payload = (await response.json().catch(() => null)) as Envelope<T> | null;
  if (!response.ok) {
    if (response.status === 429) {
      throw new AuthError(429, "TOO_MANY_REQUESTS", "Bạn thử quá nhiều lần. Vui lòng đợi một phút rồi thử lại.");
    }
    throw new AuthError(
      response.status,
      payload?.code ?? `HTTP_${response.status}`,
      payload?.message ?? (response.status === 401 ? MESSAGES.sessionExpired : MESSAGES.unexpected),
      payload?.field ?? null,
    );
  }
  return { data: (payload?.data ?? null) as T, message: payload?.message ?? null };
}

export const authApi = {
  /** UC-01 */
  register: (input: RegisterInput) =>
    call<RegisterResult>("/register", "POST", { ...input, phone: input.phone || null, role: WEB_REGISTRATION_ROLE }),

  /** Resend OTP (UC-04, UC-06). Always "accepted" so the email's existence is not revealed. */
  sendOtp: (email: string, purpose: OtpPurpose) => call<null>("/otp/send", "POST", { email, purpose }),

  /** UC-06 */
  verifyEmail: (email: string, code: string) => call<null>("/email/verify", "POST", { email, code }),

  /** UC-02 */
  login: (email: string, password: string) => call<Session>("/login", "POST", { email, password }),

  refresh: (refreshToken: string) => call<Session>("/refresh", "POST", { refreshToken }),

  /** UC-03 */
  logout: (accessToken: string, refreshToken: string) =>
    call<null>("/logout", "POST", { refreshToken }, accessToken),

  /** UC-04 */
  forgotPassword: (email: string) => call<null>("/password/forgot", "POST", { email }),
  verifyResetOtp: (email: string, code: string) => call<null>("/password/verify-otp", "POST", { email, code }),
  resetPassword: (email: string, code: string, newPassword: string, confirmPassword: string) =>
    call<null>("/password/reset", "POST", { email, code, newPassword, confirmPassword }),

  /** UC-05 */
  changePassword: (accessToken: string, currentPassword: string, newPassword: string, confirmPassword: string) =>
    call<Session>("/password/change", "PUT", { currentPassword, newPassword, confirmPassword }, accessToken),

  me: (accessToken: string) => call<AuthUser>("/me", "GET", undefined, accessToken),
};
