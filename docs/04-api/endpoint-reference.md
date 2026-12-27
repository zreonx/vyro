# API Endpoint Reference

| Group | Base Path | Key Endpoints | Status |
|---|---|---|---|
| System / Health | `/api/v1/health` | `GET /api/v1/health`, `/live`, `/ready` | **Phase 1 Implemented** |
| Auth | `/api/v1/auth` | `GET /status`, `GET /me` (protected probe); `POST /register`, `/login`, `/refresh`, `/logout` | Foundation (Phase 1) / Full (Phase 2) |
| Users | `/api/v1/users` | `GET /me`, `PATCH /me`, `GET /me/sessions`, `DELETE /me/sessions/{id}` | Phase 2 |
| Channels | `/api/v1/channels` | `POST /`, `GET /{handle}`, `PATCH /{id}`, `GET /{id}/videos` | Phase 2–4 |
| Uploads | `/api/v1/uploads` | `POST /sessions`, `GET /sessions/{id}`, `POST /sessions/{id}/complete`, `DELETE /sessions/{id}` | Phase 3 |
| Videos | `/api/v1/videos` | `GET /`, `GET /{id}`, `PATCH /{id}`, `DELETE /{id}`, `GET /{id}/stream` | Phase 3–4 |
| History | `/api/v1/history` | `GET /`, `PUT /progress/{videoId}`, `DELETE /{videoId}` | Phase 4 |
| Reactions | `/api/v1/reactions` | `PUT /videos/{id}`, `DELETE /videos/{id}`, `PUT /comments/{id}` | Phase 5 |
| Comments | `/api/v1/comments` | `GET /`, `POST /`, `PATCH /{id}`, `DELETE /{id}`, `POST /{id}/report` | Phase 5 |
| Subscriptions | `/api/v1/subscriptions` | `GET /`, `PUT /{channelId}`, `DELETE /{channelId}`, `GET /feed` | Phase 5 |
| Playlists | `/api/v1/playlists` | `GET /`, `POST /`, `GET /{id}`, `POST /{id}/items`, `DELETE /{id}/items/{videoId}` | Phase 5 |
| Notifications | `/api/v1/notifications` | `GET /`, `POST /{id}/read`, `PUT /preferences` | Phase 5 |
| Search | `/api/v1/search` | `GET /?q=&type=&sort=&cursor=`, `GET /suggestions` | Phase 6 |
| Recommendations | `/api/v1/recommendations` | `GET /home`, `GET /trending`, `GET /related/{videoId}`, `GET /shorts` | Phase 6 |
