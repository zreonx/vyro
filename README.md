# VYRO

**Independent, ad-free, native Android video-sharing and streaming platform.**

VYRO owns its backend API, database, upload pipeline, and streaming infrastructure. It is not a YouTube wrapper, downloader, or ad-supported platform.

## Core Principles

- **Zero Ads:** No video ads, banners, interstitials, ad SDKs, or third-party ad trackers.
- **Native & Lightweight:** Kotlin + Jetpack Compose + Material 3 + Media3 on Android; ASP.NET Core 10 modular monolith on the backend.
- **Creator & Viewer First:** Clean discovery, resilient direct-to-storage uploads, adaptive HLS playback, and strong server-side security.

## Repository Layout

```text
vyro/
├── assets/brand/        # Reference icon PNG, full squircle SVG, and logo mark SVG
├── docs/                # Phase 0 architecture, ADRs, design system, security, API, DB
├── infra/               # Local Docker Compose (PostgreSQL 17, Redis 7, MinIO S3)
├── vyro-backend/        # .NET 10 modular monolith (Vyro.sln)
├── vyro-android/        # Native Kotlin/Compose Clean Architecture Android app
└── prompt.md            # Master engineering specification
```

## Quick Start

### 1. Local Infrastructure
```powershell
docker compose -f infra/docker-compose.yml up -d
```

### 2. Backend (.NET 10)
```powershell
dotnet build vyro-backend/Vyro.sln --configuration Release
dotnet test vyro-backend/Vyro.sln --configuration Release
dotnet run --project vyro-backend/src/Vyro.Api
```
Default local URL: `http://localhost:5080` (`GET /api/v1/health`, `GET /openapi/v1.json`).

### 3. Android (Kotlin / Jetpack Compose)
```powershell
$env:JAVA_HOME = "C:\Program Files\Java\jdk-19"
$env:ANDROID_HOME = "$env:LOCALAPPDATA\Android\Sdk"
cd vyro-android
.\gradlew.bat :app:assembleDebug testDebugUnitTest
```
Emulator debug builds connect to `http://10.0.2.2:5080/` (cleartext HTTP enabled **only** in `debug` builds).

## Documentation

- [Product Vision](docs/00-overview/product-vision.md) & [Requirements](docs/00-overview/product-requirements.md)
- [System Architecture](docs/01-architecture/system-architecture.md)
- [Android Architecture](docs/01-architecture/android-architecture.md)
- [Backend Architecture](docs/01-architecture/backend-architecture.md)
- [Video Infrastructure](docs/01-architecture/video-infrastructure.md)
- [Design System](docs/02-design/design-system.md) & [Icon ADR](docs/01-architecture/architecture-decisions/ADR-006-visual-identity-and-icon-design.md)
- [Security & Threat Model](docs/03-security/threat-model.md)
- [API Conventions](docs/04-api/conventions.md) & [Endpoint Reference](docs/04-api/endpoint-reference.md)
- [Database ERD](docs/05-database/erd.md) & [Schema Reference](docs/05-database/schema-reference.md)
- [Development Roadmap](docs/06-development/development-roadmap.md) & [Risk Register](docs/06-development/risk-register.md)
- [Changelog](docs/08-changelog/changelog.md)

## Current Status

**All Phases 0–8 are implemented** across the `.NET 10` modular monolith (`Identity`, `Channels`, `Videos`, `Uploads`, `Engagement`, `Moderation`) and the native Android app (13 feature modules + Media3 HLS player + WorkManager chunked uploads + Room offline cache + Android Keystore security + Debug & Release R8 builds).
