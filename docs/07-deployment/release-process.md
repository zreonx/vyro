# Release Process

1. All backend unit, architecture, and integration tests pass (`dotnet test --configuration Release`).
2. All Android unit tests and release builds pass (`assembleRelease` / `bundleRelease`).
3. Apply EF Core migrations safely (backward-compatible expand-and-contract pattern) prior to rolling API deployment.
4. Verify `/api/v1/health/live`, `/api/v1/health/ready`, and OpenAPI contract post-deploy.
5. Sign Android App Bundle (`.aab`) with release keystore stored securely outside version control; roll out via staged Play Store tracks.
6. Record notable changes in `docs/08-changelog/changelog.md`.
