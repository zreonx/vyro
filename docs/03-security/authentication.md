# Authentication Architecture

- **Password hashing:** `Pbkdf2PasswordHasher` using PBKDF2-HMAC-SHA512, 310,000 iterations, 16-byte random salt, constant-time equality verification (`CryptographicOperations.FixedTimeEquals`).
- **Access tokens:** Signed JWTs (`HS256` dev/single-node; asymmetric `RS256`/`ES256` ready for multi-service scale) with 15-minute lifetime, `sub`, `email`, `name`, `jti`, `iss`, and `aud` claims.
- **Refresh tokens:** 64-byte cryptographically random opaque values. Only their SHA-256 hash is stored in `identity.refresh_tokens`.
- **Rotation & reuse detection (Phase 2):** Each refresh rotates the token within its `FamilyId`. Presenting a previously revoked token invalidates the entire family immediately.
- **Client storage:** `KeystoreSecureTokenStore` encrypts tokens with a hardware-backed (where available) `AndroidKeyStore` AES-256-GCM key before saving to private SharedPreferences.
