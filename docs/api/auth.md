# Authentication API (FE-01)

Owner: HienNN · Use cases UC-01 … UC-06 · Base path `/api/v1/auth`

| Method | Path | Auth | Purpose |
|---|---|---|---|
| POST | `/register` | – | UC-01 create account (status `UNVERIFIED`) and email a 6-digit OTP |
| POST | `/email/verify` | – | UC-06 verify email OTP → status `ACTIVE` |
| POST | `/otp/send` | – | resend OTP (`EMAIL_VERIFICATION` or `PASSWORD_RESET`), 60 s cooldown; answers `{ retryAfterSeconds }` |
| POST | `/login` | – | UC-02 returns access token (30 min) + refresh token (7 days) |
| POST | `/refresh` | refresh token (cookie or body) | rotate refresh token; reusing an old one ends every session of the user |
| POST | `/logout` | Bearer and/or refresh token | UC-03 revoke refresh token and current access token; works after the access token expired |
| POST | `/password/forgot` | – | UC-04 email a reset OTP (same answer whether or not the email exists); answers `{ retryAfterSeconds }` |
| POST | `/password/verify-otp` | – | UC-04 check the reset OTP before showing the new-password form |
| POST | `/password/reset` | – | UC-04 set new password; ends every session; emails a confirmation notice |
| PUT | `/password/change` | Bearer | UC-05 change password; returns a new token pair; emails a confirmation notice |
| GET | `/me` | Bearer | current user |

Success body: `{ "success": true, "data": …, "message": … }`.
Error body: `{ "success": false, "code": "MSG07", "message": "Incorrect email or password.", "field": null }`.
Codes follow Report 3 §5.3 (`MSG02` required, `MSG03` invalid, `MSG04` duplicate, `MSG07` bad credentials,
`MSG09` invalid/expired OTP) plus `EMAIL_NOT_VERIFIED`, `ACCOUNT_LOCKED`, `PASSWORD_POLICY`,
`ACCOUNT_TEMPORARILY_LOCKED`, `PASSWORD_MISMATCH`, `INVALID_CURRENT_PASSWORD`, `PASSWORD_UNCHANGED`, `INVALID_REFRESH_TOKEN`.
Auth endpoints are rate-limited per IP and answer `429` when exceeded: credential endpoints (login, register, OTP,
password) share `Auth:RequestsPerMinutePerIp` (default 20); session upkeep (`/refresh`, `/logout`, `/me`) uses
`Auth:SessionRequestsPerMinutePerIp` (default 120). Responses carrying tokens are sent with `Cache-Control: no-store`.

## Refresh token transport

| Client | Request | Refresh token |
|---|---|---|
| admin-web (browser) | header `X-Auth-Mode: cookie`, `fetch(..., { credentials: "include" })` | HttpOnly cookie `sl_refresh` (`Secure`, `SameSite=Strict`, `Path=/api/v1/auth`); `refreshToken` in the JSON body is `null` |
| mobile / scripts | no `X-Auth-Mode` header | `refreshToken` in the JSON body, sent back in the body of `/refresh` and `/logout` |

- The web portal keeps the access token in memory only and never sees the refresh token, so an XSS cannot steal a
  session that outlives the page. `localStorage` holds only the sign-in expiry, used to sync sign-in/out between tabs.
- The cookie is read only when `X-Auth-Mode: cookie` is present: a cross-site form cannot set that header, and a
  cross-site script needs a CORS preflight that the gateway refuses (CSRF protection on top of `SameSite=Strict`).
- The gateway allows credentials for the origins in `Cors:Origins` (plus any `http://localhost:*` in Development).
  The portal and the gateway must be on the same site (e.g. `app.example.com` / `api.example.com`); otherwise set
  `Auth:RefreshCookieSameSite=None` behind HTTPS.

Failures answered by the framework use the same error body on every endpoint of the API:

| Status | `code` | When |
|---|---|---|
| 401 | `UNAUTHORIZED` | no access token ("Please log in to continue.") or an expired / revoked one ("Your session has expired…") |
| 403 | `MSG10` | signed in, but the role may not call this endpoint |
| 429 | `TOO_MANY_REQUESTS` | rate limit reached; `Retry-After: 60` |

## Security audit (BR-44)

Every security event is written to `AuditLogs` (entity `User`, actor = the account, IP address, request id), in the
same transaction as the change it describes: `REGISTER`, `EMAIL_VERIFIED`, `LOGIN`, `LOGIN_FAILED` (wrong password,
unknown email, unverified or locked account, attempt during a lockout), `ACCOUNT_TEMPORARILY_LOCKED`, `TOKEN_REFRESH`,
`TOKEN_REUSE_DETECTED`, `LOGOUT`, `PASSWORD_RESET_REQUESTED`, `PASSWORD_RESET`, `PASSWORD_CHANGED`.
Passwords, OTPs and tokens are never written to the log.

## Rules implemented

- Login lockout: `Auth:MaxFailedLoginAttempts` (5) wrong passwords lock the account for `Auth:LoginLockoutDuration` (15 min).
  The password is not checked during the lockout, so guessing cannot continue; a successful login or a password reset clears the counter.
  A wrong current password on `/password/change` counts against the same limit (a stolen access token cannot guess the password).
- Sign out everywhere takes effect at once: a password change or reset, an administrator lock or role change (FE-20) and
  the reuse of a rotated refresh token revoke every refresh token in the database **and** deny every access token of
  the user issued before that second (`iat` claim checked against the deny-list on each request).
