package com.vyro.feature.authentication

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.outlined.ArrowBack
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import com.vyro.core.common.AppResult
import com.vyro.core.designsystem.components.VyroBrandMark
import com.vyro.core.designsystem.components.VyroPrimaryButton
import com.vyro.core.designsystem.theme.VyroThemeTokens
import com.vyro.core.network.VyroRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

data class AuthUiState(
    val isRegisterMode: Boolean = false,
    val emailOrUsername: String = "",
    val username: String = "",
    val displayName: String = "",
    val password: String = "",
    val isLoading: Boolean = false,
    val error: String? = null,
    val authenticated: Boolean = false
)

@HiltViewModel
class AuthViewModel @Inject constructor(
    private val repository: VyroRepository
) : ViewModel() {
    private val _uiState = MutableStateFlow(AuthUiState())
    val uiState: StateFlow<AuthUiState> = _uiState.asStateFlow()

    fun toggleMode() = _uiState.update { it.copy(isRegisterMode = !it.isRegisterMode, error = null) }
    fun updateEmailOrUsername(v: String) = _uiState.update { it.copy(emailOrUsername = v, error = null) }
    fun updateUsername(v: String) = _uiState.update { it.copy(username = v, error = null) }
    fun updateDisplayName(v: String) = _uiState.update { it.copy(displayName = v, error = null) }
    fun updatePassword(v: String) = _uiState.update { it.copy(password = v, error = null) }

    fun submit() {
        val s = _uiState.value
        if (s.emailOrUsername.isBlank() || s.password.length < 8) {
            _uiState.update { it.copy(error = "Enter valid credentials (password min 8 characters).") }
            return
        }
        viewModelScope.launch {
            _uiState.update { it.copy(isLoading = true, error = null) }
            val result = if (s.isRegisterMode) {
                repository.register(
                    email = s.emailOrUsername.trim(),
                    username = s.username.trim().ifBlank { s.emailOrUsername.substringBefore("@") },
                    password = s.password,
                    displayName = s.displayName.trim().ifBlank { s.username.trim() }
                )
            } else {
                repository.login(s.emailOrUsername.trim(), s.password)
            }
            when (result) {
                is AppResult.Success -> _uiState.update { it.copy(isLoading = false, authenticated = true) }
                is AppResult.Failure -> _uiState.update { it.copy(isLoading = false, error = result.error.message) }
            }
        }
    }
}

@Composable
fun AuthRoute(
    onBackClick: () -> Unit,
    onSuccess: () -> Unit,
    viewModel: AuthViewModel = hiltViewModel()
) {
    val state by viewModel.uiState.collectAsStateWithLifecycle()
    if (state.authenticated) {
        onSuccess()
        return
    }
    val spacing = VyroThemeTokens.spacing
    Column(modifier = Modifier.fillMaxSize()) {
        Row(
            modifier = Modifier.fillMaxWidth().padding(horizontal = spacing.sm, vertical = spacing.xs),
            verticalAlignment = Alignment.CenterVertically
        ) {
            IconButton(onClick = onBackClick) {
                Icon(Icons.AutoMirrored.Outlined.ArrowBack, contentDescription = "Back")
            }
            Text(
                text = if (state.isRegisterMode) "Create account" else "Sign in",
                style = MaterialTheme.typography.headlineSmall
            )
        }
        HorizontalDivider(color = VyroThemeTokens.colors.border, thickness = 1.dp)

        Column(
            modifier = Modifier
                .fillMaxSize()
                .verticalScroll(rememberScrollState())
                .padding(spacing.xl),
            verticalArrangement = Arrangement.spacedBy(spacing.md),
            horizontalAlignment = Alignment.CenterHorizontally
        ) {
            Spacer(modifier = Modifier.height(spacing.sm))
            VyroBrandMark(size = 56.dp)
            Text(
                text = "Ad-free video, owned by creators",
                style = MaterialTheme.typography.bodyMedium,
                color = VyroThemeTokens.colors.textSecondary
            )
            Spacer(modifier = Modifier.height(spacing.sm))

            OutlinedTextField(
                value = state.emailOrUsername,
                onValueChange = viewModel::updateEmailOrUsername,
                label = { Text(if (state.isRegisterMode) "Email" else "Email or username") },
                singleLine = true,
                modifier = Modifier.fillMaxWidth()
            )
            if (state.isRegisterMode) {
                OutlinedTextField(
                    value = state.username,
                    onValueChange = viewModel::updateUsername,
                    label = { Text("Username") },
                    singleLine = true,
                    modifier = Modifier.fillMaxWidth()
                )
                OutlinedTextField(
                    value = state.displayName,
                    onValueChange = viewModel::updateDisplayName,
                    label = { Text("Display name") },
                    singleLine = true,
                    modifier = Modifier.fillMaxWidth()
                )
            }
            OutlinedTextField(
                value = state.password,
                onValueChange = viewModel::updatePassword,
                label = { Text("Password") },
                visualTransformation = PasswordVisualTransformation(),
                singleLine = true,
                modifier = Modifier.fillMaxWidth()
            )

            if (state.error != null) {
                Text(
                    text = state.error!!,
                    color = MaterialTheme.colorScheme.error,
                    style = MaterialTheme.typography.bodyMedium,
                    modifier = Modifier.fillMaxWidth()
                )
            }

            VyroPrimaryButton(
                text = if (state.isLoading) "Please wait..." else if (state.isRegisterMode) "Create account" else "Sign in",
                onClick = viewModel::submit,
                enabled = !state.isLoading,
                modifier = Modifier.fillMaxWidth()
            )
            TextButton(onClick = viewModel::toggleMode) {
                Text(if (state.isRegisterMode) "Already have an account? Sign in" else "New to VYRO? Create account")
            }
        }
    }
}
