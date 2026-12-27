# Changelog

## [1.0.0] - 2026-12-28 — Complete Phases 0–8 Implementation

### Added
- **Backend (`.NET 10` modular monolith):**
  - `Identity`: register, login, refresh token rotation with reuse-detection family revocation, logout, password reset, email verification, user profile, session listing/revocation.
  - `Channels`: create, public handle/ID lookup, owner channel list, owner-only update.
  - `Uploads`: resumable chunked uploads, scoped HMAC upload tokens, video container header validation, `FfmpegVideoTranscoder` (360p/480p/720p/1080p non-upscaled HLS + thumbnail + direct stream fallback), `VideoProcessingWorker`.
  - `Videos`: cursor-paginated feed, strict visibility enforcement, edit/soft-delete, view counting, related videos, Home, transparent Trending ranking formula, Shorts, Categories, Search & Suggestions.
  - `Engagement`: idempotent likes/dislikes, comments/replies/likes, subscriptions & feed, playlists & Watch Later, watch history & Continue Watching, saved videos, notifications.
  - `Moderation`: content reports, moderator-only review/action endpoints, immutable audit log.
  - Range-enabled `/media/{*relativePath}` streaming endpoint backed by `LocalMediaStorage`.
- **Android (`Kotlin` / `Jetpack Compose` / `Media3` / `Hilt`):**
  - Core modules: `:core:model`, `:core:common`, `:core:navigation`, `:core:designsystem` (brand mark, video cards, offline banner, comment rows), `:core:database` (Room v2), `:core:datastore` (DataStore + Android Keystore AES-256-GCM), `:core:network` (full `VyroApi`, `TokenRefreshAuthenticator`, `ConnectivityObserver`, `VyroRepository`), `:core:player` (Media3 HLS player, gestures, speed, captions, fullscreen, PiP, `VyroPlaybackService`).
  - All 13 feature modules wired in `:app`: `home`, `explore`, `shorts`, `subscriptions`, `library`, `search`, `settings`, `authentication`, `watch`, `channel`, `upload`, `notifications`, `profile`.
  - R8 minified Release build (`app/proguard-rules.pro`), strict HTTPS in release (`usesCleartextTraffic="false"`), zero ad SDKs or trackers.

## [0.1.0] - 2026-12-28 — Phase 0 & Phase 1 Foundation
- Brand & icon assets copied from reference image, local Docker infra, Phase 0 docs/ADRs 001–006, and initial Phase 1 backend/Android foundations.
