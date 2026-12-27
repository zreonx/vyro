# Glossary

| Term | Definition |
|---|---|
| **Channel** | A creator's publishing identity (`@handle`, display name, avatar, banner, video catalog). |
| **Video** | Core content entity containing metadata, visibility (`Public`, `Unlisted`, `Private`), and lifecycle status (`Uploading`, `Processing`, `Published`, `Restricted`, `Removed`, `Failed`). |
| **VideoAsset** | The original uploaded source file stored privately in object storage. |
| **VideoVariant** | A transcoded rendition (e.g., 360p, 480p, 720p, 1080p) packaged as HLS segments. |
| **HLS** | HTTP Live Streaming — adaptive bitrate protocol using `.m3u8` manifests and `.ts`/`.m4s` segments. |
| **UploadSession** | Server-authorized, time-bounded session enabling resumable multipart direct uploads to S3-compatible storage. |
| **Short** | Vertical short-form video displayed in the full-screen swipeable Shorts feed. |
| **WatchProgress** | Persisted playback position (in seconds) enabling Continue Watching across sessions. |
| **Refresh Token Family** | Chain of rotated opaque refresh tokens issued from a single login; reuse of a revoked token revokes the entire family. |
| **Modular Monolith** | Single deployable backend host composed of isolated modules with strict schema and project boundaries. |
