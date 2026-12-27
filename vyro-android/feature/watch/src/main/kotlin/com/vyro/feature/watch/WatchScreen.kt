package com.vyro.feature.watch

import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.outlined.ArrowBack
import androidx.compose.material.icons.outlined.BookmarkBorder
import androidx.compose.material.icons.outlined.Download
import androidx.compose.material.icons.outlined.ErrorOutline
import androidx.compose.material.icons.outlined.Flag
import androidx.compose.material.icons.outlined.ThumbDown
import androidx.compose.material.icons.outlined.ThumbUp
import androidx.compose.material.icons.outlined.WatchLater
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import com.vyro.core.common.AppResult
import com.vyro.core.database.OfflineDownloadDao
import com.vyro.core.database.OfflineDownloadEntity
import com.vyro.core.designsystem.components.VyroAvatarPlaceholder
import com.vyro.core.designsystem.components.VyroCommentRow
import com.vyro.core.designsystem.components.VyroErrorState
import com.vyro.core.designsystem.components.VyroLoadingSkeleton
import com.vyro.core.designsystem.components.VyroPrimaryButton
import com.vyro.core.designsystem.components.VyroSecondaryButton
import com.vyro.core.designsystem.components.VyroVideoCard
import com.vyro.core.designsystem.theme.VyroThemeTokens
import com.vyro.core.model.CommentItem
import com.vyro.core.model.VideoCard
import com.vyro.core.model.VideoDetail
import com.vyro.core.model.formatCompactCount
import com.vyro.core.network.VyroRepository
import com.vyro.core.player.VyroVideoPlayer
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

data class WatchUiState(
    val isLoading: Boolean = true,
    val video: VideoDetail? = null,
    val related: List<VideoCard> = emptyList(),
    val comments: List<CommentItem> = emptyList(),
    val myReaction: String? = null,
    val isSubscribed: Boolean = false,
    val error: String? = null,
    val statusMessage: String? = null,
    val isFullscreen: Boolean = false
)

@HiltViewModel
class WatchViewModel @Inject constructor(
    private val repository: VyroRepository,
    private val offlineDownloadDao: OfflineDownloadDao
) : ViewModel() {
    private val _uiState = MutableStateFlow(WatchUiState())
    val uiState: StateFlow<WatchUiState> = _uiState.asStateFlow()
    private var loadedVideoId: String? = null

    fun load(videoId: String) {
        if (loadedVideoId == videoId && _uiState.value.video != null) return
        loadedVideoId = videoId
        viewModelScope.launch {
            _uiState.update { it.copy(isLoading = true, error = null) }
            when (val res = repository.getVideoDetail(videoId)) {
                is AppResult.Success -> {
                    _uiState.update { it.copy(isLoading = false, video = res.data) }
                    launch { repository.recordView(videoId) }
                    launch {
                        if (repository.isSignedIn.value) {
                            val r = repository.getMyReaction(videoId)
                            if (r is AppResult.Success) _uiState.update { it.copy(myReaction = r.data) }
                        }
                    }
                    launch {
                        val rel = repository.getRelated(videoId)
                        if (rel is AppResult.Success) _uiState.update { it.copy(related = rel.data) }
                    }
                    launch {
                        val cm = repository.getComments(videoId)
                        if (cm is AppResult.Success) _uiState.update { it.copy(comments = cm.data) }
                    }
                }
                is AppResult.Failure -> _uiState.update { it.copy(isLoading = false, error = res.error.message) }
            }
        }
    }

    fun react(value: String) {
        val video = _uiState.value.video ?: return
        viewModelScope.launch {
            val res = if (_uiState.value.myReaction == value) {
                repository.clearReaction(video.id)
            } else {
                repository.setReaction(video.id, value)
            }
            if (res is AppResult.Success) {
                val next = if (_uiState.value.myReaction == value) null else value
                _uiState.update { it.copy(myReaction = next) }
            } else if (res is AppResult.Failure) {
                _uiState.update { it.copy(statusMessage = res.error.message) }
            }
        }
    }

    fun toggleSubscribe() {
        val video = _uiState.value.video ?: return
        viewModelScope.launch {
            val res = if (_uiState.value.isSubscribed) repository.unsubscribe(video.channelId) else repository.subscribe(video.channelId)
            if (res is AppResult.Success) _uiState.update { it.copy(isSubscribed = !it.isSubscribed) }
            else if (res is AppResult.Failure) _uiState.update { it.copy(statusMessage = res.error.message) }
        }
    }

    fun addToWatchLater() {
        val video = _uiState.value.video ?: return
        viewModelScope.launch {
            when (val res = repository.addToWatchLater(video.id)) {
                is AppResult.Success -> _uiState.update { it.copy(statusMessage = "Saved to Watch Later") }
                is AppResult.Failure -> _uiState.update { it.copy(statusMessage = res.error.message) }
            }
        }
    }

    fun saveVideo() {
        val video = _uiState.value.video ?: return
        viewModelScope.launch {
            when (val res = repository.saveVideo(video.id)) {
                is AppResult.Success -> _uiState.update { it.copy(statusMessage = "Saved to Library") }
                is AppResult.Failure -> _uiState.update { it.copy(statusMessage = res.error.message) }
            }
        }
    }

    fun saveOfflineReference() {
        val video = _uiState.value.video ?: return
        if (!video.isDownloadable) {
            _uiState.update { it.copy(statusMessage = "Downloads are disabled by the creator.") }
            return
        }
        viewModelScope.launch {
            offlineDownloadDao.upsert(
                OfflineDownloadEntity(
                    videoId = video.id,
                    title = video.title,
                    channelName = video.channelName,
                    localPath = video.streamUrl.orEmpty(),
                    savedAtEpochMs = System.currentTimeMillis()
                )
            )
            _uiState.update { it.copy(statusMessage = "Added to offline library") }
        }
    }

    fun postComment(body: String) {
        val video = _uiState.value.video ?: return
        if (body.isBlank()) return
        viewModelScope.launch {
            when (val res = repository.postComment(video.id, body.trim())) {
                is AppResult.Success -> _uiState.update { it.copy(comments = listOf(res.data) + it.comments) }
                is AppResult.Failure -> _uiState.update { it.copy(statusMessage = res.error.message) }
            }
        }
    }

    fun likeComment(commentId: String) {
        viewModelScope.launch { repository.toggleCommentLike(commentId) }
    }

    fun reportVideo(reason: String) {
        val video = _uiState.value.video ?: return
        viewModelScope.launch {
            when (val res = repository.reportContent("Video", video.id, reason, null)) {
                is AppResult.Success -> _uiState.update { it.copy(statusMessage = "Report submitted for review") }
                is AppResult.Failure -> _uiState.update { it.copy(statusMessage = res.error.message) }
            }
        }
    }

    fun syncProgress(positionSec: Int, durationSec: Int) {
        val video = _uiState.value.video ?: return
        viewModelScope.launch { repository.syncWatchProgress(video.id, positionSec, durationSec) }
    }

    fun toggleFullscreen() = _uiState.update { it.copy(isFullscreen = !it.isFullscreen) }
}

