package com.vyro.core.common

sealed interface AppError {
    val message: String

    data class Network(override val message: String) : AppError
    data class Http(val code: Int, override val message: String) : AppError
    data class Unauthorized(override val message: String = "Authentication required.") : AppError
    data class Serialization(override val message: String) : AppError
    data class Unknown(override val message: String) : AppError
}

sealed interface AppResult<out T> {
    data class Success<T>(val data: T) : AppResult<T>
    data class Failure(val error: AppError) : AppResult<Nothing>
}

inline fun <T, R> AppResult<T>.map(transform: (T) -> R): AppResult<R> = when (this) {
    is AppResult.Success -> AppResult.Success(transform(data))
    is AppResult.Failure -> this
}

inline fun <T> AppResult<T>.getOrElse(fallback: (AppError) -> T): T = when (this) {
    is AppResult.Success -> data
    is AppResult.Failure -> fallback(error)
}