- Refresh rotation is atomic: `RefreshTokens.RevokedAt` is a concurrency token, so two requests presenting the same
  token at the same moment cannot both obtain a new session.
- Access tokens: HS256 only (`alg` pinned, `none` refused), issuer/audience/expiry required, 30 s clock skew.
- Every endpoint requires a signed-in user unless it says `[AllowAnonymous]` (authorization fallback policy).
- Reset/resend OTP emails are sent in the background so the response time does not reveal whether an email exists (BR-06).
- `/password/forgot` and `/otp/send` answer `202 { retryAfterSeconds }`: 0 after a request, otherwise the seconds left
  in the 60 s cooldown (nothing is sent, a code sent before stays valid). The cooldown is kept per email address before
  the account is looked up, so an unknown email gets exactly the same answers as a registered one (BR-06); the web
  starts its "resend" countdown from this value.
- After a password reset or change the account's email receives a confirmation notice (UC-04 / UC-05 postcondition),
  telling the owner of the mailbox to recover the account if they did not make the change. It is sent in the background
  after the change is saved: a mail server failure is logged and never fails or delays the change.

- BR-01 unique email (case-insensitive; a sign-up that was never verified can be repeated and replaces the old details) · BR-02 OTP valid 5 minutes, single use, 5 wrong attempts invalidate it
- BR-03 password ≥ 8 characters with letters and numbers · BR-06 recovery never reveals whether an email exists
- Passwords: PBKDF2-HMAC-SHA512 (210 000 iterations). OTPs and refresh tokens are stored as SHA-256 hashes only.
- Web self-registration creates `OWNER`; the API also accepts `RESIDENT` and `PROVIDER`. Technicians are added by
  owners and administrators are provisioned.

## Coverage of Report 3 (FE-01)

| Report 3 item | Status | Where |
|---|---|---|
| UC-01 Register (Unverified account, 6-digit OTP 5 min, email failure reported as `otpSent=false`) | Done | `Register/`, admin-web Register screen |
| UC-02 Login (lockout, unverified → Verify Email, audit, role home) | Done | `Login/`, Login screen redirects on `EMAIL_NOT_VERIFIED` |
| UC-03 Logout (session and access token invalidated) | Done | `Logout/`, logout confirmation dialog (DLG-03) |
| UC-04 Recover password (generic answer, OTP verify, new password, confirmation notice) | Done | `ForgotPassword/`, `VerifyResetOtp/`, `ResetPassword/` |
| UC-05 Change password (current password check, policy, confirmation notice) | Done | `ChangePassword/` |
| UC-06 Verify email (OTP unused and unexpired, resend) | Done | `VerifyEmail/`, `SendOtp/` |
| SCR-01 … SCR-08 (welcome, register, verify, login, forgot, reset, change password, role home) | Done | admin-web `/`, `/register`, `/verify-email`, `/login`, `/forgot-password`, `/reset-password`, `/account/password`, `/dashboard` |
| Non-screen: password hashing, session expiry policy | Done | `Infrastructure/Security` (PBKDF2, JWT 30 min, refresh 7 days, deny-list) |

Tests: `Server/tests/SmartLiving.Tests/Auth` (unit + integration), Report 5 AUTH-001 … AUTH-051.

## Using other features' endpoints

Protect a controller with `[Authorize]` (or `[Authorize(Roles = "OWNER,ADMIN")]`). Claims in the access token:
`sub` (user id), `email`, `name`, `role`, `jti`. Read the user id with `User.FindFirst("sub")`.

## Local development

- Demo accounts (DEMO ONLY; password in Report 6 (Software User Guides), section 2.3.7), seeded by `DB/seeds/V1_Demo_Accounts.sql`: `demo@smartliving.local`
  (OWNER), `resident@…`, `technician@…`, `provider@…`, `admin@smartliving.local`, plus `unverified@…` and `locked@…`
  for the EMAIL_NOT_VERIFIED / ACCOUNT_LOCKED paths. Full list in [DB/README.md](../../DB/README.md).
- Development sends real mail (`Email:Provider = Smtp`) through the team account `smartlivingnoreply@gmail.com`
  (a send-only Gmail account; its app password is in `appsettings.Development.json` of this private repository):
  verification and password reset OTPs, the password changed notice and technician invitations. Register with an
  address you can read. To work offline, set the environment variable `Email__Provider=Log`: OTP codes and invitation
  links are then written to the API console as `[DEV EMAIL] …`.
- Development uses an in-memory token deny-list; Docker Compose sets `ConnectionStrings__Redis` to use Redis.
  Production must use Redis (shared by every API instance); if it is unreachable the check fails open and a revoked
  access token lives until it expires (refresh tokens are always revoked in the database).
- Outside Development the API refuses to start unless `Jwt:Key` is a secret of at least 32 bytes, `Gateway:SharedSecret`
  is a non-default secret of at least 32 bytes with `Gateway:RequireGateway=true`, and `Email:Provider` is `Smtp`.
  The gateway also refuses the default secret outside Development.
- Production SMTP credentials are never committed: the host sets `Email__Provider=Smtp`, `Email__SmtpUsername` and
  `Email__SmtpPassword` as environment variables (or a secret store). If the repository is ever made public, revoke the
  development app password first.
- Schema: `DB/migrations/V1_Authentication.sql` (Roles, Users, AuthOtps, RefreshTokens) is applied automatically when
  the API starts. A local database created by the old `EnsureCreated` start-up must be dropped once.
- Tests: `dotnet test Server/SmartLiving.sln` (auth tests in `tests/SmartLiving.Tests/Auth`).
