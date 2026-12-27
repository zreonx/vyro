package com.vyro.core.network

import com.vyro.core.common.AppError
import com.vyro.core.common.AppResult
import com.vyro.core.common.IoDispatcher
import com.vyro.core.model.BackendHealth
import kotlinx.coroutines.CoroutineDispatcher
import kotlinx.coroutines.withContext
import kotlinx.serialization.SerialName
import kotlinx.serialization.Serializable
import kotlinx.serialization.SerializationException
import retrofit2.HttpException
import retrofit2.http.GET
import java.io.IOException
import javax.inject.Inject
import javax.inject.Singleton

@Serializable
data class HealthDto(
    @SerialName("status") val status: String,
    @SerialName("service") val service: String,
    @SerialName("version") val version: String,
    @SerialName("environment") val environment: String,
    @SerialName("adFree") val adFree: Boolean,
    @SerialName("timestampUtc") val timestampUtc: String
)

interface HealthApi {
    @GET("api/v1/health")
    suspend fun getHealth(): HealthDto
}

interface HealthRepository {
    suspend fun checkBackendHealth(): AppResult<BackendHealth>
}

@Singleton
class NetworkHealthRepository @Inject constructor(
    private val healthApi: HealthApi,
    @IoDispatcher private val ioDispatcher: CoroutineDispatcher
) : HealthRepository {
    override suspend fun checkBackendHealth(): AppResult<BackendHealth> = withContext(ioDispatcher) {
        try {
            val dto = healthApi.getHealth()
            AppResult.Success(
                BackendHealth(
                    status = dto.status,
                    service = dto.service,
                    version = dto.version,
                    environment = dto.environment,
                    adFree = dto.adFree,
                    timestampUtc = dto.timestampUtc
                )
            )
        } catch (e: HttpException) {
            val error = if (e.code() == 401) {
                AppError.Unauthorized()
            } else {
                AppError.Http(e.code(), "Server responded with HTTP ${e.code()}.")
            }
            AppResult.Failure(error)
        } catch (e: SerializationException) {
            AppResult.Failure(AppError.Serialization(e.message ?: "Invalid server response."))
        } catch (e: IOException) {
            AppResult.Failure(AppError.Network(e.message ?: "Unable to reach VYRO backend."))
        } catch (e: Exception) {
            AppResult.Failure(AppError.Unknown(e.message ?: "Unexpected error occurred."))
        }
    }
}
