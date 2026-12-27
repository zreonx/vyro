# Android Architecture

VYRO Android is a native **Kotlin + Jetpack Compose + Material 3** application following **Clean Architecture + MVVM** with unidirectional data flow.

## Module Structure

```mermaid
flowchart TD
    App[":app"]
    Nav[":core:navigation"]
    DS[":core:designsystem"]
    Net[":core:network"]
    DB[":core:database"]
    Store[":core:datastore"]
    Common[":core:common"]
    Model[":core:model"]

    FHome[":feature:home"]
    FExplore[":feature:explore"]
    FShorts[":feature:shorts"]
    FSubs[":feature:subscriptions"]
    FLib[":feature:library"]
    FSearch[":feature:search"]
    FSettings[":feature:settings"]

    App --> FHome
    App --> FExplore
    App --> FShorts
    App --> FSubs
    App --> FLib
    App --> FSearch
    App --> FSettings
    App --> Nav
    App --> DS
    App --> Store

    FHome --> DS
    FHome --> Net
    FHome --> Common
    FHome --> Model
    FSettings --> DS
    FSettings --> Net
    FSettings --> Store
    FSettings --> Common
    FSettings --> Model

    Net --> Common
    Net --> Model
    DB --> Common
    Store --> Model
    DS --> Model
```

## Layer Rules

- **`:core:model`**: Pure Kotlin immutable domain models. Zero Android framework dependencies.
- **`:core:common`**: `AppResult<T>`, `AppError`, and Hilt coroutine dispatcher qualifiers.
- **`:core:designsystem`**: Semantic color/typography/spacing/shape tokens, Light/Dark themes, brand vector mark, reusable minimalist Compose components.
- **`:core:network`**: Retrofit + OkHttp + Kotlinx Serialization, `X-Correlation-Id` interceptor, `AuthHeaderInterceptor` hook, `HealthApi` / `HealthRepository`.
- **`:core:database`**: Room database (`VyroDatabase`) for offline metadata caching (`CachedVideoEntity`).
- **`:core:datastore`**: Preferences DataStore (`ThemeMode`) and Android Keystore AES-GCM `SecureTokenStore`.
- **`:core:navigation`**: Type-safe `@Serializable` routes for Navigation Compose.
- **`:feature:*`**: Feature screens with `@HiltViewModel`, immutable `UiState` `StateFlow`, and stateless Compose screens consuming only design-system tokens.
- **`:app`**: `VyroApplication` (`@HiltAndroidApp`), edge-to-edge `MainActivity`, adaptive launcher icons, bottom-bar scaffold, and navigation graph wiring.

## Future Module Placement (Phases 2–7)

- `:domain:*` & `:data:*` repositories/use cases added as domain complexity grows (Auth, Channels, Videos, Comments, Playlists, Subscriptions, History).
- Media3 playback engine added in a dedicated `:core:player` module in Phase 4 (reusable across Watch and Shorts without creating duplicate ExoPlayer instances).
- WorkManager resumable upload worker added in `:feature:upload` / `:data:upload` in Phase 3.
