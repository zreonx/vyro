package com.vyro.feature.library

import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.History
import androidx.compose.material.icons.outlined.Settings
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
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
import com.vyro.core.designsystem.components.VyroEmptyState
import com.vyro.core.designsystem.components.VyroSurfaceCard
import com.vyro.core.designsystem.components.VyroVideoCard
import com.vyro.core.designsystem.theme.VyroThemeTokens
import com.vyro.core.model.PlaylistSummary
import com.vyro.core.model.VideoCard
import com.vyro.core.network.VyroRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

data class LibraryUiState(
    val continueWatching: List<VideoCard> = emptyList(),
    val playlists: List<PlaylistSummary> = emptyList(),
    val liked: List<VideoCard> = emptyList(),
    val offlineItems: List<OfflineDownloadEntity> = emptyList()
)

@HiltViewModel
class LibraryViewModel @Inject constructor(
    private val repository: VyroRepository,
    private val offlineDao: OfflineDownloadDao
) : ViewModel() {
    private val _uiState = MutableStateFlow(LibraryUiState())
    val uiState: StateFlow<LibraryUiState> = _uiState.asStateFlow()

    init {
        viewModelScope.launch {
            offlineDao.observeAll().collect { list ->
                _uiState.update { it.copy(offlineItems = list) }
            }
        }
    }

    fun load() {
        if (!repository.isSignedIn.value) return
        viewModelScope.launch {
            val cw = repository.getContinueWatching()
            if (cw is AppResult.Success) _uiState.update { it.copy(continueWatching = cw.data.map { h -> h.video }) }
            val pl = repository.getPlaylists()
            if (pl is AppResult.Success) _uiState.update { it.copy(playlists = pl.data) }
            val lk = repository.getLikedVideos()
            if (lk is AppResult.Success) _uiState.update { it.copy(liked = lk.data) }
        }
    }
}

@Composable
fun LibraryRoute(
    onSettingsClick: () -> Unit,
    onVideoClick: (String) -> Unit = {},
    modifier: Modifier = Modifier,
    viewModel: LibraryViewModel = hiltViewModel()
) {
    val state by viewModel.uiState.collectAsStateWithLifecycle()
    LaunchedEffect(Unit) { viewModel.load() }
    val spacing = VyroThemeTokens.spacing
    val colors = VyroThemeTokens.colors

    Column(modifier = modifier.fillMaxSize()) {
        Row(
            modifier = Modifier.fillMaxWidth().padding(horizontal = spacing.lg, vertical = spacing.sm),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.SpaceBetween
        ) {
            Text("Library", style = MaterialTheme.typography.headlineSmall)
            IconButton(onClick = onSettingsClick) {
                Icon(Icons.Outlined.Settings, contentDescription = "Settings")
            }
        }
        HorizontalDivider(color = colors.border, thickness = 1.dp)

        val isEmpty = state.continueWatching.isEmpty() && state.playlists.isEmpty() && state.liked.isEmpty() && state.offlineItems.isEmpty()
        if (isEmpty) {
            VyroEmptyState(
                icon = Icons.Outlined.History,
                title = "Your library is empty",
                description = "Continue Watching, Watch Later, playlists, liked videos, and offline saves appear here."
            )
        } else {
            LazyColumn(contentPadding = PaddingValues(spacing.lg), verticalArrangement = Arrangement.spacedBy(spacing.lg)) {
                if (state.continueWatching.isNotEmpty()) {
                    item { Text("Continue watching", style = MaterialTheme.typography.titleMedium) }
                    items(state.continueWatching, key = { "cw_${it.id}" }) { v ->
                        VyroVideoCard(video = v, onClick = { onVideoClick(v.id) })
                    }
                }
                if (state.playlists.isNotEmpty()) {
                    item { Text("Playlists", style = MaterialTheme.typography.titleMedium) }
                    items(state.playlists, key = { "pl_${it.id}" }) { p ->
                        VyroSurfaceCard {
                            Text(p.title, style = MaterialTheme.typography.titleMedium)
                            Text("${p.itemCount} videos", style = MaterialTheme.typography.labelSmall, color = colors.textSecondary)
                        }
                    }
                }
                if (state.offlineItems.isNotEmpty()) {
                    item { Text("Offline library", style = MaterialTheme.typography.titleMedium) }
                    items(state.offlineItems, key = { "off_${it.videoId}" }) { o ->
                        VyroSurfaceCard(modifier = Modifier.clickable { onVideoClick(o.videoId) }) {
                            Text(o.title, style = MaterialTheme.typography.titleMedium)
                            Text(o.channelName, style = MaterialTheme.typography.labelSmall, color = colors.textSecondary)
                        }
                    }
                }
                if (state.liked.isNotEmpty()) {
                    item { Text("Liked videos", style = MaterialTheme.typography.titleMedium) }
                    items(state.liked, key = { "lk_${it.id}" }) { v ->
                        VyroVideoCard(video = v, onClick = { onVideoClick(v.id) })
                    }
                }
            }
        }
    }
}
