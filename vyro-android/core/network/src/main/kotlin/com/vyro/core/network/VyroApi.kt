package com.vyro.core.network

import okhttp3.RequestBody
import retrofit2.http.Body
import retrofit2.http.DELETE
import retrofit2.http.GET
import retrofit2.http.Header
import retrofit2.http.PATCH
import retrofit2.http.POST
import retrofit2.http.PUT
import retrofit2.http.Path
import retrofit2.http.Query

interface VyroApi {
    // Auth & Users
    @POST("api/v1/auth/register") suspend fun register(@Body body: RegisterBody): AuthResponseDto
    @POST("api/v1/auth/login") suspend fun login(@Body body: LoginBody): AuthResponseDto
    @POST("api/v1/auth/refresh") suspend fun refresh(@Body body: RefreshBody): AuthResponseDto
    @POST("api/v1/auth/logout") suspend fun logout(@Body body: LogoutBody)
    @GET("api/v1/users/me") suspend fun getMe(): UserDto
    @PATCH("api/v1/users/me") suspend fun updateMe(@Body body: UpdateProfileBody): UserDto
    @GET("api/v1/users/me/sessions") suspend fun getSessions(): List<UserSessionDto>
    @DELETE("api/v1/users/me/sessions/{id}") suspend fun revokeSession(@Path("id") id: String)

    // Channels
    @GET("api/v1/channels/me") suspend fun getMyChannels(): List<ChannelDto>
    @POST("api/v1/channels") suspend fun createChannel(@Body body: CreateChannelBody): ChannelDto
    @GET("api/v1/channels/{handle}") suspend fun getChannel(@Path("handle") handle: String): ChannelDto
    @PATCH("api/v1/channels/{id}") suspend fun updateChannel(@Path("id") id: String, @Body body: UpdateChannelBody): ChannelDto

    // Videos & Discovery
    @GET("api/v1/videos") suspend fun listVideos(
        @Query("category") category: String? = null,
        @Query("channelId") channelId: String? = null,
        @Query("isShort") isShort: Boolean? = null,
        @Query("cursor") cursor: String? = null
    ): PagedVideosDto

    @GET("api/v1/videos/{id}") suspend fun getVideoDetail(@Path("id") id: String): VideoDetailDto
    @DELETE("api/v1/videos/{id}") suspend fun deleteVideo(@Path("id") id: String)
    @POST("api/v1/videos/{id}/views") suspend fun recordView(@Path("id") id: String): ViewCountDto
    @GET("api/v1/videos/{id}/related") suspend fun getRelated(@Path("id") id: String): List<VideoCardDto>

    @GET("api/v1/recommendations/home") suspend fun getHomeFeed(
        @Query("category") category: String? = null,
        @Query("cursor") cursor: String? = null
    ): PagedVideosDto

    @GET("api/v1/recommendations/trending") suspend fun getTrending(@Query("category") category: String? = null): TrendingDto
    @GET("api/v1/recommendations/shorts") suspend fun getShorts(@Query("cursor") cursor: String? = null): PagedVideosDto
    @GET("api/v1/recommendations/categories") suspend fun getCategories(): List<String>

    @GET("api/v1/search") suspend fun search(
        @Query("q") q: String,
        @Query("type") type: String = "all",
        @Query("sort") sort: String = "recent"
    ): SearchDto

    // Uploads
    @POST("api/v1/uploads/sessions") suspend fun initUpload(@Body body: InitUploadBody): UploadSessionDto
    @GET("api/v1/uploads/sessions/{id}") suspend fun getUploadSession(@Path("id") id: String): UploadSessionDto
    @PUT("api/v1/uploads/sessions/{id}/parts/{partNumber}")
    suspend fun uploadPart(
        @Path("id") sessionId: String,
        @Path("partNumber") partNumber: Int,
        @Header("X-Upload-Token") uploadToken: String,
        @Body body: RequestBody
    )
    @POST("api/v1/uploads/sessions/{id}/complete") suspend fun completeUpload(@Path("id") sessionId: String): CompleteUploadResultDto
    @DELETE("api/v1/uploads/sessions/{id}") suspend fun cancelUpload(@Path("id") sessionId: String)

