package com.vyro.core.network

import com.vyro.core.common.AppError
import com.vyro.core.common.AppResult
import com.vyro.core.common.IoDispatcher
import com.vyro.core.database.CachedVideoDao
import com.vyro.core.database.CachedVideoEntity
import com.vyro.core.database.SearchHistoryDao
import com.vyro.core.database.SearchHistoryEntity
import com.vyro.core.database.WatchProgressDao
import com.vyro.core.database.WatchProgressEntity
import com.vyro.core.datastore.SecureTokenStore
import com.vyro.core.model.AuthUser
import com.vyro.core.model.ChannelDetail
import com.vyro.core.model.CommentItem
import com.vyro.core.model.NotificationItem
import com.vyro.core.model.PlaylistSummary
import com.vyro.core.model.SearchResults
import com.vyro.core.model.TrendingFeed
import com.vyro.core.model.UploadSessionInfo
import com.vyro.core.model.UserSessionInfo
import com.vyro.core.model.VideoCard
import com.vyro.core.model.VideoDetail
import com.vyro.core.model.VideoVariant
import com.vyro.core.model.WatchHistoryItem
import kotlinx.coroutines.CoroutineDispatcher
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.withContext
import kotlinx.serialization.SerializationException
import retrofit2.HttpException
import java.io.IOException
import javax.inject.Inject
import javax.inject.Singleton

