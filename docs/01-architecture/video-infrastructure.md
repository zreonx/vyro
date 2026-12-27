# Video Infrastructure Architecture

Video storage, processing, and streaming are decoupled from `Vyro.Api`.

## Upload & Processing Pipeline (Phase 3)

1. User selects a video on Android; client validates basic size, MIME type, and duration without loading the full file into memory.
2. Android calls `POST /api/v1/uploads/sessions` with file metadata.
3. Backend authorizes ownership, validates limits, creates an `UploadSession` in PostgreSQL, and returns short-lived pre-signed multipart upload URLs for the private `vyro-uploads` bucket.
4. Android uploads chunks directly to S3-compatible storage (MinIO locally, R2/S3 in production) via WorkManager with pause/resume and exponential backoff retries.
5. Android notifies `POST /api/v1/uploads/sessions/{id}/complete`.
6. Backend verifies object existence, byte size, and magic-byte/container integrity, then queues a `VideoProcessingJob`.
7. FFmpeg background worker downloads the source, probes stream metadata (`ffprobe`), and generates:
   - Adaptive HLS ladder (only renditions <= source resolution; never upscale):
     - **360p** (~800 kbps video, 96 kbps AAC)
     - **480p** (~1.4 Mbps video, 128 kbps AAC)
     - **720p** (~2.8 Mbps video, 128 kbps AAC)
     - **1080p** (~5.0 Mbps video, 192 kbps AAC)
   - Master `master.m3u8` + variant playlists and segments (4s target duration).
   - Thumbnail set (e.g., 25%, 50%, 75% frames in WebP/JPEG).
8. Worker uploads outputs to `vyro-media`, validates playlist integrity, and marks the video `Published` (or `Private`/`Unlisted` per creator setting).
9. Android streams HLS via Media3 `ExoPlayer` with automatic adaptive bitrate switching and manual override.

## Security & Reliability

- No S3 credentials are ever shipped inside the Android app.
- Upload URLs expire quickly and are scoped to a single object key and upload ID.
- Failed transcoding jobs capture sanitized error codes and move the video to `Failed` status with creator-facing messaging.
