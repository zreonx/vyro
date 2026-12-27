package com.vyro.core.network

import kotlinx.serialization.Serializable

@Serializable
data class RegisterBody(
    val email: String,
    val username: String,
    val password: String,
    val displayName: String,
    val deviceName: String = "Android"
)

@Serializable
data class LoginBody(
    val emailOrUsername: String,
    val password: String,
    val deviceName: String = "Android"
)

@Serializable
data class RefreshBody(
    val refreshToken: String,
    val deviceName: String = "Android"
)

@Serializable
data class LogoutBody(val refreshToken: String)

@Serializable
data class UpdateProfileBody(val displayName: String? = null, val bio: String? = null)

@Serializable
data class UserDto(
    val id: String,
    val email: String,
    val username: String,
    val displayName: String,
    val bio: String? = null,
    val role: String = "User",
    val emailVerified: Boolean = false,
    val createdAtUtc: String = ""
)

@Serializable
data class AuthResponseDto(
    val user: UserDto,
    val accessToken: String,
    val refreshToken: String
)

@Serializable
data class UserSessionDto(
    val id: String,
    val deviceName: String,
    val ipAddress: String? = null,
    val createdAtUtc: String,
    val lastSeenAtUtc: String,
    val isActive: Boolean
)

@Serializable
data class CreateChannelBody(
    val handle: String,
    val name: String,
    val description: String? = null
)

@Serializable
data class UpdateChannelBody(
    val name: String? = null,
    val description: String? = null
)

@Serializable
data class ChannelDto(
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

@Serializable
data class VideoVariantDto(
    val resolution: String,
    val bitrateKbps: Int,
    val manifestUrl: String
)

@Serializable
data class VideoCardDto(
    val id: String,
    val channelId: String,
    val channelHandle: String = "",
    val channelName: String = "",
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

@Serializable
data class VideoDetailDto(
    val id: String,
    val channelId: String,
    val ownerUserId: String,
    val channelHandle: String = "",
    val channelName: String = "",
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
    val variants: List<VideoVariantDto> = emptyList()
)

@Serializable
data class PagedVideosDto(
    val items: List<VideoCardDto> = emptyList(),
    val nextCursor: String? = null,
    val hasMore: Boolean = false,
    val pageSize: Int = 20
)

@Serializable
data class TrendingDto(
    val rankingRule: String = "",
    val items: List<VideoCardDto> = emptyList()
)

@Serializable
data class SearchDto(
    val query: String = "",
    val videos: List<VideoCardDto> = emptyList(),
    val channels: List<ChannelSummaryDto> = emptyList()
)

@Serializable
data class ChannelSummaryDto(
    val id: String,
    val ownerUserId: String = "",
    val handle: String,
    val name: String,
    val avatarUrl: String? = null,
    val subscriberCount: Long = 0
)

@Serializable
data class ReactionBody(val value: String)

@Serializable
data class ReactionMeDto(val value: String? = null)

@Serializable
data class CreateCommentBody(val videoId: String, val body: String, val parentCommentId: String? = null)

@Serializable
data class CommentDto(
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

@Serializable
data class CreatePlaylistBody(val title: String, val description: String? = null, val isPrivate: Boolean = true)

@Serializable
data class AddPlaylistItemBody(val videoId: String)

@Serializable
data class PlaylistSummaryDto(
    val id: String,
    val title: String,
    val description: String? = null,
    val isPrivate: Boolean = true,
    val isSystemWatchLater: Boolean = false,
    val itemCount: Int = 0
)

@Serializable
data class PlaylistDetailDto(
    val id: String,
    val title: String,
    val description: String? = null,
    val isPrivate: Boolean = true,
    val videos: List<VideoCardDto> = emptyList()
)

@Serializable
data class WatchProgressBody(val positionSeconds: Int, val durationSeconds: Int)

@Serializable
data class WatchHistoryEntryDto(
    val video: VideoCardDto,
    val positionSeconds: Int,
    val durationSeconds: Int,
    val lastWatchedAtUtc: String
)

@Serializable
data class NotificationDto(
    val id: String,
    val type: String,
    val title: String,
    val body: String,
    val referenceId: String? = null,
    val isRead: Boolean = false,
    val createdAtUtc: String
)

@Serializable
data class InitUploadBody(
    val channelId: String,
    val fileName: String,
    val contentType: String,
    val sizeBytes: Long,
    val title: String,
    val description: String? = null,
    val category: String = "General",
    val visibility: String = "Public",
    val isShort: Boolean = false,
    val isDownloadable: Boolean = true
)

@Serializable
data class UploadSessionDto(
    val sessionId: String,
    val videoId: String,
    val status: String,
    val chunkSizeBytes: Int,
    val uploadToken: String,
    val uploadedParts: List<Int> = emptyList(),
    val failureReason: String? = null
)

@Serializable
data class CompleteUploadResultDto(
    val sessionId: String,
    val videoId: String,
    val status: String,
    val failureReason: String? = null
)

@Serializable
data class ReportBody(
    val targetType: String,
    val targetId: String,
    val reason: String,
    val details: String? = null
)

@Serializable
data class ViewCountDto(val viewCount: Long)

@Serializable
data class UpdateSubNotifBody(val enabled: Boolean)
