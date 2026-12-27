# Product Requirements

## Functional Requirements by Phase

| ID | Requirement | Phase | Status |
|---|---|---|---|
| FR-01 | Ad-free policy across client UI, SDKs, and backend | 0+ | Enforced |
| FR-02 | Light, Dark, and System theme persistence | 1 | Implemented |
| FR-03 | Backend health diagnostics & OpenAPI contract | 1 | Implemented |
| FR-04 | Modular Clean Architecture & local caching foundation | 1 | Implemented |
| FR-05 | Account registration, login, logout, rotating refresh tokens, session revocation | 2 | Planned |
| FR-06 | User profile & channel creation, editing, public profile | 2 | Planned |
| FR-07 | Resumable chunked direct-to-S3 video uploads | 3 | Planned |
| FR-08 | FFmpeg transcoding (360p/480p/720p/1080p, no upscaling), HLS, thumbnails | 3 | Planned |
| FR-09 | Home feed, pagination, category filtering, continue watching | 4 | Planned |
| FR-10 | Media3 HLS playback, adaptive/manual quality, speed, fullscreen, progress sync | 4 | Planned |
| FR-11 | Likes, dislikes, comments, replies, subscriptions, playlists, Watch Later, notifications | 5 | Planned |
| FR-12 | Search (videos, channels, categories), trending (transparent ranking), Shorts | 6 | Planned |
| FR-13 | PiP, background audio, player gestures, offline caching/downloads (rights-checked) | 7 | Planned |
| FR-14 | Moderation, reporting, abuse protection, rate limiting, release hardening | 8 | Planned |

## Non-Functional Requirements

- **Performance:** Fast cold startup, smooth `LazyColumn` scrolling, no full-video buffering in memory, no N+1 DB queries, keyset/cursor pagination on collection endpoints.
- **Security:** HTTPS enforced in release builds, PBKDF2-HMAC-SHA512 password hashing, short-lived JWT access tokens + rotating opaque refresh tokens with reuse detection, Android Keystore AES-GCM token encryption, zero storage credentials in Android client.
- **Reliability:** Idempotent upload part completion, retry/recovery on unstable networks, structured logging with `X-Correlation-Id`.
- **Accessibility:** Minimum 48dp touch targets, >= 4.5:1 text contrast in light and dark themes, content descriptions on interactive icons.
- **Maintainability:** Strict module boundaries validated by architecture tests (`NetArchTest.Rules`), centralized Gradle Version Catalog (`libs.versions.toml`) and NuGet Central Package Management (`Directory.Packages.props`).
