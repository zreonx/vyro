package com.vyro.core.model

enum class ThemeMode {
    SYSTEM,
    LIGHT,
    DARK
}

data class BackendHealth(
    val status: String,
    val service: String,
    val version: String,
    val environment: String,
    val adFree: Boolean,
    val timestampUtc: String
)

data class AuthUser(
    val id: String,
    val email: String,
    val username: String,
    val displayName: String,
    val bio: String? = null,
    val role: String = "User",
    val emailVerified: Boolean = false
)

data class AuthSession(
    val user: AuthUser,
    val accessToken: String,
    val refreshToken: String
)

data class UserSessionInfo(
    val id: String,
    val deviceName: String,
    val ipAddress: String?,
    val createdAtUtc: String,
    val lastSeenAtUtc: String,
    val isActive: Boolean
)

data class ChannelDetail(
    val id: String,
    val ownerUserId: String,
    val handle: String,
    val name: String,
    val description: String? = null,
    val avatarUrl: String? = null,
    val bannerUrl: String? = null,
    val subscriberCount: Long = 0,
    val notificationsEnabled: Boolean = true
)

data class VideoCard(
    val id: String,
    val channelId: String,
    val channelHandle: String,
    val channelName: String,
    val channelAvatarUrl: String? = null,
    val title: String,
    val category: String = "General",
    val isShort: Boolean = false,
    val isDownloadable: Boolean = true,
    val durationSeconds: Int? = null,
    val thumbnailUrl: String? = null,
    val streamUrl: String? = null,
    val hlsManifestUrl: String? = null,
    val viewCount: Long = 0,
    val likeCount: Long = 0,
    val commentCount: Long = 0,
    val publishedAtUtc: String? = null
)

data class VideoVariant(
    val resolution: String,
    val bitrateKbps: Int,
    val manifestUrl: String
)

data class VideoDetail(
    val id: String,
    val channelId: String,
    val ownerUserId: String,
    val channelHandle: String,
    val channelName: String,
    val channelAvatarUrl: String? = null,
    val title: String,
    val description: String? = null,
    val category: String = "General",
    val tags: List<String> = emptyList(),
    val visibility: String = "Public",
    val status: String = "Published",
    val isShort: Boolean = false,
    val isDownloadable: Boolean = true,
    val durationSeconds: Int? = null,
    val thumbnailUrl: String? = null,
    val hlsManifestUrl: String? = null,
    val directMediaUrl: String? = null,
    val streamUrl: String? = null,
    val viewCount: Long = 0,
    val likeCount: Long = 0,
    val dislikeCount: Long = 0,
    val commentCount: Long = 0,
    val publishedAtUtc: String? = null,
    val variants: List<VideoVariant> = emptyList()
)

data class CommentItem(
    val id: String,
    val videoId: String,
    val authorUserId: String,
    val authorUsername: String,
    val parentCommentId: String? = null,
    val body: String,
    val likeCount: Long = 0,
    val isEdited: Boolean = false,
    val createdAtUtc: String
)

data class PlaylistSummary(
    val id: String,
    val title: String,
    val description: String? = null,
    val isPrivate: Boolean = true,
    val isSystemWatchLater: Boolean = false,
    val itemCount: Int = 0
)

data class WatchHistoryItem(
    val video: VideoCard,
    val positionSeconds: Int,
    val durationSeconds: Int,
    val lastWatchedAtUtc: String
)

data class NotificationItem(
    val id: String,
    val type: String,
    val title: String,
    val body: String,
    val referenceId: String? = null,
    val isRead: Boolean = false,
    val createdAtUtc: String
)

data class TrendingFeed(
    val rankingRule: String,
    val items: List<VideoCard>
)

data class SearchResults(
    val query: String,
    val videos: List<VideoCard>,
    val channels: List<ChannelDetail>
)

data class UploadSessionInfo(
    val sessionId: String,
    val videoId: String,
    val status: String,
    val chunkSizeBytes: Int,
    val uploadToken: String,
    val uploadedParts: List<Int> = emptyList()
)

data class OfflineVideoItem(
    val videoId: String,
    val title: String,
    val channelName: String,
    val localPath: String,
    val savedAtEpochMs: Long
)

fun formatDuration(seconds: Int?): String {
    if (seconds == null || seconds <= 0) return ""
    val hrs = seconds / 3600
    val mins = (seconds % 3600) / 60
    val secs = seconds % 60
    return if (hrs > 0) "%d:%02d:%02d".format(hrs, mins, secs) else "%d:%02d".format(mins, secs)
}

fun formatCompactCount(count: Long): String = when {
    count >= 1_000_000 -> "%.1fM".format(count / 1_000_000.0).replace(".0M", "M")
    count >= 1_000 -> "%.1fK".format(count / 1_000.0).replace(".0K", "K")
    else -> count.toString()
}
