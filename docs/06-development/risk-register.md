# Risk Register

| Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|
| **Transcoding compute & storage costs** | High | High | Direct-to-S3 uploads, never upscale low-res inputs, enforce upload quotas, lifecycle rules on orphaned uploads |
| **Abusive / unlawful user uploads** | Medium | High | Rate limits, upload verification, reporting & moderation pipeline before public launch (Phase 8) |
| **Video bandwidth costs (ad-free model)** | High | High | Low-egress object storage (e.g., R2) + CDN caching + efficient HLS bitrate ladder |
| **Media3 player memory leaks / Shorts OOM** | Medium | Medium | Single pooled player manager, strict lifecycle release, bounded preload window |
| **Refresh token theft / account takeover** | Low | High | Rotating opaque tokens with SHA-256 storage, family reuse revocation, Keystore encryption |
| **Tooling / dependency drift** | Low | Medium | Centralized `libs.versions.toml` and `Directory.Packages.props`; automated CI build & tests |
