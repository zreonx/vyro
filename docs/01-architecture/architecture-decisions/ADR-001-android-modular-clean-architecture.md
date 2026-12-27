# ADR-001: Android Modular Clean Architecture

- **Status:** Accepted
- **Date:** 2026-12-28

## Context
VYRO Android is intended for long-term development across 13+ feature areas, Media3 playback, WorkManager uploads, and Room offline caching. A single-module app risks slow builds, tight coupling, and UI components leaking infrastructure details.

## Decision
Use a modular Clean Architecture structure with Gradle Version Catalog (`gradle/libs.versions.toml`), Hilt DI, Kotlin Coroutines/Flow, Jetpack Compose + Material 3, and type-safe Navigation Compose. Keep `:core:model` pure Kotlin. Place each screen in its own `:feature:*` module with a dedicated `@HiltViewModel` and immutable `UiState`.

## Consequences
- Stronger compile-time boundaries and faster incremental builds.
- Slight upfront Gradle setup overhead, justified by maintainability and testability.
