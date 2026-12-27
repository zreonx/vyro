package com.vyro.feature.shorts

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.pager.VerticalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.VideoLibrary
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import com.vyro.core.common.AppResult
import com.vyro.core.designsystem.components.VyroEmptyState
import com.vyro.core.designsystem.theme.VyroThemeTokens
import com.vyro.core.model.VideoCard
import com.vyro.core.network.VyroRepository
import com.vyro.core.player.VyroVideoPlayer
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import javax.inject.Inject

@HiltViewModel
class ShortsViewModel @Inject constructor(
    private val repository: VyroRepository
) : ViewModel() {
    private val _shorts = MutableStateFlow<List<VideoCard>>(emptyList())
    val shorts: StateFlow<List<VideoCard>> = _shorts.asStateFlow()

    fun load() {
        viewModelScope.launch {
            val res = repository.getShorts()
            if (res is AppResult.Success) _shorts.value = res.data
        }
    }
}

@Composable
fun ShortsRoute(
    modifier: Modifier = Modifier,
    viewModel: ShortsViewModel = hiltViewModel()
) {
    val shorts by viewModel.shorts.collectAsStateWithLifecycle()
    LaunchedEffect(Unit) { viewModel.load() }
    val spacing = VyroThemeTokens.spacing

    if (shorts.isEmpty()) {
        Column(modifier = modifier.fillMaxSize()) {
            Text(
                text = "Shorts",
                style = MaterialTheme.typography.headlineSmall,
                modifier = Modifier.fillMaxWidth().padding(horizontal = spacing.lg, vertical = spacing.md)
            )
            HorizontalDivider(color = VyroThemeTokens.colors.border, thickness = 1.dp)
            VyroEmptyState(
                icon = Icons.Outlined.VideoLibrary,
                title = "No Shorts yet",
                description = "Upload a vertical video marked as Short to watch it in full-screen swipe mode."
            )
        }
    } else {
        val pagerState = rememberPagerState(pageCount = { shorts.size })
        VerticalPager(state = pagerState, modifier = modifier.fillMaxSize().background(Color.Black)) { page ->
            val short = shorts[page]
            Box(modifier = Modifier.fillMaxSize()) {
                if (page == pagerState.currentPage && !short.streamUrl.isNullOrBlank()) {
                    VyroVideoPlayer(mediaUrl = short.streamUrl!!, isFullscreen = true, modifier = Modifier.fillMaxSize())
                }
                Column(
                    modifier = Modifier.align(Alignment.BottomStart).padding(spacing.xl),
                    verticalArrangement = Arrangement.spacedBy(4.dp)
                ) {
                    Text("@${short.channelHandle}", color = Color.White, style = MaterialTheme.typography.labelLarge)
                    Text(short.title, color = Color.White, style = MaterialTheme.typography.titleMedium)
                }
            }
        }
    }
}
