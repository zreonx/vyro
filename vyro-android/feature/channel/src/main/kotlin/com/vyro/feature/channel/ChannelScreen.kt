package com.vyro.feature.channel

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
import androidx.compose.material.icons.outlined.ErrorOutline
import androidx.compose.material.icons.outlined.VideoLibrary
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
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
import com.vyro.core.designsystem.components.VyroAvatarPlaceholder
import com.vyro.core.designsystem.components.VyroEmptyState
import com.vyro.core.designsystem.components.VyroErrorState
import com.vyro.core.designsystem.components.VyroLoadingSkeleton
import com.vyro.core.designsystem.components.VyroPrimaryButton
import com.vyro.core.designsystem.components.VyroSecondaryButton
import com.vyro.core.designsystem.components.VyroVideoCard
import com.vyro.core.designsystem.theme.VyroThemeTokens
import com.vyro.core.model.ChannelDetail
import com.vyro.core.model.VideoCard
import com.vyro.core.model.formatCompactCount
import com.vyro.core.network.VyroRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

data class ChannelUiState(
    val isLoading: Boolean = true,
    val channel: ChannelDetail? = null,
    val videos: List<VideoCard> = emptyList(),
    val isSubscribed: Boolean = false,
    val error: String? = null
)

@HiltViewModel
class ChannelViewModel @Inject constructor(
    private val repository: VyroRepository
) : ViewModel() {
    private val _uiState = MutableStateFlow(ChannelUiState())
    val uiState: StateFlow<ChannelUiState> = _uiState.asStateFlow()

    fun load(handle: String) {
        viewModelScope.launch {
            _uiState.update { it.copy(isLoading = true, error = null) }
            when (val res = repository.getChannel(handle)) {
                is AppResult.Success -> {
                    _uiState.update { it.copy(isLoading = false, channel = res.data) }
                    val vRes = repository.getChannelVideos(res.data.id)
                    if (vRes is AppResult.Success) _uiState.update { it.copy(videos = vRes.data) }
                }
                is AppResult.Failure -> _uiState.update { it.copy(isLoading = false, error = res.error.message) }
            }
        }
    }

    fun toggleSubscribe() {
        val ch = _uiState.value.channel ?: return
        viewModelScope.launch {
            val res = if (_uiState.value.isSubscribed) repository.unsubscribe(ch.id) else repository.subscribe(ch.id)
            if (res is AppResult.Success) _uiState.update { it.copy(isSubscribed = !it.isSubscribed) }
        }
    }

    fun createChannel(handle: String, name: String, description: String?, onDone: (String) -> Unit) {
        viewModelScope.launch {
            _uiState.update { it.copy(isLoading = true, error = null) }
            when (val res = repository.createChannel(handle, name, description)) {
                is AppResult.Success -> onDone(res.data.handle)
                is AppResult.Failure -> _uiState.update { it.copy(isLoading = false, error = res.error.message) }
            }
        }
    }
}

