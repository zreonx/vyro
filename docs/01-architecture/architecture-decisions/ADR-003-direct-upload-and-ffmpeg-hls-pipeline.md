# ADR-003: Direct-to-Storage Uploads & FFmpeg HLS Pipeline

- **Status:** Accepted
- **Date:** 2026-12-28

## Context
Proxying multi-gigabyte video uploads through `Vyro.Api` exhausts API memory, bandwidth, and threads. Delivering single progressive MP4 files degrades playback across varying mobile network conditions.

## Decision
Use resumable multipart direct uploads to S3-compatible object storage (`vyro-uploads`, private) authorized by short-lived pre-signed URLs issued by the backend. Process completed uploads asynchronously with FFmpeg workers into adaptive HLS (`360p`, `480p`, `720p`, `1080p`, no upscaling) plus thumbnails written to `vyro-media` and served via CDN.

## Consequences
- API servers remain lightweight and stateless.
- Client never embeds storage credentials and never transcodes video on-device.
