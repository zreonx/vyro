package com.vyro.feature.settings

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.vyro.core.common.AppResult
import com.vyro.core.datastore.UserPreferencesRepository
import com.vyro.core.model.BackendHealth
import com.vyro.core.model.ThemeMode
import com.vyro.core.network.HealthRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import javax.inject.Inject

sealed interface DiagnosticsState {
    data object Idle : DiagnosticsState
    data object Checking : DiagnosticsState
    data class Healthy(val health: BackendHealth) : DiagnosticsState
    data class Failed(val message: String) : DiagnosticsState
}

data class SettingsUiState(
    val themeMode: ThemeMode = ThemeMode.SYSTEM,
    val diagnostics: DiagnosticsState = DiagnosticsState.Idle,
    val appVersion: String = "0.1.0"
)

@HiltViewModel
class SettingsViewModel @Inject constructor(
    private val preferencesRepository: UserPreferencesRepository,
    private val healthRepository: HealthRepository
) : ViewModel() {
    private val diagnostics = MutableStateFlow<DiagnosticsState>(DiagnosticsState.Idle)

    val uiState: StateFlow<SettingsUiState> = combine(
        preferencesRepository.themeMode,
        diagnostics
    ) { mode, diag ->
        SettingsUiState(
            themeMode = mode,
            diagnostics = diag
        )
    }.stateIn(
        scope = viewModelScope,
        started = SharingStarted.WhileSubscribed(5_000),
        initialValue = SettingsUiState()
    )

    fun setThemeMode(mode: ThemeMode) {
        viewModelScope.launch {
            preferencesRepository.setThemeMode(mode)
        }
    }

    fun checkBackendHealth() {
        viewModelScope.launch {
            diagnostics.value = DiagnosticsState.Checking
            diagnostics.value = when (val result = healthRepository.checkBackendHealth()) {
                is AppResult.Success -> DiagnosticsState.Healthy(result.data)
                is AppResult.Failure -> DiagnosticsState.Failed(result.error.message)
            }
        }
    }
}