@Composable
fun ChannelRoute(
    handle: String,
    onBackClick: () -> Unit,
    onVideoClick: (String) -> Unit,
    viewModel: ChannelViewModel = hiltViewModel()
) {
    val state by viewModel.uiState.collectAsStateWithLifecycle()
    LaunchedEffect(handle) { viewModel.load(handle) }
    val spacing = VyroThemeTokens.spacing
    val colors = VyroThemeTokens.colors

    Column(modifier = Modifier.fillMaxSize()) {
        Row(
            modifier = Modifier.fillMaxWidth().padding(horizontal = spacing.sm, vertical = spacing.xs),
            verticalAlignment = Alignment.CenterVertically
        ) {
            IconButton(onClick = onBackClick) {
                Icon(Icons.AutoMirrored.Outlined.ArrowBack, contentDescription = "Back")
            }
            Text(state.channel?.name ?: "@$handle", style = MaterialTheme.typography.headlineSmall)
        }
        HorizontalDivider(color = colors.border, thickness = 1.dp)

        when {
            state.isLoading -> Column(Modifier.padding(spacing.lg)) { VyroLoadingSkeleton() }
            state.error != null -> VyroErrorState(
                title = "Channel unavailable",
                message = state.error!!,
                icon = Icons.Outlined.ErrorOutline,
                onRetry = { viewModel.load(handle) }
            )
            state.channel != null -> {
                val ch = state.channel!!
                LazyColumn(
                    modifier = Modifier.fillMaxSize(),
                    contentPadding = PaddingValues(spacing.lg),
                    verticalArrangement = Arrangement.spacedBy(spacing.lg)
                ) {
                    item {
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            VyroAvatarPlaceholder(initials = ch.name, size = 56.dp)
                            Spacer(Modifier.width(spacing.lg))
                            Column(Modifier.weight(1f)) {
                                Text(ch.name, style = MaterialTheme.typography.headlineSmall)
                                Text(
                                    "@${ch.handle} · ${formatCompactCount(ch.subscriberCount)} subscribers",
                                    style = MaterialTheme.typography.labelSmall,
                                    color = colors.textSecondary
                                )
                            }
                        }
                        if (!ch.description.isNullOrBlank()) {
                            Spacer(Modifier.height(spacing.md))
                            Text(ch.description!!, style = MaterialTheme.typography.bodyMedium, color = colors.textSecondary)
                        }
                        Spacer(Modifier.height(spacing.md))
                        if (state.isSubscribed) {
                            VyroSecondaryButton("Subscribed", viewModel::toggleSubscribe)
                        } else {
                            VyroPrimaryButton("Subscribe", viewModel::toggleSubscribe)
                        }
                    }

                    if (state.videos.isEmpty()) {
                        item {
                            VyroEmptyState(
                                icon = Icons.Outlined.VideoLibrary,
                                title = "No published videos",
                                description = "Videos uploaded to this channel will appear here."
                            )
                        }
                    } else {
                        items(state.videos, key = { it.id }) { video ->
                            VyroVideoCard(video = video, onClick = { onVideoClick(video.id) })
                        }
                    }
                }
            }
        }
    }
}

@Composable
fun CreateChannelRoute(
    onBackClick: () -> Unit,
    onCreated: (String) -> Unit,
    viewModel: ChannelViewModel = hiltViewModel()
) {
    var handle by remember { mutableStateOf("") }
    var name by remember { mutableStateOf("") }
    var description by remember { mutableStateOf("") }
    val state by viewModel.uiState.collectAsStateWithLifecycle()
    val spacing = VyroThemeTokens.spacing

    Column(modifier = Modifier.fillMaxSize()) {
        Row(
            modifier = Modifier.fillMaxWidth().padding(horizontal = spacing.sm, vertical = spacing.xs),
            verticalAlignment = Alignment.CenterVertically
        ) {
            IconButton(onClick = onBackClick) {
                Icon(Icons.AutoMirrored.Outlined.ArrowBack, contentDescription = "Back")
            }
            Text("Create channel", style = MaterialTheme.typography.headlineSmall)
        }
        HorizontalDivider(color = VyroThemeTokens.colors.border, thickness = 1.dp)

        Column(
            modifier = Modifier.padding(spacing.xl),
            verticalArrangement = Arrangement.spacedBy(spacing.md)
        ) {
            OutlinedTextField(handle, { handle = it }, label = { Text("Handle (e.g. studio-vyro)") }, singleLine = true, modifier = Modifier.fillMaxWidth())
            OutlinedTextField(name, { name = it }, label = { Text("Channel name") }, singleLine = true, modifier = Modifier.fillMaxWidth())
            OutlinedTextField(description, { description = it }, label = { Text("Description") }, modifier = Modifier.fillMaxWidth())
            if (state.error != null) {
                Text(state.error!!, color = MaterialTheme.colorScheme.error, style = MaterialTheme.typography.bodyMedium)
            }
            VyroPrimaryButton(
                text = "Create channel",
                onClick = { viewModel.createChannel(handle, name, description.ifBlank { null }, onCreated) },
                modifier = Modifier.fillMaxWidth()
            )
        }
    }
}
