# Authorization Model

- Every protected endpoint enforces server-side policies (`RequireAuthenticatedUser` or resource-specific policies). Hiding UI controls is never treated as authorization.
- **Channel ownership:** Only owners/authorized members of a channel may edit channel settings, initiate uploads, or modify video metadata.
- **Video visibility states:**
  - `Public`: Discoverable in feeds/search and playable by all users.
  - `Unlisted`: Excluded from feeds/search; playable by anyone with the direct ID/link.
  - `Private`: Playable only by channel owner and authorized members.
  - `Restricted` / `Removed`: Blocked from public playback; accessible only to moderators/owners per policy.
- **Moderation roles (Phase 8):** Dedicated role claims with full audit logging in moderation tables.
