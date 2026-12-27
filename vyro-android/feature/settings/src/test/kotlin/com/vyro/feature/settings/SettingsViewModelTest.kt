package com.vyro.feature.settings

import com.vyro.core.common.AppError
import com.vyro.core.common.AppResult
import com.vyro.core.datastore.UserPreferencesRepository
import com.vyro.core.model.BackendHealth
import com.vyro.core.model.ThemeMode
import com.vyro.core.network.HealthRepository
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.collect
import kotlinx.coroutines.launch
import kotlinx.coroutines.test.StandardTestDispatcher
import kotlinx.coroutines.test.advanceUntilIdle
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Test

@OptIn(ExperimentalCoroutinesApi::class)
class SettingsViewModelTest {
    private val testDispatcher = StandardTestDispatcher()

    @Before
    fun setup() {
        Dispatchers.setMain(testDispatcher)
    }

    @After
    fun tearDown() {
        Dispatchers.resetMain()
    }

    @Test
    fun `setThemeMode persists preference and updates uiState`() = runTest {
        val prefs = FakePreferencesRepository()
        val viewModel = SettingsViewModel(prefs, FakeHealthRepository(healthy = true))
        val collector = launch { viewModel.uiState.collect() }

        viewModel.setThemeMode(ThemeMode.DARK)
        advanceUntilIdle()

        assertEquals(ThemeMode.DARK, viewModel.uiState.value.themeMode)
        collector.cancel()
    }

    @Test
    fun `checkBackendHealth updates diagnostics to healthy on success`() = runTest {
        val prefs = FakePreferencesRepository()
        val viewModel = SettingsViewModel(prefs, FakeHealthRepository(healthy = true))
        val collector = launch { viewModel.uiState.collect() }

        viewModel.checkBackendHealth()
        advanceUntilIdle()

        assertTrue(viewModel.uiState.value.diagnostics is DiagnosticsState.Healthy)
        collector.cancel()
    }

    @Test
    fun `checkBackendHealth updates diagnostics to failed on error`() = runTest {
        val prefs = FakePreferencesRepository()
        val viewModel = SettingsViewModel(prefs, FakeHealthRepository(healthy = false))
        val collector = launch { viewModel.uiState.collect() }

        viewModel.checkBackendHealth()
        advanceUntilIdle()

        assertTrue(viewModel.uiState.value.diagnostics is DiagnosticsState.Failed)
        collector.cancel()
    }

    private class FakePreferencesRepository : UserPreferencesRepository {
        private val theme = MutableStateFlow(ThemeMode.SYSTEM)
        private val onboarding = MutableStateFlow(false)
        override val themeMode: Flow<ThemeMode> = theme
        override val onboardingCompleted: Flow<Boolean> = onboarding
        override suspend fun setThemeMode(mode: ThemeMode) { theme.value = mode }
        override suspend fun setOnboardingCompleted(completed: Boolean) { onboarding.value = completed }
    }

    private class FakeHealthRepository(private val healthy: Boolean) : HealthRepository {
        override suspend fun checkBackendHealth(): AppResult<BackendHealth> =
            if (healthy) {
                AppResult.Success(
                    BackendHealth(
                        status = "healthy",
                        service = "vyro-api",
                        version = "0.1.0",
                        environment = "Testing",
                        adFree = true,
                        timestampUtc = "2026-12-28T00:00:00Z"
                    )
                )
            } else {
                AppResult.Failure(AppError.Network("Unreachable"))
            }
    }
}
