package com.vyro.feature.home

import com.vyro.core.common.AppError
import com.vyro.core.common.AppResult
import com.vyro.core.model.BackendHealth
import com.vyro.core.network.ConnectivityObserver
import com.vyro.core.network.HealthRepository
import com.vyro.core.network.VyroRepository
import io.mockk.coEvery
import io.mockk.every
import io.mockk.mockk
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.test.StandardTestDispatcher
import kotlinx.coroutines.test.advanceUntilIdle
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Test

@OptIn(ExperimentalCoroutinesApi::class)
class HomeViewModelTest {
    private val testDispatcher = StandardTestDispatcher()

    private fun makeRepositoryMock(): VyroRepository = mockk(relaxed = true) {
        coEvery { getHomeFeed(any()) } returns AppResult.Success(emptyList())
    }

    private fun makeConnectivityMock(): ConnectivityObserver = mockk {
        every { isOnline } returns MutableStateFlow(true)
    }

    @Before
    fun setup() {
        Dispatchers.setMain(testDispatcher)
    }

    @After
    fun tearDown() {
        Dispatchers.resetMain()
    }

    @Test
    fun `init loads connected backend health on success`() = runTest {
        val sampleHealth = BackendHealth(
            status = "healthy",
            service = "vyro-api",
            version = "1.0.0",
            environment = "Development",
            adFree = true,
            timestampUtc = "2026-12-28T00:00:00Z"
        )
        val fakeRepo = object : HealthRepository {
            override suspend fun checkBackendHealth() = AppResult.Success(sampleHealth)
        }

        val viewModel = HomeViewModel(fakeRepo, makeRepositoryMock(), makeConnectivityMock())
        advanceUntilIdle()

        val state = viewModel.uiState.value
        assertFalse(state.isRefreshing)
        assertTrue(state.connectionState is BackendConnectionState.Connected)
        assertEquals(sampleHealth, (state.connectionState as BackendConnectionState.Connected).health)
    }

    @Test
    fun `init exposes offline state when backend call fails`() = runTest {
        val fakeRepo = object : HealthRepository {
            override suspend fun checkBackendHealth() =
                AppResult.Failure(AppError.Network("Connection refused"))
        }

        val viewModel = HomeViewModel(fakeRepo, makeRepositoryMock(), makeConnectivityMock())
        advanceUntilIdle()

        val state = viewModel.uiState.value
        assertFalse(state.isRefreshing)
        assertTrue(state.connectionState is BackendConnectionState.Offline)
        assertEquals("Connection refused", (state.connectionState as BackendConnectionState.Offline).message)
    }

    @Test
    fun `selectCategory updates selected category`() = runTest {
        val fakeRepo = object : HealthRepository {
            override suspend fun checkBackendHealth() =
                AppResult.Failure(AppError.Network("Offline"))
        }
        val viewModel = HomeViewModel(fakeRepo, makeRepositoryMock(), makeConnectivityMock())
        advanceUntilIdle()

        viewModel.selectCategory("Design")
        assertEquals("Design", viewModel.uiState.value.selectedCategory)
    }
}