@Singleton
class VyroRepository @Inject constructor(
    private val api: VyroApi,
    private val tokenStore: SecureTokenStore,
    private val cachedVideoDao: CachedVideoDao,
    private val watchProgressDao: WatchProgressDao,
    private val searchHistoryDao: SearchHistoryDao,
    @IoDispatcher private val ioDispatcher: CoroutineDispatcher
) {
    private val _isSignedIn = MutableStateFlow(!tokenStore.getAccessToken().isNullOrBlank())
    val isSignedIn: StateFlow<Boolean> = _isSignedIn.asStateFlow()

    val recentSearches: Flow<List<SearchHistoryEntity>> = searchHistoryDao.observeRecent()

    private suspend fun <T> safeCall(block: suspend () -> T): AppResult<T> = withContext(ioDispatcher) {
        try {
            AppResult.Success(block())
        } catch (e: HttpException) {
            val err = when (e.code()) {
                401 -> AppError.Unauthorized("Please sign in to continue.")
                else -> AppError.Http(e.code(), "Request failed (HTTP ${e.code()}).")
            }
            AppResult.Failure(err)
        } catch (e: SerializationException) {
            AppResult.Failure(AppError.Serialization(e.message ?: "Invalid server response."))
        } catch (e: IOException) {
            AppResult.Failure(AppError.Network(e.message ?: "No network connection."))
        } catch (e: Exception) {
            AppResult.Failure(AppError.Unknown(e.message ?: "Unexpected error."))
        }
    }

    // Auth
    suspend fun register(email: String, username: String, password: String, displayName: String): AppResult<AuthUser> =
        safeCall {
            val res = api.register(RegisterBody(email, username, password, displayName))
            tokenStore.saveTokens(res.accessToken, res.refreshToken)
            _isSignedIn.value = true
            res.user.toModel()
        }

    suspend fun login(emailOrUsername: String, password: String): AppResult<AuthUser> =
        safeCall {
            val res = api.login(LoginBody(emailOrUsername, password))
            tokenStore.saveTokens(res.accessToken, res.refreshToken)
            _isSignedIn.value = true
            res.user.toModel()
        }

    suspend fun logout() {
        val refresh = tokenStore.getRefreshToken()
        if (!refresh.isNullOrBlank()) {
            safeCall { api.logout(LogoutBody(refresh)) }
        }
        tokenStore.clearTokens()
        _isSignedIn.value = false
    }

    suspend fun getMe(): AppResult<AuthUser> = safeCall { api.getMe().toModel() }
    suspend fun updateProfile(displayName: String?, bio: String?): AppResult<AuthUser> =
        safeCall { api.updateMe(UpdateProfileBody(displayName, bio)).toModel() }

    suspend fun getSessions(): AppResult<List<UserSessionInfo>> =
        safeCall { api.getSessions().map { UserSessionInfo(it.id, it.deviceName, it.ipAddress, it.createdAtUtc, it.lastSeenAtUtc, it.isActive) } }

    suspend fun revokeSession(id: String): AppResult<Unit> = safeCall { api.revokeSession(id) }

    // Channels
    suspend fun getMyChannels(): AppResult<List<ChannelDetail>> =
        safeCall { api.getMyChannels().map { it.toModel() } }

    suspend fun createChannel(handle: String, name: String, description: String?): AppResult<ChannelDetail> =
        safeCall { api.createChannel(CreateChannelBody(handle, name, description)).toModel() }

    suspend fun getChannel(handle: String): AppResult<ChannelDetail> =
        safeCall { api.getChannel(handle).toModel() }

    suspend fun getChannelVideos(channelId: String): AppResult<List<VideoCard>> =
        safeCall { api.listVideos(channelId = channelId).items.map { it.toModel() } }

    // Videos & Discovery (with Room offline cache fallback)
    suspend fun getHomeFeed(category: String? = null): AppResult<List<VideoCard>> {
        val res = safeCall { api.getHomeFeed(category = category).items.map { it.toModel() } }
        if (res is AppResult.Success) {
            withContext(ioDispatcher) {
                cachedVideoDao.upsertAll(res.data.map { it.toEntity() })
            }
            return res
        }
        val cached = withContext(ioDispatcher) { cachedVideoDao.observeHomeFeed().first() }
        return if (cached.isNotEmpty() && (category == null || category == "All")) {
            AppResult.Success(cached.map { it.toModel() })
        } else res
    }

    suspend fun getTrending(category: String? = null): AppResult<TrendingFeed> =
        safeCall {
            val dto = api.getTrending(category)
            TrendingFeed(dto.rankingRule, dto.items.map { it.toModel() })
        }

    suspend fun getShorts(): AppResult<List<VideoCard>> =
        safeCall { api.getShorts().items.map { it.toModel() } }

    suspend fun getVideoDetail(videoId: String): AppResult<VideoDetail> =
        safeCall { api.getVideoDetail(videoId).toModel() }

    suspend fun recordView(videoId: String) { safeCall { api.recordView(videoId) } }

    suspend fun getRelated(videoId: String): AppResult<List<VideoCard>> =
        safeCall { api.getRelated(videoId).map { it.toModel() } }

    suspend fun search(query: String, sort: String = "recent"): AppResult<SearchResults> {
        if (query.isNotBlank()) {
            withContext(ioDispatcher) {
                searchHistoryDao.upsert(SearchHistoryEntity(query.trim(), System.currentTimeMillis()))
            }
        }
        return safeCall {
            val dto = api.search(query, sort = sort)
            SearchResults(
                query = dto.query,
                videos = dto.videos.map { it.toModel() },
                channels = dto.channels.map {
                    ChannelDetail(it.id, it.ownerUserId, it.handle, it.name, null, resolveMediaUrl(it.avatarUrl), null, it.subscriberCount)
                }
            )
        }
    }

    suspend fun clearSearchHistory() = withContext(ioDispatcher) { searchHistoryDao.clearAll() }

    // Uploads
    suspend fun initUpload(body: InitUploadBody): AppResult<UploadSessionInfo> =
        safeCall {
            val dto = api.initUpload(body)
            UploadSessionInfo(dto.sessionId, dto.videoId, dto.status, dto.chunkSizeBytes, dto.uploadToken, dto.uploadedParts)
        }

    // Engagement
    suspend fun getMyReaction(videoId: String): AppResult<String?> = safeCall { api.getMyVideoReaction(videoId).value }
    suspend fun setReaction(videoId: String, value: String): AppResult<Unit> = safeCall { api.setVideoReaction(videoId, ReactionBody(value)) }
    suspend fun clearReaction(videoId: String): AppResult<Unit> = safeCall { api.clearVideoReaction(videoId) }

    suspend fun getComments(videoId: String): AppResult<List<CommentItem>> =
        safeCall { api.getComments(videoId).map { it.toModel() } }

    suspend fun postComment(videoId: String, body: String, parentId: String? = null): AppResult<CommentItem> =
        safeCall { api.createComment(CreateCommentBody(videoId, body, parentId)).toModel() }

    suspend fun deleteComment(commentId: String): AppResult<Unit> = safeCall { api.deleteComment(commentId) }
    suspend fun toggleCommentLike(commentId: String): AppResult<Unit> = safeCall { api.toggleCommentLike(commentId) }

    suspend fun getSubscriptions(): AppResult<List<ChannelDetail>> =
        safeCall { api.getSubscriptions().map { it.toModel() } }
    suspend fun subscribe(channelId: String): AppResult<Unit> = safeCall { api.subscribe(channelId) }
    suspend fun unsubscribe(channelId: String): AppResult<Unit> = safeCall { api.unsubscribe(channelId) }
    suspend fun getSubscriptionFeed(): AppResult<List<VideoCard>> =
        safeCall { api.getSubscriptionFeed().map { it.toModel() } }

    suspend fun getPlaylists(): AppResult<List<PlaylistSummary>> =
        safeCall { api.getPlaylists().map { PlaylistSummary(it.id, it.title, it.description, it.isPrivate, it.isSystemWatchLater, it.itemCount) } }
    suspend fun createPlaylist(title: String): AppResult<PlaylistSummary> =
        safeCall { api.createPlaylist(CreatePlaylistBody(title)).let { PlaylistSummary(it.id, it.title, it.description, it.isPrivate, it.isSystemWatchLater, it.itemCount) } }
    suspend fun getPlaylistVideos(id: String): AppResult<List<VideoCard>> =
        safeCall { api.getPlaylistDetail(id).videos.map { it.toModel() } }
    suspend fun addToWatchLater(videoId: String): AppResult<Unit> = safeCall { api.addToWatchLater(videoId) }
    suspend fun addToPlaylist(playlistId: String, videoId: String): AppResult<Unit> =
        safeCall { api.addPlaylistItem(playlistId, AddPlaylistItemBody(videoId)) }

    suspend fun getHistory(): AppResult<List<WatchHistoryItem>> =
        safeCall { api.getHistory().map { WatchHistoryItem(it.video.toModel(), it.positionSeconds, it.durationSeconds, it.lastWatchedAtUtc) } }
    suspend fun getContinueWatching(): AppResult<List<WatchHistoryItem>> =
        safeCall { api.getContinueWatching().map { WatchHistoryItem(it.video.toModel(), it.positionSeconds, it.durationSeconds, it.lastWatchedAtUtc) } }
    suspend fun clearHistory(): AppResult<Unit> = safeCall { api.clearHistory() }
    suspend fun getLikedVideos(): AppResult<List<VideoCard>> = safeCall { api.getLikedVideos().map { it.toModel() } }
    suspend fun getSavedVideos(): AppResult<List<VideoCard>> = safeCall { api.getSavedVideos().map { it.toModel() } }
    suspend fun saveVideo(videoId: String): AppResult<Unit> = safeCall { api.saveVideo(videoId) }

    suspend fun syncWatchProgress(videoId: String, positionSeconds: Int, durationSeconds: Int) {
        withContext(ioDispatcher) {
            watchProgressDao.upsert(WatchProgressEntity(videoId, positionSeconds, durationSeconds, System.currentTimeMillis(), true))
        }
        if (isSignedIn.value) {
            val res = safeCall { api.updateWatchProgress(videoId, WatchProgressBody(positionSeconds, durationSeconds)) }
            if (res is AppResult.Success) {
                withContext(ioDispatcher) { watchProgressDao.markSynced(videoId) }
            }
        }
    }

    suspend fun getNotifications(): AppResult<List<NotificationItem>> =
        safeCall { api.getNotifications().map { NotificationItem(it.id, it.type, it.title, it.body, it.referenceId, it.isRead, it.createdAtUtc) } }
    suspend fun markNotificationRead(id: String): AppResult<Unit> = safeCall { api.markNotificationRead(id) }
    suspend fun markAllNotificationsRead(): AppResult<Unit> = safeCall { api.markAllNotificationsRead() }

    suspend fun reportContent(targetType: String, targetId: String, reason: String, details: String?): AppResult<Unit> =
        safeCall { api.reportContent(ReportBody(targetType, targetId, reason, details)) }
}