@Composable
fun WatchRoute(
    videoId: String,
    onBackClick: () -> Unit,
    onChannelClick: (String) -> Unit,
    onVideoClick: (String) -> Unit,
    onPipRequest: () -> Unit,
    viewModel: WatchViewModel = hiltViewModel()
) {
    val state by viewModel.uiState.collectAsStateWithLifecycle()
    LaunchedEffect(videoId) { viewModel.load(videoId) }

    var commentDraft by remember { mutableStateOf("") }
    var showReportDialog by remember { mutableStateOf(false) }
    val spacing = VyroThemeTokens.spacing
    val colors = VyroThemeTokens.colors

    Column(modifier = Modifier.fillMaxSize()) {
        if (!state.isFullscreen) {
            Row(
                modifier = Modifier.fillMaxWidth().padding(horizontal = spacing.sm, vertical = spacing.xs),
                verticalAlignment = Alignment.CenterVertically
            ) {
                IconButton(onClick = onBackClick) {
                    Icon(Icons.AutoMirrored.Outlined.ArrowBack, contentDescription = "Back")
                }
                Text(
                    text = state.video?.channelName ?: "Watch",
                    style = MaterialTheme.typography.titleMedium,
                    modifier = Modifier.weight(1f)
                )
            }
        }

        when {
            state.isLoading -> Column(Modifier.padding(spacing.lg)) { VyroLoadingSkeleton() }
            state.error != null -> VyroErrorState(
                title = "Cannot load video",
                message = state.error!!,
                icon = Icons.Outlined.ErrorOutline,
                onRetry = { viewModel.load(videoId) }
            )
            state.video != null -> {
                val video = state.video!!
                val streamUrl = video.streamUrl
                if (!streamUrl.isNullOrBlank()) {
                    VyroVideoPlayer(
                        mediaUrl = streamUrl,
                        isFullscreen = state.isFullscreen,
                        onFullscreenToggle = viewModel::toggleFullscreen,
                        onPipClick = onPipRequest,
                        onProgressUpdate = viewModel::syncProgress
                    )
                }

                if (!state.isFullscreen) {
                    LazyColumn(
                        modifier = Modifier.fillMaxSize(),
                        contentPadding = PaddingValues(spacing.lg),
                        verticalArrangement = Arrangement.spacedBy(spacing.md)
                    ) {
                        item {
                            Text(video.title, style = MaterialTheme.typography.headlineSmall)
                            Spacer(Modifier.height(4.dp))
                            Text(
                                "${formatCompactCount(video.viewCount)} views · ${video.category} · ${video.visibility}",
                                style = MaterialTheme.typography.labelSmall,
                                color = colors.textSecondary
                            )
                            if (state.statusMessage != null) {
                                Spacer(Modifier.height(6.dp))
                                Text(state.statusMessage!!, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
                            }
                        }

                        item {
                            Row(
                                modifier = Modifier.fillMaxWidth().clickable { onChannelClick(video.channelHandle) },
                                verticalAlignment = Alignment.CenterVertically
                            ) {
                                VyroAvatarPlaceholder(initials = video.channelName, size = 40.dp)
                                Spacer(Modifier.width(spacing.md))
                                Column(Modifier.weight(1f)) {
                                    Text(video.channelName, style = MaterialTheme.typography.titleMedium)
                                    Text("@${video.channelHandle}", style = MaterialTheme.typography.labelSmall, color = colors.textSecondary)
                                }
                                if (state.isSubscribed) {
                                    VyroSecondaryButton(text = "Subscribed", onClick = viewModel::toggleSubscribe)
                                } else {
                                    VyroPrimaryButton(text = "Subscribe", onClick = viewModel::toggleSubscribe)
                                }
                            }
                        }

                        item {
                            Row(
                                modifier = Modifier.fillMaxWidth(),
                                horizontalArrangement = Arrangement.SpaceBetween
                            ) {
                                IconButton(onClick = { viewModel.react("Like") }) {
                                    Icon(Icons.Outlined.ThumbUp, "Like", tint = if (state.myReaction == "Like") MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.onSurface)
                                }
                                IconButton(onClick = { viewModel.react("Dislike") }) {
                                    Icon(Icons.Outlined.ThumbDown, "Dislike", tint = if (state.myReaction == "Dislike") MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.onSurface)
                                }
                                IconButton(onClick = viewModel::addToWatchLater) {
                                    Icon(Icons.Outlined.WatchLater, "Watch Later")
                                }
                                IconButton(onClick = viewModel::saveVideo) {
                                    Icon(Icons.Outlined.BookmarkBorder, "Save")
                                }
                                if (video.isDownloadable) {
                                    IconButton(onClick = viewModel::saveOfflineReference) {
                                        Icon(Icons.Outlined.Download, "Save offline")
                                    }
                                }
                                IconButton(onClick = { showReportDialog = true }) {
                                    Icon(Icons.Outlined.Flag, "Report")
                                }
                            }
                        }

                        if (!video.description.isNullOrBlank()) {
                            item {
                                Text(video.description!!, style = MaterialTheme.typography.bodyMedium, color = colors.textSecondary)
                            }
                        }

                        item {
                            HorizontalDivider(color = colors.border, thickness = 1.dp)
                            Spacer(Modifier.height(spacing.sm))
                            Text("Comments (${state.comments.size})", style = MaterialTheme.typography.titleMedium)
                            Spacer(Modifier.height(spacing.sm))
                            Row(verticalAlignment = Alignment.CenterVertically) {
                                OutlinedTextField(
                                    value = commentDraft,
                                    onValueChange = { commentDraft = it },
                                    placeholder = { Text("Add a comment") },
                                    singleLine = true,
                                    modifier = Modifier.weight(1f)
                                )
                                Spacer(Modifier.width(spacing.sm))
                                VyroPrimaryButton(
                                    text = "Post",
                                    onClick = {
                                        viewModel.postComment(commentDraft)
                                        commentDraft = ""
                                    }
                                )
                            }
                        }

                        items(state.comments, key = { it.id }) { comment ->
                            VyroCommentRow(comment = comment, onLikeClick = { viewModel.likeComment(comment.id) })
                        }

                        if (state.related.isNotEmpty()) {
                            item {
                                HorizontalDivider(color = colors.border, thickness = 1.dp)
                                Spacer(Modifier.height(spacing.sm))
                                Text("Related videos", style = MaterialTheme.typography.titleMedium)
                            }
                            items(state.related, key = { it.id }) { rel ->
                                VyroVideoCard(video = rel, onClick = { onVideoClick(rel.id) })
                            }
                        }
                    }
                }
            }
        }
    }

    if (showReportDialog) {
        AlertDialog(
            onDismissRequest = { showReportDialog = false },
            title = { Text("Report video") },
            text = { Text("Report this video to VYRO moderators for review?") },
            confirmButton = {
                TextButton(onClick = {
                    viewModel.reportVideo("Inappropriate or harmful content")
                    showReportDialog = false
                }) { Text("Submit report") }
            },
            dismissButton = {
                TextButton(onClick = { showReportDialog = false }) { Text("Cancel") }
            }
        )
    }
}
