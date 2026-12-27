package com.vyro.feature.home

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.LazyRow
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.AddBox
import androidx.compose.material.icons.outlined.CloudDone
import androidx.compose.material.icons.outlined.CloudOff
import androidx.compose.material.icons.outlined.NotificationsNone
import androidx.compose.material.icons.outlined.PersonOutline
import androidx.compose.material.icons.outlined.PlayCircleOutline
import androidx.compose.material.icons.outlined.Refresh
import androidx.compose.material.icons.outlined.Search
import androidx.compose.material.icons.outlined.Settings
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.vyro.core.designsystem.components.VyroCategoryChip
import com.vyro.core.designsystem.components.VyroEmptyState
import com.vyro.core.designsystem.components.VyroLoadingSkeleton
import com.vyro.core.designsystem.components.VyroOfflineBanner
import com.vyro.core.designsystem.components.VyroSurfaceCard
import com.vyro.core.designsystem.components.VyroVideoCard
import com.vyro.core.designsystem.components.VyroWordmark
import com.vyro.core.designsystem.theme.VyroThemeTokens

@Composable
fun HomeRoute(
    onSearchClick: () -> Unit,
    onSettingsClick: () -> Unit,
    onNotificationsClick: () -> Unit = {},
    onUploadClick: () -> Unit = {},
    onProfileClick: () -> Unit = {},
    onVideoClick: (String) -> Unit = {},
    onChannelClick: (String) -> Unit = {},
    modifier: Modifier = Modifier,
    viewModel: HomeViewModel = hiltViewModel()
) {
    val uiState by viewModel.uiState.collectAsStateWithLifecycle()
    HomeScreen(
        uiState = uiState,
        onCategorySelected = viewModel::selectCategory,
        onRefresh = viewModel::refresh,
        onSearchClick = onSearchClick,
        onSettingsClick = onSettingsClick,
        onNotificationsClick = onNotificationsClick,
        onUploadClick = onUploadClick,
        onProfileClick = onProfileClick,
        onVideoClick = onVideoClick,
        onChannelClick = onChannelClick,
        modifier = modifier
    )
}

@Composable
fun HomeScreen(
    uiState: HomeUiState,
    onCategorySelected: (String) -> Unit,
    onRefresh: () -> Unit,
    onSearchClick: () -> Unit,
    onSettingsClick: () -> Unit,
    onNotificationsClick: () -> Unit = {},
    onUploadClick: () -> Unit = {},
    onProfileClick: () -> Unit = {},
    onVideoClick: (String) -> Unit = {},
    onChannelClick: (String) -> Unit = {},
    modifier: Modifier = Modifier
) {
    val spacing = VyroThemeTokens.spacing

    Column(modifier = modifier.fillMaxSize()) {
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = spacing.md, vertical = spacing.xs),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.SpaceBetween
        ) {
            VyroWordmark(modifier = Modifier.padding(start = spacing.xs))
            Row(verticalAlignment = Alignment.CenterVertically) {
                IconButton(onClick = onUploadClick) {
                    Icon(Icons.Outlined.AddBox, contentDescription = "Upload video")
                }
                IconButton(onClick = onNotificationsClick) {
                    Icon(Icons.Outlined.NotificationsNone, contentDescription = "Notifications")
                }
                IconButton(onClick = onSearchClick) {
                    Icon(Icons.Outlined.Search, contentDescription = "Search")
                }
                IconButton(onClick = onProfileClick) {
                    Icon(Icons.Outlined.PersonOutline, contentDescription = "Account")
                }
                IconButton(onClick = onSettingsClick) {
                    Icon(Icons.Outlined.Settings, contentDescription = "Settings")
                }
            }
        }

        HorizontalDivider(color = VyroThemeTokens.colors.border, thickness = 1.dp)

        LazyColumn(
            modifier = Modifier.fillMaxSize(),
            contentPadding = PaddingValues(vertical = spacing.md),
            verticalArrangement = Arrangement.spacedBy(spacing.lg)
        ) {
            if (!uiState.isOnline) {
                item {
                    Column(Modifier.padding(horizontal = spacing.lg)) {
                        VyroOfflineBanner()
                    }
                }
            }

            item {
                LazyRow(
                    contentPadding = PaddingValues(horizontal = spacing.lg),
                    horizontalArrangement = Arrangement.spacedBy(spacing.sm)
                ) {
                    items(uiState.categories, key = { it }) { category ->
                        VyroCategoryChip(
                            label = category,
                            selected = uiState.selectedCategory == category,
                            onClick = { onCategorySelected(category) }
                        )
                    }
                }
            }

            if (uiState.isRefreshing) {
                item {
                    Column(Modifier.padding(horizontal = spacing.lg)) {
                        VyroLoadingSkeleton()
                    }
                }
            } else if (uiState.videos.isNotEmpty()) {
                items(uiState.videos, key = { it.id }) { video ->
                    Column(Modifier.padding(horizontal = spacing.lg)) {
                        VyroVideoCard(
                            video = video,
                            onClick = { onVideoClick(video.id) },
                            onChannelClick = { onChannelClick(video.channelHandle) }
                        )
                    }
                }
            } else {
                item {
                    Column(Modifier.padding(horizontal = spacing.lg)) {
                        BackendStatusCard(state = uiState.connectionState, onRetry = onRefresh)
                    }
                }
                item {
                    VyroEmptyState(
                        icon = Icons.Outlined.PlayCircleOutline,
                        title = "No videos yet",
                        description = "Your feed is calm and completely ad-free. Upload your first video or refresh to check for new uploads.",
                        actionLabel = "Upload video",
                        onAction = onUploadClick
                    )
                }
            }
        }
    }
}