private fun UserDto.toModel() = AuthUser(id, email, username, displayName, bio, role, emailVerified)
private fun ChannelDto.toModel() = ChannelDetail(id, ownerUserId, handle, name, description, resolveMediaUrl(avatarUrl), resolveMediaUrl(bannerUrl), subscriberCount, notificationsEnabled)
private fun VideoCardDto.toModel() = VideoCard(id, channelId, channelHandle, channelName, resolveMediaUrl(channelAvatarUrl), title, category, isShort, isDownloadable, durationSeconds, resolveMediaUrl(thumbnailUrl), resolveMediaUrl(streamUrl), resolveMediaUrl(hlsManifestUrl), viewCount, likeCount, commentCount, publishedAtUtc)
private fun VideoDetailDto.toModel() = VideoDetail(id, channelId, ownerUserId, channelHandle, channelName, resolveMediaUrl(channelAvatarUrl), title, description, category, tags, visibility, status, isShort, isDownloadable, durationSeconds, resolveMediaUrl(thumbnailUrl), resolveMediaUrl(hlsManifestUrl), resolveMediaUrl(directMediaUrl), resolveMediaUrl(streamUrl), viewCount, likeCount, dislikeCount, commentCount, publishedAtUtc, variants.map { VideoVariant(it.resolution, it.bitrateKbps, resolveMediaUrl(it.manifestUrl) ?: it.manifestUrl) })
private fun CommentDto.toModel() = CommentItem(id, videoId, authorUserId, authorUsername, parentCommentId, body, likeCount, isEdited, createdAtUtc)
private fun VideoCard.toEntity() = CachedVideoEntity(id, title, channelId, channelName, channelHandle, category, isShort, isDownloadable, durationSeconds, thumbnailUrl, streamUrl, viewCount, likeCount, commentCount, publishedAtUtc, System.currentTimeMillis())
private fun CachedVideoEntity.toModel() = VideoCard(id, channelId, channelHandle, channelName, null, title, category, isShort, isDownloadable, durationSeconds, thumbnailUrl, streamUrl, null, viewCount, likeCount, commentCount, publishedAtUtc)