    // Engagement
    @GET("api/v1/reactions/videos/{videoId}/me") suspend fun getMyVideoReaction(@Path("videoId") videoId: String): ReactionMeDto
    @PUT("api/v1/reactions/videos/{videoId}") suspend fun setVideoReaction(@Path("videoId") videoId: String, @Body body: ReactionBody)
    @DELETE("api/v1/reactions/videos/{videoId}") suspend fun clearVideoReaction(@Path("videoId") videoId: String)

    @GET("api/v1/comments") suspend fun getComments(
        @Query("videoId") videoId: String,
        @Query("parentCommentId") parentCommentId: String? = null
    ): List<CommentDto>
    @POST("api/v1/comments") suspend fun createComment(@Body body: CreateCommentBody): CommentDto
    @DELETE("api/v1/comments/{id}") suspend fun deleteComment(@Path("id") id: String)
    @PUT("api/v1/reactions/comments/{id}") suspend fun toggleCommentLike(@Path("id") id: String)

    @GET("api/v1/subscriptions") suspend fun getSubscriptions(): List<ChannelDto>
    @PUT("api/v1/subscriptions/{channelId}") suspend fun subscribe(@Path("channelId") channelId: String)
    @DELETE("api/v1/subscriptions/{channelId}") suspend fun unsubscribe(@Path("channelId") channelId: String)
    @PATCH("api/v1/subscriptions/{channelId}/notifications") suspend fun setSubNotifications(@Path("channelId") channelId: String, @Body body: UpdateSubNotifBody)
    @GET("api/v1/subscriptions/feed") suspend fun getSubscriptionFeed(): List<VideoCardDto>

    @GET("api/v1/playlists") suspend fun getPlaylists(): List<PlaylistSummaryDto>
    @POST("api/v1/playlists") suspend fun createPlaylist(@Body body: CreatePlaylistBody): PlaylistSummaryDto
    @GET("api/v1/playlists/{id}") suspend fun getPlaylistDetail(@Path("id") id: String): PlaylistDetailDto
    @POST("api/v1/playlists/{id}/items") suspend fun addPlaylistItem(@Path("id") id: String, @Body body: AddPlaylistItemBody)
    @POST("api/v1/playlists/watch-later/{videoId}") suspend fun addToWatchLater(@Path("videoId") videoId: String)

    @GET("api/v1/history") suspend fun getHistory(): List<WatchHistoryEntryDto>
    @GET("api/v1/history/continue-watching") suspend fun getContinueWatching(): List<WatchHistoryEntryDto>
    @PUT("api/v1/history/progress/{videoId}") suspend fun updateWatchProgress(@Path("videoId") videoId: String, @Body body: WatchProgressBody)
    @DELETE("api/v1/history/{videoId}") suspend fun removeHistoryItem(@Path("videoId") videoId: String)
    @DELETE("api/v1/history") suspend fun clearHistory()
    @GET("api/v1/history/liked") suspend fun getLikedVideos(): List<VideoCardDto>
    @GET("api/v1/history/saved") suspend fun getSavedVideos(): List<VideoCardDto>
    @PUT("api/v1/history/saved/{videoId}") suspend fun saveVideo(@Path("videoId") videoId: String)
    @DELETE("api/v1/history/saved/{videoId}") suspend fun unsaveVideo(@Path("videoId") videoId: String)

    @GET("api/v1/notifications") suspend fun getNotifications(): List<NotificationDto>
    @POST("api/v1/notifications/{id}/read") suspend fun markNotificationRead(@Path("id") id: String)
    @POST("api/v1/notifications/read-all") suspend fun markAllNotificationsRead()

    // Moderation
    @POST("api/v1/moderation/reports") suspend fun reportContent(@Body body: ReportBody)
}
