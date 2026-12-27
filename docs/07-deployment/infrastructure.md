# Production Infrastructure Overview

- **API Compute:** Containerized ASP.NET Core 10 (`Vyro.Api`) behind TLS-terminating reverse proxy / load balancer.
- **Database:** Managed PostgreSQL 17 with automated backups and point-in-time recovery.
- **Cache:** Managed Redis 7 for hot metadata caching and distributed rate limiting.
- **Object Storage:** S3-compatible buckets (`vyro-uploads` private, `vyro-media` CDN-origin).
- **Transcoding Workers:** Isolated container workers running FFmpeg with CPU/memory limits and non-root execution.
- **CDN:** Edge caching for HLS segments (immutable cache headers) and short TTL for live/updated playlists.
- **Observability:** Structured JSON logs shipped to centralized log sink, health probes (`/api/v1/health/live`, `/api/v1/health/ready`), zero PII.
