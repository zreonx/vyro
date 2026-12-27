package com.vyro.core.network

import android.content.Context
import android.net.ConnectivityManager
import android.net.Network
import android.net.NetworkCapabilities
import com.vyro.core.datastore.SecureTokenStore
import dagger.Binds
import dagger.Module
import dagger.Provides
import dagger.hilt.InstallIn
import dagger.hilt.android.qualifiers.ApplicationContext
import dagger.hilt.components.SingletonComponent
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.serialization.encodeToString
import kotlinx.serialization.json.Json
import okhttp3.Authenticator
import okhttp3.Interceptor
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.RequestBody.Companion.toRequestBody
import okhttp3.Response
import okhttp3.Route
import okhttp3.logging.HttpLoggingInterceptor
import retrofit2.Retrofit
import retrofit2.converter.kotlinx.serialization.asConverterFactory
import java.util.UUID
import java.util.concurrent.TimeUnit
import javax.inject.Inject
import javax.inject.Singleton

interface AuthTokenProvider {
    fun getAccessToken(): String?
}

@Singleton
class StoreBackedAuthTokenProvider @Inject constructor(
    private val tokenStore: SecureTokenStore
) : AuthTokenProvider {
    override fun getAccessToken(): String? = tokenStore.getAccessToken()
}

class CorrelationIdInterceptor : Interceptor {
    override fun intercept(chain: Interceptor.Chain) = chain.proceed(
        chain.request()
            .newBuilder()
            .header("X-Correlation-Id", UUID.randomUUID().toString())
            .build()
    )
}

class AuthHeaderInterceptor @Inject constructor(
    private val tokenProvider: AuthTokenProvider
) : Interceptor {
    override fun intercept(chain: Interceptor.Chain): Response {
        val original = chain.request()
        val token = tokenProvider.getAccessToken()
        val request = if (!token.isNullOrBlank() && original.header("Authorization") == null) {
            original.newBuilder()
                .header("Authorization", "Bearer $token")
                .build()
        } else {
            original
        }
        return chain.proceed(request)
    }
}

@Singleton
class TokenRefreshAuthenticator @Inject constructor(
    private val tokenStore: SecureTokenStore,
    private val json: Json
) : Authenticator {
    private val lock = Any()

    override fun authenticate(route: Route?, response: Response): Request? {
        if (response.request.url.encodedPath.contains("/auth/refresh")) return null
        if (response.priorResponse != null) return null

        synchronized(lock) {
            val refreshToken = tokenStore.getRefreshToken() ?: return null
            val currentAccess = tokenStore.getAccessToken()
            val reqAuth = response.request.header("Authorization")
            if (currentAccess != null && reqAuth != "Bearer $currentAccess") {
                return response.request.newBuilder()
                    .header("Authorization", "Bearer $currentAccess")
                    .build()
            }

            return runCatching {
                val client = OkHttpClient.Builder()
                    .connectTimeout(10, TimeUnit.SECONDS)
                    .readTimeout(10, TimeUnit.SECONDS)
                    .build()
                val body = json.encodeToString(RefreshBody(refreshToken))
                    .toRequestBody("application/json".toMediaType())
                val refreshReq = Request.Builder()
                    .url("${BuildConfig.API_BASE_URL}api/v1/auth/refresh")
                    .post(body)
                    .build()
                client.newCall(refreshReq).execute().use { refreshRes ->
                    if (!refreshRes.isSuccessful) {
                        tokenStore.clearTokens()
                        return null
                    }
                    val parsed = json.decodeFromString<AuthResponseDto>(refreshRes.body?.string() ?: return null)
                    tokenStore.saveTokens(parsed.accessToken, parsed.refreshToken)
                    response.request.newBuilder()
                        .header("Authorization", "Bearer ${parsed.accessToken}")
                        .build()
                }
            }.getOrNull()
        }
    }
}

@Singleton
class ConnectivityObserver @Inject constructor(
    @ApplicationContext context: Context
) {
    private val cm = context.getSystemService(Context.CONNECTIVITY_SERVICE) as ConnectivityManager
    private val _isOnline = MutableStateFlow(checkOnline())
    val isOnline: StateFlow<Boolean> = _isOnline.asStateFlow()

    init {
        runCatching {
            cm.registerDefaultNetworkCallback(object : ConnectivityManager.NetworkCallback() {
                override fun onAvailable(network: Network) { _isOnline.value = true }
                override fun onLost(network: Network) { _isOnline.value = checkOnline() }
            })
        }
    }

    private fun checkOnline(): Boolean = runCatching {
        val network = cm.activeNetwork ?: return false
        val caps = cm.getNetworkCapabilities(network) ?: return false
        caps.hasCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET)
    }.getOrDefault(true)
}

fun resolveMediaUrl(relativeOrAbsolute: String?): String? {
    if (relativeOrAbsolute.isNullOrBlank()) return null
    return if (relativeOrAbsolute.startsWith("http://") || relativeOrAbsolute.startsWith("https://")) {
        relativeOrAbsolute
    } else {
        BuildConfig.API_BASE_URL.trimEnd('/') + "/" + relativeOrAbsolute.trimStart('/')
    }
}

@Module
@InstallIn(SingletonComponent::class)
object NetworkModule {
    @Provides
    @Singleton
    fun provideJson(): Json = Json {
        ignoreUnknownKeys = true
        isLenient = false
        explicitNulls = false
    }

    @Provides
    @Singleton
    fun provideOkHttpClient(
        authHeaderInterceptor: AuthHeaderInterceptor,
        tokenRefreshAuthenticator: TokenRefreshAuthenticator
    ): OkHttpClient {
        val builder = OkHttpClient.Builder()
            .connectTimeout(15, TimeUnit.SECONDS)
            .readTimeout(30, TimeUnit.SECONDS)
            .writeTimeout(60, TimeUnit.SECONDS)
            .addInterceptor(CorrelationIdInterceptor())
            .addInterceptor(authHeaderInterceptor)
            .authenticator(tokenRefreshAuthenticator)

        if (BuildConfig.DEBUG) {
            builder.addInterceptor(HttpLoggingInterceptor().apply {
                level = HttpLoggingInterceptor.Level.BASIC
                redactHeader("Authorization")
                redactHeader("X-Upload-Token")
            })
        }

        return builder.build()
    }

    @Provides
    @Singleton
    fun provideRetrofit(okHttpClient: OkHttpClient, json: Json): Retrofit =
        Retrofit.Builder()
            .baseUrl(BuildConfig.API_BASE_URL)
            .client(okHttpClient)
            .addConverterFactory(json.asConverterFactory("application/json".toMediaType()))
            .build()

    @Provides @Singleton fun provideHealthApi(retrofit: Retrofit): HealthApi = retrofit.create(HealthApi::class.java)
    @Provides @Singleton fun provideVyroApi(retrofit: Retrofit): VyroApi = retrofit.create(VyroApi::class.java)
}

@Module
@InstallIn(SingletonComponent::class)
abstract class NetworkBindingsModule {
    @Binds @Singleton abstract fun bindAuthTokenProvider(impl: StoreBackedAuthTokenProvider): AuthTokenProvider
    @Binds @Singleton abstract fun bindHealthRepository(impl: NetworkHealthRepository): HealthRepository
}
