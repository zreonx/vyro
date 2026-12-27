# Testing Strategy

## Test Pyramid

### Backend (`vyro-backend/tests/`)
- **`Vyro.UnitTests`**: Pure domain logic, `Result<T>`, `PagedResponse<T>`, `Pbkdf2PasswordHasher`, `JwtTokenService`.
- **`Vyro.ArchitectureTests`**: `NetArchTest.Rules` verifying domain purity and strict cross-module isolation.
- **`Vyro.IntegrationTests`**: `WebApplicationFactory<Program>` verifying HTTP routing, OpenAPI generation, `X-Correlation-Id` echo, health endpoints, and `401 Unauthorized` enforcement on protected routes.

### Android (`vyro-android/`)
- Unit tests in `:core:common` (`AppResultTest`), `:feature:home` (`HomeViewModelTest`), `:feature:settings` (`SettingsViewModelTest`) using JUnit 4, MockK/fakes, and `kotlinx-coroutines-test`.
- Compose UI tests, Room DAO tests, navigation tests, and Media3 playback tests added progressively in Phases 2–7.

## Required Edge & Negative Scenarios (Ongoing)
- Interrupted/resumed uploads, invalid video files, expired JWTs, refresh token reuse, unauthorized private video access, offline/network errors, empty/large feeds, playback errors, background playback, process death, duplicate likes/subscriptions.
