# Navigation Architecture

Type-safe `@Serializable` routes defined in `:core:navigation` using Navigation Compose.

## Primary Bottom Navigation Destinations

1. **Home (`HomeRoute`)** — Top bar with `VyroBrandMark` + `VYRO` wordmark, Search and Settings actions, category filter chips, backend status indicator, and feed.
2. **Explore (`ExploreRoute`)** — Trending, categories, and popular creators (Phase 6).
3. **Shorts (`ShortsRoute`)** — Vertical short-form playback feed (Phase 6).
4. **Subscriptions (`SubscriptionsRoute`)** — Followed channels & latest uploads (Phase 5).
5. **Library (`LibraryRoute`)** — History, playlists, liked videos, Watch Later, Continue Watching (Phase 4–5).

## Secondary Destinations (Hidden Bottom Bar)

- **Search (`SearchRoute`)** — Accessible from Home/Explore top bars.
- **Settings (`SettingsRoute`)** — Theme selector (`System`/`Light`/`Dark`), Ad-Free guarantee, Backend Health diagnostics, app version.
- **Planned (Phases 2–5):** Auth (`SignIn`/`Register`), Watch, Channel, Upload, Notifications, Profile.

## Back-Stack Behavior
- Switching bottom tabs uses `saveState = true`, `restoreState = true`, and `launchSingleTop = true` anchored to `HomeRoute`.
- Edge-to-edge system bar insets handled via `Scaffold` padding and `enableEdgeToEdge()`.
