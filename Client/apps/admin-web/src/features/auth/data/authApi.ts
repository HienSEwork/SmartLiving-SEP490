// FE-01 Authentication — HTTP data source for /api/v1/auth.

import {
  AuthError,
  MESSAGES,
  type AuthUser,
  type OtpPurpose,
  type OtpSendResult,
  type RegisterInput,
  type RegisterResult,
  type Session,
  WEB_REGISTRATION_ROLE,
} from "../domain/auth";
import { GATEWAY_API_URL } from "../../../shared/api/gateway";
import { t } from "../../../shared/i18n/language";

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

/** Session as returned by the API; `refreshToken` is always null in cookie mode. */
interface SessionPayload extends Session {
  refreshToken?: string | null;
}

/** Keeps only what the portal may hold in memory: never a refresh token. */
function toSession({ accessToken, accessTokenExpiresAt, refreshTokenExpiresAt, user }: SessionPayload): Session {
  return { accessToken, accessTokenExpiresAt, refreshTokenExpiresAt, user };
}

async function call<T>(path: string, method: string, body?: unknown, accessToken?: string): Promise<ApiResult<T>> {
  // Cookie mode: the API keeps the refresh token in an HttpOnly cookie scoped to /auth instead of the JSON body.
  // The custom header also makes every auth call a CORS-preflighted request, which protects the cookie from CSRF.
  const headers: Record<string, string> = { Accept: "application/json", "X-Auth-Mode": "cookie" };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`;

  let response: Response;
  try {
    response = await fetch(`${API_URL}/auth${path}`, {
      method,
      headers,
      credentials: "include", // send / receive the refresh-token cookie through the gateway
      cache: "no-store",
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new AuthError(0, "NETWORK", MESSAGES.offline);
  }

  const payload = (await response.json().catch(() => null)) as Envelope<T> | null;
  if (!response.ok) {
    if (response.status === 429) {
      throw new AuthError(429, "TOO_MANY_REQUESTS", t("Bạn thử quá nhiều lần. Vui lòng đợi một phút rồi thử lại."));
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

  /** Resend OTP (UC-04, UC-06); the answer carries the resend cooldown left on the server. */
  sendOtp: (email: string, purpose: OtpPurpose) => call<OtpSendResult>("/otp/send", "POST", { email, purpose }),

  /** UC-06 */
  verifyEmail: (email: string, code: string) => call<null>("/email/verify", "POST", { email, code }),

  /** UC-02 */
  login: async (email: string, password: string): Promise<ApiResult<Session>> => {
    const result = await call<SessionPayload>("/login", "POST", { email, password });
    return { ...result, data: toSession(result.data) };
  },

  /** Rotates the refresh-token cookie and returns a new access token. */
  refresh: async (): Promise<ApiResult<Session>> => {
    const result = await call<SessionPayload>("/refresh", "POST", {});
    return { ...result, data: toSession(result.data) };
  },

  /** UC-03. Works without a valid access token: the server revokes the cookie's refresh token and deletes the cookie. */
  logout: (accessToken?: string) => call<null>("/logout", "POST", {}, accessToken),

  /** UC-04 */
  /** BR-06: the same answer (and cooldown) whether or not the email has an account. */
  forgotPassword: (email: string) => call<OtpSendResult>("/password/forgot", "POST", { email }),
  verifyResetOtp: (email: string, code: string) => call<null>("/password/verify-otp", "POST", { email, code }),
  resetPassword: (email: string, code: string, newPassword: string, confirmPassword: string) =>
    call<null>("/password/reset", "POST", { email, code, newPassword, confirmPassword }),

  /** UC-05 */
  changePassword: async (accessToken: string, currentPassword: string, newPassword: string, confirmPassword: string) => {
    const result = await call<SessionPayload>("/password/change", "PUT", { currentPassword, newPassword, confirmPassword }, accessToken);
    return { ...result, data: toSession(result.data) };
  },

  me: (accessToken: string) => call<AuthUser>("/me", "GET", undefined, accessToken),
};
