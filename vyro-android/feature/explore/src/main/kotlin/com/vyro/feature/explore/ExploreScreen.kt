package com.vyro.feature.explore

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
import androidx.compose.material.icons.outlined.Explore
import androidx.compose.material.icons.outlined.Search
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
import com.vyro.core.designsystem.components.VyroEmptyState
import com.vyro.core.designsystem.components.VyroSurfaceCard
import com.vyro.core.designsystem.components.VyroVideoCard
import com.vyro.core.designsystem.theme.VyroThemeTokens
import com.vyro.core.model.VideoCard
import com.vyro.core.network.VyroRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

data class ExploreUiState(
    val rankingRule: String = "",
    val videos: List<VideoCard> = emptyList()
)

@HiltViewModel
class ExploreViewModel @Inject constructor(
    private val repository: VyroRepository
) : ViewModel() {
    private val _uiState = MutableStateFlow(ExploreUiState())
    val uiState: StateFlow<ExploreUiState> = _uiState.asStateFlow()

    fun load() {
        viewModelScope.launch {
            val res = repository.getTrending()
            if (res is AppResult.Success) {
                _uiState.update { it.copy(rankingRule = res.data.rankingRule, videos = res.data.items) }
            }
        }
    }
}

@Composable
fun ExploreRoute(
    onSearchClick: () -> Unit,
    onVideoClick: (String) -> Unit = {},
    modifier: Modifier = Modifier,
    viewModel: ExploreViewModel = hiltViewModel()
) {
    val state by viewModel.uiState.collectAsStateWithLifecycle()
    LaunchedEffect(Unit) { viewModel.load() }
    val spacing = VyroThemeTokens.spacing

    Column(modifier = modifier.fillMaxSize()) {
        Row(
            modifier = Modifier.fillMaxWidth().padding(horizontal = spacing.lg, vertical = spacing.sm),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.SpaceBetween
        ) {
            Text("Explore", style = MaterialTheme.typography.headlineSmall)
            IconButton(onClick = onSearchClick) {
                Icon(Icons.Outlined.Search, contentDescription = "Search")
            }
        }
        HorizontalDivider(color = VyroThemeTokens.colors.border, thickness = 1.dp)

        if (state.videos.isEmpty()) {
            VyroEmptyState(
                icon = Icons.Outlined.Explore,
                title = "No trending videos yet",
                description = "Trending uses transparent engagement-over-time ranking with zero sponsored placements."
            )
        } else {
            LazyColumn(contentPadding = PaddingValues(spacing.lg), verticalArrangement = Arrangement.spacedBy(spacing.lg)) {
                if (state.rankingRule.isNotBlank()) {
                    item {
                        VyroSurfaceCard {
                            Text("Transparent ranking", style = MaterialTheme.typography.labelLarge)
                            Text(state.rankingRule, style = MaterialTheme.typography.labelSmall, color = VyroThemeTokens.colors.textSecondary)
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