@Composable
private fun BackendStatusCard(
    state: BackendConnectionState,
    onRetry: () -> Unit
) {
    val colors = VyroThemeTokens.colors
    val spacing = VyroThemeTokens.spacing

    VyroSurfaceCard {
        Row(
            modifier = Modifier.fillMaxWidth(),
            verticalAlignment = Alignment.CenterVertically
        ) {
            when (state) {
                BackendConnectionState.Checking -> {
                    CircularProgressIndicator(
                        modifier = Modifier.size(18.dp),
                        strokeWidth = 2.dp,
                        color = MaterialTheme.colorScheme.primary
                    )
                    Spacer(modifier = Modifier.width(spacing.md))
                    Column(modifier = Modifier.weight(1f)) {
                        Text("Checking API connection", style = MaterialTheme.typography.labelLarge)
                        Text("Probing /api/v1/health", style = MaterialTheme.typography.labelSmall, color = colors.textSecondary)
                    }
                }
                is BackendConnectionState.Connected -> {
                    Icon(Icons.Outlined.CloudDone, null, tint = colors.success, modifier = Modifier.size(20.dp))
                    Spacer(modifier = Modifier.width(spacing.md))
                    Column(modifier = Modifier.weight(1f)) {
                        Text("Backend connected", style = MaterialTheme.typography.labelLarge)
                        Spacer(modifier = Modifier.height(2.dp))
                        Text("${state.health.service} v${state.health.version} · Ad-free verified", style = MaterialTheme.typography.labelSmall, color = colors.textSecondary)
                    }
                }
                is BackendConnectionState.Offline -> {
                    Icon(Icons.Outlined.CloudOff, null, tint = colors.warning, modifier = Modifier.size(20.dp))
                    Spacer(modifier = Modifier.width(spacing.md))
                    Column(modifier = Modifier.weight(1f)) {
                        Text("Backend unreachable", style = MaterialTheme.typography.labelLarge)
                        Text("Start Vyro.Api on port 5080 or retry.", style = MaterialTheme.typography.labelSmall, color = colors.textSecondary)
                    }
                    TextButton(onClick = onRetry) {
                        Icon(Icons.Outlined.Refresh, null, modifier = Modifier.size(16.dp))
                        Spacer(modifier = Modifier.width(4.dp))
                        Text("Retry", style = MaterialTheme.typography.labelLarge)
                    }
                }
            }
        }
    }
}
