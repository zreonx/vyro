# Database Architecture

- **Engine:** PostgreSQL 17
- **ORM:** Entity Framework Core 10 with Npgsql provider
- **Isolation:** Schema-per-module (`identity`, `channels`, `videos`, etc.)
- **Keys:** UUID primary keys (`Guid`, generated server-side)
- **Timestamps:** UTC `timestamptz` (`DateTimeOffset`), automatically stamped on `Entity.UpdatedAtUtc` inside `ModuleDbContext.SaveChangesAsync`
- **Pagination:** Keyset/cursor pagination (`PagedResponse<T>`) for feeds, comments, search, and histories to keep deep-page queries O(log N)
- **Indexes:** Unique indexes on normalized natural keys (`NormalizedEmail`, `NormalizedUsername`, `NormalizedHandle`, `TokenHash`) and composite indexes on feed sort keys (`(status, visibility, published_at_utc DESC, id DESC)`)
- **Soft Delete:** Applied selectively to user-facing content (videos, comments, channels) while hard-deleting expired tokens and ephemeral sessions via scheduled cleanup jobs.
- **Media Storage Rule:** Never store video binaries, HLS segments, or thumbnails inside PostgreSQL — store object keys and CDN metadata only.
