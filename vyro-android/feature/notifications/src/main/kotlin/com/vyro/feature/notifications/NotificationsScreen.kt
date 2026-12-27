package com.vyro.feature.notifications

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
import androidx.compose.material.icons.automirrored.outlined.ArrowBack
import androidx.compose.material.icons.outlined.NotificationsNone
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
import com.vyro.core.designsystem.components.VyroEmptyState
import com.vyro.core.designsystem.components.VyroSurfaceCard
import com.vyro.core.designsystem.theme.VyroThemeTokens
import com.vyro.core.model.NotificationItem
import com.vyro.core.network.VyroRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import javax.inject.Inject

@HiltViewModel
class NotificationsViewModel @Inject constructor(
    private val repository: VyroRepository
) : ViewModel() {
    private val _items = MutableStateFlow<List<NotificationItem>>(emptyList())
    val items: StateFlow<List<NotificationItem>> = _items.asStateFlow()

    fun load() {
        viewModelScope.launch {
            val res = repository.getNotifications()
            if (res is AppResult.Success) _items.value = res.data
        }
    }

    fun markRead(id: String) {
        viewModelScope.launch {
            repository.markNotificationRead(id)
            _items.value = _items.value.map { if (it.id == id) it.copy(isRead = true) else it }
        }
    }

    fun markAllRead() {
        viewModelScope.launch {
            repository.markAllNotificationsRead()
            _items.value = _items.value.map { it.copy(isRead = true) }
        }
    }
}

@Composable
fun NotificationsRoute(
    onBackClick: () -> Unit,
    viewModel: NotificationsViewModel = hiltViewModel()
) {
    val items by viewModel.items.collectAsStateWithLifecycle()
    LaunchedEffect(Unit) { viewModel.load() }
    val spacing = VyroThemeTokens.spacing

    Column(modifier = Modifier.fillMaxSize()) {
        Row(
            modifier = Modifier.fillMaxWidth().padding(horizontal = spacing.sm, vertical = spacing.xs),
            verticalAlignment = Alignment.CenterVertically
        ) {
            IconButton(onClick = onBackClick) { Icon(Icons.AutoMirrored.Outlined.ArrowBack, "Back") }
            Text("Notifications", style = MaterialTheme.typography.headlineSmall, modifier = Modifier.weight(1f))
            if (items.any { !it.isRead }) {
                TextButton(onClick = viewModel::markAllRead) { Text("Mark all read") }
            }
        }
        HorizontalDivider(color = VyroThemeTokens.colors.border, thickness = 1.dp)

        if (items.isEmpty()) {
            VyroEmptyState(Icons.Outlined.NotificationsNone, "All caught up", "Replies and creator updates appear here.")
        } else {
            LazyColumn(contentPadding = PaddingValues(spacing.lg), verticalArrangement = Arrangement.spacedBy(spacing.sm)) {
                items(items, key = { it.id }) { n ->
                    VyroSurfaceCard(modifier = Modifier.clickable { viewModel.markRead(n.id) }) {
                        Text(n.title, style = MaterialTheme.typography.titleMedium, color = if (n.isRead) VyroThemeTokens.colors.textSecondary else MaterialTheme.colorScheme.onSurface)
                        Text(n.body, style = MaterialTheme.typography.bodyMedium, color = VyroThemeTokens.colors.textSecondary)
                    }
                }
            }
        }
    }
}
