# Database Entity-Relationship Diagram

Logical overview across module schemas (PostgreSQL 17). Phase 1 creates the `identity` initial migration and `channels`/`videos` domain foundations.

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : owns
    USERS ||--o{ USER_SESSIONS : has
    USERS ||--o{ CHANNELS : creates
    USERS ||--o{ SUBSCRIPTIONS : subscribes
    USERS ||--o{ PLAYLISTS : owns
    USERS ||--o{ WATCH_HISTORY : records
    USERS ||--o{ VIDEO_LIKES : reacts
    USERS ||--o{ VIDEO_COMMENTS : writes
    USERS ||--o{ NOTIFICATIONS : receives

    CHANNELS ||--o{ VIDEOS : publishes
    CHANNELS ||--o{ SUBSCRIPTIONS : attracts

    VIDEOS ||--o{ VIDEO_ASSETS : stores
    VIDEOS ||--o{ VIDEO_VARIANTS : transcodes
    VIDEOS ||--o{ VIDEO_THUMBNAILS : displays
    VIDEOS ||--o{ UPLOAD_SESSIONS : uploaded_via
    VIDEOS ||--o{ VIDEO_COMMENTS : has
    VIDEOS ||--o{ VIDEO_LIKES : receives
    VIDEOS ||--o{ PLAYLIST_VIDEOS : included_in
    VIDEOS ||--o{ WATCH_HISTORY : tracked_in
    VIDEOS ||--o{ REPORTS : flagged_by

    UPLOAD_SESSIONS ||--o{ UPLOAD_PARTS : splits
    UPLOAD_SESSIONS ||--o{ VIDEO_PROCESSING_JOBS : triggers
    PLAYLISTS ||--o{ PLAYLIST_VIDEOS : contains
```
