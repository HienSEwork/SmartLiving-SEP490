# Authentication API (FE-01)

Owner: HienNN · Use cases UC-01 … UC-06 · Base path `/api/v1/auth`

| Method | Path | Auth | Purpose |
|---|---|---|---|
| POST | `/register` | – | UC-01 create account (status `UNVERIFIED`) and email a 6-digit OTP |
| POST | `/email/verify` | – | UC-06 verify email OTP → status `ACTIVE` |
| POST | `/otp/send` | – | resend OTP (`EMAIL_VERIFICATION` or `PASSWORD_RESET`), 60 s cooldown |
| POST | `/login` | – | UC-02 returns access token (30 min) + refresh token (7 days) |
| POST | `/refresh` | – | rotate refresh token; reusing an old one revokes all sessions |
| POST | `/logout` | Bearer | UC-03 revoke refresh token and current access token |
| POST | `/password/forgot` | – | UC-04 email a reset OTP (same answer whether or not the email exists) |
| POST | `/password/verify-otp` | – | UC-04 check the reset OTP before showing the new-password form |
| POST | `/password/reset` | – | UC-04 set new password; ends every session |
| PUT | `/password/change` | Bearer | UC-05 change password; returns a new token pair |
| GET | `/me` | Bearer | current user |

Success body: `{ "success": true, "data": …, "message": … }`.
Error body: `{ "success": false, "code": "MSG07", "message": "Incorrect email or password.", "field": null }`.
Codes follow Report 3 §5.3 (`MSG02` required, `MSG03` invalid, `MSG04` duplicate, `MSG07` bad credentials,
`MSG09` invalid/expired OTP) plus `EMAIL_NOT_VERIFIED`, `ACCOUNT_LOCKED`, `PASSWORD_POLICY`,
`ACCOUNT_TEMPORARILY_LOCKED`, `PASSWORD_MISMATCH`, `INVALID_CURRENT_PASSWORD`, `PASSWORD_UNCHANGED`, `INVALID_REFRESH_TOKEN`.
Auth endpoints are rate-limited per IP (`Auth:RequestsPerMinutePerIp`, default 20) and answer `429` when exceeded.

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

- BR-01 unique email (case-insensitive; a sign-up that was never verified can be repeated and replaces the old details) · BR-02 OTP valid 5 minutes, single use, 5 wrong attempts invalidate it
- BR-03 password ≥ 8 characters with letters and numbers · BR-06 recovery never reveals whether an email exists
- Passwords: PBKDF2-HMAC-SHA512 (210 000 iterations). OTPs and refresh tokens are stored as SHA-256 hashes only.
- Web self-registration creates `OWNER`; the API also accepts `RESIDENT` and `PROVIDER`. Technicians are added by
  owners and administrators are provisioned.

## Using other features' endpoints

Protect a controller with `[Authorize]` (or `[Authorize(Roles = "OWNER,ADMIN")]`). Claims in the access token:
`sub` (user id), `email`, `name`, `role`, `jti`. Read the user id with `User.FindFirst("sub")`.

## Local development

- Demo accounts (DEMO ONLY, password `Demo@123`), seeded by `DB/seeds/V1_Demo_Accounts.sql`: `demo@smartliving.local`
  (OWNER), `resident@…`, `technician@…`, `provider@…`, `admin@smartliving.local`, plus `unverified@…` and `locked@…`
  for the EMAIL_NOT_VERIFIED / ACCOUNT_LOCKED paths. Full list in [DB/README.md](../../DB/README.md).
- `Email:Provider = Log` (Development): OTP codes are written to the API console as `[DEV EMAIL] … OTP for …`.
  Set `Email:Provider = Smtp` and the `Email:Smtp*` settings to send real mail.
- Development uses an in-memory token deny-list; Docker Compose sets `ConnectionStrings__Redis` to use Redis.
- Outside Development the API refuses to start unless `Jwt:Key` is a secret of at least 32 characters.
- Schema: `DB/migrations/V1_Authentication.sql` (Roles, Users, AuthOtps, RefreshTokens) is applied automatically when
  the API starts. A local database created by the old `EnsureCreated` start-up must be dropped once.
- Tests: `dotnet test Server/SmartLiving.sln` (auth tests in `tests/SmartLiving.Tests/Auth`).
