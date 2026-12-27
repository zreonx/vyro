# Coding Standards

## Shared Principles
- Keep modules, classes, and files cohesive and small. Avoid God classes, God ViewModels, and giant Compose files.
- Prefer explicit dependencies and composition over inheritance or unnecessary generic abstractions.
- Never hardcode secrets, storage credentials, or magic values.
- Never claim a feature or test passed without actually executing it.

## Kotlin / Android
- Strict Kotlin official code style (`kotlin.code.style=official`).
- Zero business logic inside `@Composable` functions — hoist state and dispatch events to `@HiltViewModel`.
- Use immutable UI state data classes exposed via `StateFlow`.
- Collect flows lifecycle-aware (`collectAsStateWithLifecycle()`).
- Consume only `VyroTheme` tokens (`colors`, `spacing`, `typography`, `shapes`); no hardcoded hex colors in features.
- Keep `libs.versions.toml` as the single source of truth for Android dependency versions.

## C# / .NET 10
- Nullable reference types enabled (`<Nullable>enable</Nullable>`), latest analyzers enabled.
- Manage NuGet versions centrally via `Directory.Packages.props`.
- Return `Result` / `Result<T>` for expected domain failures; reserve exceptions for unexpected errors.
- Always validate external input server-side; never expose EF Core entities directly from API endpoints.
- Enforce architectural boundaries with `NetArchTest.Rules`.
