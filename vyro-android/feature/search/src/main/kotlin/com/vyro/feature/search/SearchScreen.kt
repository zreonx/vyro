package com.vyro.feature.search

import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.outlined.ArrowBack
import androidx.compose.material.icons.outlined.Search
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import com.vyro.core.common.AppResult
import com.vyro.core.designsystem.components.VyroAvatarPlaceholder
import com.vyro.core.designsystem.components.VyroEmptyState
import com.vyro.core.designsystem.components.VyroSurfaceCard
import com.vyro.core.designsystem.components.VyroVideoCard
import com.vyro.core.designsystem.theme.VyroThemeTokens
import com.vyro.core.model.ChannelDetail
import com.vyro.core.model.VideoCard
import com.vyro.core.network.VyroRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

data class SearchUiState(
    val query: String = "",
    val videos: List<VideoCard> = emptyList(),
    val channels: List<ChannelDetail> = emptyList(),
    val searched: Boolean = false
)

@HiltViewModel
class SearchViewModel @Inject constructor(
    private val repository: VyroRepository
) : ViewModel() {
    private val _uiState = MutableStateFlow(SearchUiState())
    val uiState: StateFlow<SearchUiState> = _uiState.asStateFlow()

    fun updateQuery(value: String) {
        _uiState.update { it.copy(query = value) }
    }

    fun executeSearch() {
        val q = _uiState.value.query.trim()
        if (q.isEmpty()) return
        viewModelScope.launch {
            when (val res = repository.search(q)) {
                is AppResult.Success -> _uiState.update {
                    it.copy(videos = res.data.videos, channels = res.data.channels, searched = true)
                }
                is AppResult.Failure -> _uiState.update { it.copy(searched = true) }
            }
        }
    }
}

@Composable
fun SearchRoute(
    onBackClick: () -> Unit,
    onVideoClick: (String) -> Unit = {},
    onChannelClick: (String) -> Unit = {},
    modifier: Modifier = Modifier,
    viewModel: SearchViewModel = hiltViewModel()
) {
    val state by viewModel.uiState.collectAsStateWithLifecycle()
    val spacing = VyroThemeTokens.spacing
    Column(modifier = modifier.fillMaxSize()) {
        Row(
            modifier = Modifier.fillMaxWidth().padding(horizontal = spacing.sm, vertical = spacing.sm),
            verticalAlignment = Alignment.CenterVertically
        ) {
            IconButton(onClick = onBackClick) {
                Icon(Icons.AutoMirrored.Outlined.ArrowBack, contentDescription = "Back")
            }
            OutlinedTextField(
                value = state.query,
                onValueChange = viewModel::updateQuery,
                placeholder = { Text("Search videos and channels") },
                singleLine = true,
                shape = MaterialTheme.shapes.medium,
                modifier = Modifier.weight(1f)
            )
            TextButton(onClick = viewModel::executeSearch) { Text("Go") }
        }
        HorizontalDivider(color = VyroThemeTokens.colors.border, thickness = 1.dp)

        if (state.videos.isEmpty() && state.channels.isEmpty()) {
            VyroEmptyState(
                icon = Icons.Outlined.Search,
                title = if (state.searched) "No matching results" else "Search VYRO",
                description = "Find videos, channels, and creators without promoted ad results."
            )
        } else {
            LazyColumn(contentPadding = PaddingValues(spacing.lg), verticalArrangement = Arrangement.spacedBy(spacing.lg)) {
                items(state.channels, key = { "ch_${it.id}" }) { ch ->
                    VyroSurfaceCard(modifier = Modifier.clickable { onChannelClick(ch.handle) }) {
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            VyroAvatarPlaceholder(ch.name, size = 40.dp)
                            Spacer(Modifier.width(spacing.md))
                            Column {
                                Text(ch.name, style = MaterialTheme.typography.titleMedium)
                                Text("@${ch.handle}", style = MaterialTheme.typography.labelSmall, color = VyroThemeTokens.colors.textSecondary)
                            }
                        }
                    }
                }
                items(state.videos, key = { it.id }) { v ->
                    VyroVideoCard(video = v, onClick = { onVideoClick(v.id) })
                }
            }
        }
    }
}
