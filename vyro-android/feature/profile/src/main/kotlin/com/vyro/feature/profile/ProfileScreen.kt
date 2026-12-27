package com.vyro.feature.profile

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
import androidx.compose.material.icons.outlined.PersonOutline
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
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
import com.vyro.core.designsystem.components.VyroAvatarPlaceholder
import com.vyro.core.designsystem.components.VyroEmptyState
import com.vyro.core.designsystem.components.VyroPrimaryButton
import com.vyro.core.designsystem.components.VyroSecondaryButton
import com.vyro.core.designsystem.components.VyroSurfaceCard
import com.vyro.core.designsystem.theme.VyroThemeTokens
import com.vyro.core.model.AuthUser
import com.vyro.core.model.ChannelDetail
import com.vyro.core.model.UserSessionInfo
import com.vyro.core.network.VyroRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

data class ProfileUiState(
    val isSignedIn: Boolean = false,
    val user: AuthUser? = null,
    val channels: List<ChannelDetail> = emptyList(),
    val sessions: List<UserSessionInfo> = emptyList()
)

@HiltViewModel
class ProfileViewModel @Inject constructor(
    private val repository: VyroRepository
) : ViewModel() {
    private val _uiState = MutableStateFlow(ProfileUiState())
    val uiState: StateFlow<ProfileUiState> = _uiState.asStateFlow()

    fun load() {
        val signedIn = repository.isSignedIn.value
        _uiState.update { it.copy(isSignedIn = signedIn) }
        if (!signedIn) return
        viewModelScope.launch {
            val me = repository.getMe()
            if (me is AppResult.Success) _uiState.update { it.copy(user = me.data) }
            val ch = repository.getMyChannels()
            if (ch is AppResult.Success) _uiState.update { it.copy(channels = ch.data) }
            val ss = repository.getSessions()
            if (ss is AppResult.Success) _uiState.update { it.copy(sessions = ss.data) }
        }
    }

    fun revokeSession(id: String) {
        viewModelScope.launch {
            repository.revokeSession(id)
            _uiState.update { it.copy(sessions = it.sessions.map { s -> if (s.id == id) s.copy(isActive = false) else s }) }
        }
    }

    fun signOut(onDone: () -> Unit) {
        viewModelScope.launch {
            repository.logout()
            _uiState.value = ProfileUiState(isSignedIn = false)
            onDone()
        }
    }
}

@Composable
fun ProfileRoute(
    onBackClick: () -> Unit,
    onSignInClick: () -> Unit,
    onCreateChannelClick: () -> Unit,
    onUploadClick: () -> Unit,
    onChannelClick: (String) -> Unit,
    viewModel: ProfileViewModel = hiltViewModel()
) {
    val state by viewModel.uiState.collectAsStateWithLifecycle()
    LaunchedEffect(Unit) { viewModel.load() }
    val spacing = VyroThemeTokens.spacing
    val colors = VyroThemeTokens.colors

    Column(modifier = Modifier.fillMaxSize()) {
        Row(
            modifier = Modifier.fillMaxWidth().padding(horizontal = spacing.sm, vertical = spacing.xs),
            verticalAlignment = Alignment.CenterVertically
        ) {
            IconButton(onClick = onBackClick) { Icon(Icons.AutoMirrored.Outlined.ArrowBack, "Back") }
            Text("Account", style = MaterialTheme.typography.headlineSmall)
        }
        HorizontalDivider(color = colors.border, thickness = 1.dp)

        if (!state.isSignedIn) {
            VyroEmptyState(
                icon = Icons.Outlined.PersonOutline,
                title = "Not signed in",
                description = "Sign in to create channels, upload videos, subscribe, and sync watch history.",
                actionLabel = "Sign in",
                onAction = onSignInClick
            )
        } else {
            LazyColumn(contentPadding = PaddingValues(spacing.lg), verticalArrangement = Arrangement.spacedBy(spacing.lg)) {
                item {
                    VyroSurfaceCard {
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            VyroAvatarPlaceholder(state.user?.displayName ?: "VY", size = 48.dp)
                            Spacer(Modifier.width(spacing.md))
                            Column {
                                Text(state.user?.displayName ?: "VYRO User", style = MaterialTheme.typography.titleMedium)
                                Text("@${state.user?.username ?: ""} · ${state.user?.email ?: ""}", style = MaterialTheme.typography.labelSmall, color = colors.textSecondary)
                            }
                        }
                        Spacer(Modifier.height(spacing.md))
                        Row(horizontalArrangement = Arrangement.spacedBy(spacing.sm)) {
                            VyroPrimaryButton("Upload video", onUploadClick)
                            VyroSecondaryButton("New channel", onCreateChannelClick)
                        }
                    }
                }

                if (state.channels.isNotEmpty()) {
                    item { Text("My channels", style = MaterialTheme.typography.titleMedium) }
                    items(state.channels, key = { it.id }) { ch ->
                        VyroSurfaceCard {
                            Row(Modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
                                Column(Modifier.weight(1f)) {
                                    Text(ch.name, style = MaterialTheme.typography.titleMedium)
                                    Text("@${ch.handle}", style = MaterialTheme.typography.labelSmall, color = colors.textSecondary)
                                }
                                TextButton(onClick = { onChannelClick(ch.handle) }) { Text("View") }
                            }
                        }
                    }
                }

                if (state.sessions.isNotEmpty()) {
                    item { Text("Active sessions", style = MaterialTheme.typography.titleMedium) }
                    items(state.sessions, key = { it.id }) { s ->
                        VyroSurfaceCard {
                            Row(Modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
                                Column(Modifier.weight(1f)) {
                                    Text(s.deviceName, style = MaterialTheme.typography.labelLarge)
                                    Text(if (s.isActive) "Active" else "Revoked", style = MaterialTheme.typography.labelSmall, color = colors.textSecondary)
                                }
                                if (s.isActive) {
                                    TextButton(onClick = { viewModel.revokeSession(s.id) }) { Text("Revoke") }
                                }
                            }
                        }
                    }
                }

                item {
                    VyroSecondaryButton("Sign out", { viewModel.signOut(onBackClick) }, modifier = Modifier.fillMaxWidth())
                }
            }
        }
    }
}
