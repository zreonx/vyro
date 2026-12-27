package com.vyro.core.common

import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class AppResultTest {
    @Test
    fun `map transforms success data`() {
        val result: AppResult<Int> = AppResult.Success(21)
        val mapped = result.map { it * 2 }
        assertTrue(mapped is AppResult.Success)
        assertEquals(42, (mapped as AppResult.Success).data)
    }

    @Test
    fun `map preserves failure error`() {
        val error = AppError.Network("Offline")
        val result: AppResult<Int> = AppResult.Failure(error)
        val mapped = result.map { it * 2 }
        assertTrue(mapped is AppResult.Failure)
        assertEquals(error, (mapped as AppResult.Failure).error)
    }

    @Test
    fun `getOrElse returns fallback on failure`() {
        val result: AppResult<String> = AppResult.Failure(AppError.Http(503, "Unavailable"))
        assertEquals("fallback", result.getOrElse { "fallback" })
    }
}
