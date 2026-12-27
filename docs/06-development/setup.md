# Local Development Setup

## Prerequisites

- **.NET SDK 10.0+** (`dotnet --info`)
- **JDK 19 or 17** (verified environment: `C:\Program Files\Java\jdk-19`)
- **Android SDK** with Platform 35 & Build Tools 35 (`$env:LOCALAPPDATA\Android\Sdk`)
- **Docker Desktop** (for local PostgreSQL 17, Redis 7, and MinIO S3)
- **FFmpeg** (required starting Phase 3 for local transcoding worker tests)

## Environment Variables (PowerShell)

```powershell
$env:JAVA_HOME = "C:\Program Files\Java\jdk-19"
$env:ANDROID_HOME = "$env:LOCALAPPDATA\Android\Sdk"
```

## Starting Local Infrastructure

```powershell
docker compose -f infra/docker-compose.yml up -d
```

Services:
- PostgreSQL: `localhost:5432` (`vyro` / `vyro` / `vyro_dev_password`)
- Redis: `localhost:6379`
- MinIO S3 API: `http://localhost:9000` (Console: `http://localhost:9001`, `vyro_minio` / `vyro_minio_dev_password`)

## Running the Backend

```powershell
dotnet run --project vyro-backend/src/Vyro.Api
```

## Building & Testing Android

```powershell
cd vyro-android
.\gradlew.bat :app:assembleDebug testDebugUnitTest
```
`vyro-android/local.properties` is gitignored and points to the local Android SDK.
