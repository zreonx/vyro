# System Architecture

VYRO separates control-plane operations (API, metadata, auth, engagement) from media-plane operations (chunked uploads, transcoding, HLS delivery).

```mermaid
flowchart LR
    Android["VYRO Android App (Kotlin / Compose / Media3)"]
    API["Vyro.Api (.NET 10 Modular Monolith)"]
    PG["PostgreSQL 17 (Schema-per-Module)"]
    Redis["Redis 7 (Cache & Rate Limits)"]
    Uploads["Object Storage: vyro-uploads (Private)"]
    Worker["FFmpeg Processing Worker"]
    Media["Object Storage: vyro-media (HLS + Thumbnails)"]
    CDN["CDN Edge Delivery"]

    Android -- "HTTPS REST /api/v1" --> API
    Android -- "Pre-signed Multipart Upload" --> Uploads
    Android -- "Adaptive HLS Playback" --> CDN
    API --> PG
    API --> Redis
    API -- "Issue Scoped Upload URLs" --> Uploads
    API -- "Enqueue Processing Job" --> Worker
    Worker -- "Read Source" --> Uploads
    Worker -- "Write HLS & Thumbnails" --> Media
    Worker -- "Update Status" --> API
    CDN --> Media
```

## Key Architectural Principles

1. **No video proxying through the API:** Clients upload directly to object storage with short-lived pre-signed credentials and stream HLS directly from CDN/object storage.
2. **Modular monolith first:** One deployable ASP.NET Core 10 host (`Vyro.Api`) containing strictly bounded module assemblies.
3. **Database isolation:** Each backend module owns its own PostgreSQL schema (`identity`, `channels`, `videos`, etc.) and `DbContext`.
4. **Offline-resilient native client:** Android caches metadata via Room and preferences/tokens via DataStore + Android Keystore.
