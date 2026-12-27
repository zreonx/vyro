# Database Schema Reference

## Schema: `identity` (Phase 1 Initial Migration)

### `identity.users`
| Column | Type | Constraints |
|---|---|---|
| `id` | `uuid` | PK |
| `email` | `varchar(320)` | NOT NULL |
| `normalized_email` | `varchar(320)` | NOT NULL, UNIQUE INDEX |
| `username` | `varchar(50)` | NOT NULL |
| `normalized_username` | `varchar(50)` | NOT NULL, UNIQUE INDEX |
| `password_hash` | `text` | NOT NULL (PBKDF2-HMAC-SHA512 format) |
| `display_name` | `varchar(100)` | NOT NULL |
| `email_verified` | `boolean` | NOT NULL, default `false` |
| `is_suspended` | `boolean` | NOT NULL, default `false` |
| `created_at_utc` | `timestamptz` | NOT NULL |
| `updated_at_utc` | `timestamptz` | NOT NULL |

### `identity.refresh_tokens`
| Column | Type | Constraints |
|---|---|---|
| `id` | `uuid` | PK |
| `user_id` | `uuid` | NOT NULL, FK -> `identity.users(id)` ON DELETE CASCADE |
| `token_hash` | `varchar(128)` | NOT NULL, UNIQUE INDEX (SHA-256 hex) |
| `family_id` | `uuid` | NOT NULL, INDEX |
| `expires_at_utc` | `timestamptz` | NOT NULL |
| `revoked_at_utc` | `timestamptz` | NULL |
| `replaced_by_token_id` | `uuid` | NULL |
| `device_name` | `varchar(120)` | NULL |
| `created_at_utc` | `timestamptz` | NOT NULL |
| `updated_at_utc` | `timestamptz` | NOT NULL |

## Schema: `channels` (Foundation — migration in Phase 2)
- `channels.channels`: `id`, `owner_user_id`, `handle`, `normalized_handle` (UNIQUE), `name`, `description`, `avatar_url`, `banner_url`, timestamps.

## Schema: `videos` (Foundation — migration in Phase 3)
- `videos.videos`: `id`, `channel_id`, `title`, `description`, `visibility` (`Public`, `Unlisted`, `Private`), `status` (`Uploading`, `Processing`, `Published`, `Restricted`, `Removed`, `Failed`), `duration_seconds`, `thumbnail_url`, `hls_manifest_url`, `published_at_utc`, timestamps.

## Planned Schemas (Phases 3–8)
- `uploads` (`upload_sessions`, `upload_parts`, `video_processing_jobs`)
- `engagement` (`video_likes`, `video_comments`, `comment_reactions`)
- `subscriptions`, `playlists`, `history`, `notifications`, `moderation`
