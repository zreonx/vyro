package com.vyro.feature.home

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.vyro.core.common.AppResult
import com.vyro.core.model.BackendHealth
import com.vyro.core.model.VideoCard
import com.vyro.core.network.ConnectivityObserver
import com.vyro.core.network.HealthRepository
import com.vyro.core.network.VyroRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

sealed interface BackendConnectionState {
    data object Checking : BackendConnectionState
    data class Connected(val health: BackendHealth) : BackendConnectionState
    data class Offline(val message: String) : BackendConnectionState
}

data class HomeUiState(
    val selectedCategory: String = "All",
    val categories: List<String> = listOf("All", "Design", "Tech", "Music", "Gaming", "Education", "Science"),
    val videos: List<VideoCard> = emptyList(),
    val isRefreshing: Boolean = false,
    val isOnline: Boolean = true,
    val connectionState: BackendConnectionState = BackendConnectionState.Checking
)

@HiltViewModel
class HomeViewModel @Inject constructor(
    private val healthRepository: HealthRepository,
    private val repository: VyroRepository,
    private val connectivityObserver: ConnectivityObserver
) : ViewModel() {
    private val _uiState = MutableStateFlow(HomeUiState())
    val uiState: StateFlow<HomeUiState> = _uiState.asStateFlow()

    init {
        viewModelScope.launch {
            connectivityObserver.isOnline.collect { online ->
                _uiState.update { it.copy(isOnline = online) }
            }
        }
        refresh()
    }

    fun selectCategory(category: String) {
        _uiState.update { it.copy(selectedCategory = category) }
        refresh()
    }

    fun refresh() {
        viewModelScope.launch {
            _uiState.update {
                it.copy(isRefreshing = true, connectionState = BackendConnectionState.Checking)
            }
            val nextConnectionState = when (val result = healthRepository.checkBackendHealth()) {
                is AppResult.Success -> BackendConnectionState.Connected(result.data)
                is AppResult.Failure -> BackendConnectionState.Offline(result.error.message)
            }
            val cat = _uiState.value.selectedCategory.takeIf { it != "All" }
            val feedVideos = when (val feed = repository.getHomeFeed(cat)) {
                is AppResult.Success -> feed.data
                is AppResult.Failure -> emptyList()
            }

            _uiState.update {
                it.copy(
                    isRefreshing = false,
                    connectionState = nextConnectionState,
                    videos = feedVideos
                )
            }
        }
    }
}
