# ADR-004: JWT Access Tokens, Rotating Refresh Tokens & Android Keystore

- **Status:** Accepted
- **Date:** 2026-12-28

## Context
Mobile sessions must remain smooth across short network drops while protecting against credential theft, token replay, and insecure local storage.

## Decision
- Password hashing: PBKDF2-HMAC-SHA512 (310,000 iterations, 16-byte random salt, constant-time comparison).
- Access tokens: short-lived HMAC-SHA256 signed JWTs (15 min default).
- Refresh tokens: cryptographically random 64-byte opaque tokens, stored server-side solely as SHA-256 hashes, organized by `FamilyId` for rotation and reuse detection.
- Android storage: encrypt tokens at rest using AES-256-GCM keys held in `AndroidKeyStore` (`KeystoreSecureTokenStore`).
- Transport: HTTPS enforced in release builds; `usesCleartextTraffic="true"` restricted strictly to `src/debug/AndroidManifest.xml`.

## Consequences
- Stolen refresh tokens cannot persist silently once rotated.
- No deprecated `EncryptedSharedPreferences` dependency required.
