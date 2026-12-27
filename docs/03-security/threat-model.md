# Threat Model (STRIDE Summary)

| Threat | Area | Mitigation |
|---|---|---|
| **Credential stuffing / brute-force** | `/api/v1/auth/*` | Stricter `auth-strict` rate limiting, PBKDF2-HMAC-SHA512 (310k iterations), uniform error messages |
| **Refresh token theft & replay** | Sessions | Opaque 64-byte tokens stored hashed (SHA-256), `FamilyId` rotation, full-family revocation on reuse |
| **Insecure local token storage** | Android client | AES-256-GCM encryption via `AndroidKeyStore` (`KeystoreSecureTokenStore`) |
| **Cleartext traffic interception** | Android network | HTTPS enforced in release; cleartext allowed solely in `src/debug/AndroidManifest.xml` |
| **Private/unlisted video IDOR** | Videos & Streaming | Server-side ownership & visibility enforcement on every metadata and manifest request |
| **Upload abuse / malicious files** | Uploads | Scoped short-lived pre-signed URLs, size/MIME limits, `ffprobe` container verification, non-root sandboxed FFmpeg workers |
| **Storage credential leakage** | Android APK | Zero S3 credentials shipped to clients; backend signs scoped temporary URLs only |
| **Stack trace / PII leakage** | API errors & logs | Global `IExceptionHandler` returns sanitized RFC 7807 `ProblemDetails` with `correlationId`; no PII in logs |
| **Duplicate engagement requests** | Likes / Subscriptions | Unique DB constraints `(user_id, video_id)` / `(subscriber_id, channel_id)` and idempotent handlers |
