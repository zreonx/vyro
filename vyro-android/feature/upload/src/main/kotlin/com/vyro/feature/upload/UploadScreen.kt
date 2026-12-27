package com.vyro.feature.upload

import android.content.Context
import android.net.Uri
import android.provider.OpenableColumns
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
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
import androidx.compose.material3.Checkbox
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.LinearProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import com.vyro.core.common.AppResult
import com.vyro.core.designsystem.components.VyroCategoryChip
import com.vyro.core.designsystem.components.VyroPrimaryButton
import com.vyro.core.designsystem.components.VyroSecondaryButton
import com.vyro.core.designsystem.theme.VyroThemeTokens
import com.vyro.core.model.ChannelDetail
import com.vyro.core.network.InitUploadBody
import com.vyro.core.network.VyroApi
import com.vyro.core.network.VyroRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import dagger.hilt.android.qualifiers.ApplicationContext
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import okhttp3.MediaType.Companion.toMediaTypeOrNull
import okhttp3.RequestBody.Companion.toRequestBody
import javax.inject.Inject

data class UploadUiState(
    val myChannels: List<ChannelDetail> = emptyList(),
    val selectedChannelId: String? = null,
    val selectedUri: Uri? = null,
    val selectedFileName: String? = null,
    val selectedSizeBytes: Long = 0L,
    val title: String = "",
    val description: String = "",
    val category: String = "General",
    val visibility: String = "Public",
    val isShort: Boolean = false,
    val isDownloadable: Boolean = true,
    val isUploading: Boolean = false,
    val progress: Float = 0f,
    val statusMessage: String? = null,
    val error: String? = null
)

@HiltViewModel
class UploadViewModel @Inject constructor(
    @ApplicationContext private val context: Context,
    private val repository: VyroRepository,
    private val api: VyroApi
) : ViewModel() {
    private val _uiState = MutableStateFlow(UploadUiState())
    val uiState: StateFlow<UploadUiState> = _uiState.asStateFlow()

    fun loadChannels() {
        viewModelScope.launch {
            when (val res = repository.getMyChannels()) {
                is AppResult.Success -> _uiState.update {
                    it.copy(
                        myChannels = res.data,
                        selectedChannelId = it.selectedChannelId ?: res.data.firstOrNull()?.id
                    )
                }
                is AppResult.Failure -> _uiState.update { it.copy(error = res.error.message) }
            }
        }
    }

    fun onVideoPicked(uri: Uri) {
        var name = "video.mp4"
        var size = 0L
        context.contentResolver.query(uri, null, null, null, null)?.use { cursor ->
            if (cursor.moveToFirst()) {
                val nameIdx = cursor.getColumnIndex(OpenableColumns.DISPLAY_NAME)
                val sizeIdx = cursor.getColumnIndex(OpenableColumns.SIZE)
                if (nameIdx >= 0) name = cursor.getString(nameIdx) ?: name
                if (sizeIdx >= 0) size = cursor.getLong(sizeIdx)
            }
        }
        _uiState.update { it.copy(selectedUri = uri, selectedFileName = name, selectedSizeBytes = size, error = null) }
    }

    fun updateTitle(v: String) = _uiState.update { it.copy(title = v) }
    fun updateDescription(v: String) = _uiState.update { it.copy(description = v) }
    fun updateVisibility(v: String) = _uiState.update { it.copy(visibility = v) }
    fun toggleShort(v: Boolean) = _uiState.update { it.copy(isShort = v) }
    fun toggleDownloadable(v: Boolean) = _uiState.update { it.copy(isDownloadable = v) }

    fun startChunkedUpload() {
        val s = _uiState.value
        val uri = s.selectedUri ?: return _uiState.update { it.copy(error = "Select a video file first.") }
        val channelId = s.selectedChannelId ?: return _uiState.update { it.copy(error = "Create a channel before uploading.") }
        if (s.title.trim().length < 2) return _uiState.update { it.copy(error = "Enter a video title.") }

        viewModelScope.launch {
            _uiState.update { it.copy(isUploading = true, progress = 0f, error = null, statusMessage = "Initializing upload session...") }
            val mime = context.contentResolver.getType(uri) ?: "video/mp4"
            val initRes = repository.initUpload(
                InitUploadBody(
                    channelId = channelId,
                    fileName = s.selectedFileName ?: "video.mp4",
                    contentType = mime,
                    sizeBytes = s.selectedSizeBytes.coerceAtLeast(1L),
                    title = s.title.trim(),
                    description = s.description.trim().ifBlank { null },
                    category = s.category,
                    visibility = s.visibility,
                    isShort = s.isShort,
                    isDownloadable = s.isDownloadable
                )
            )
            if (initRes is AppResult.Failure) {
                _uiState.update { it.copy(isUploading = false, error = initRes.error.message, statusMessage = null) }
                return@launch
            }

            val session = (initRes as AppResult.Success).data
            val result = withContext(Dispatchers.IO) {
                runCatching {
                    val chunkSize = session.chunkSizeBytes.coerceAtLeast(256 * 1024)
                    val buffer = ByteArray(chunkSize)
                    var partNum = 1
                    var uploadedBytes = 0L
                    context.contentResolver.openInputStream(uri)?.use { stream ->
                        while (true) {
                            val read = stream.read(buffer)
                            if (read <= 0) break
                            val body = buffer.toRequestBody("application/octet-stream".toMediaTypeOrNull(), 0, read)
                            api.uploadPart(session.sessionId, partNum, session.uploadToken, body)
                            uploadedBytes += read
                            partNum += 1
                            val pct = if (s.selectedSizeBytes > 0) (uploadedBytes.toFloat() / s.selectedSizeBytes).coerceIn(0f, 0.95f) else 0.5f
                            _uiState.update { it.copy(progress = pct, statusMessage = "Uploading part ${partNum - 1}...") }
                        }
                    } ?: error("Cannot open selected video stream.")

                    _uiState.update { it.copy(progress = 0.96f, statusMessage = "Processing video...") }
                    api.completeUpload(session.sessionId)
                }
            }

            result.fold(
                onSuccess = { complete ->
                    _uiState.update {
                        it.copy(
                            isUploading = false,
                            progress = 1f,
                            statusMessage = "Upload complete · Status: ${complete.status}"
                        )
                    }
                },
                onFailure = { err ->
                    _uiState.update { it.copy(isUploading = false, error = err.message ?: "Upload failed.", statusMessage = null) }
                }
            )
        }
    }
}

@Composable
fun UploadRoute(
    onBackClick: () -> Unit,
    onCreateChannelClick: () -> Unit,
    viewModel: UploadViewModel = hiltViewModel()
) {
    val state by viewModel.uiState.collectAsStateWithLifecycle()
    LaunchedEffect(Unit) { viewModel.loadChannels() }
    val picker = rememberLauncherForActivityResult(ActivityResultContracts.GetContent()) { uri ->
        if (uri != null) viewModel.onVideoPicked(uri)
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
            Text("Upload video", style = MaterialTheme.typography.headlineSmall)
        }
        HorizontalDivider(color = VyroThemeTokens.colors.border, thickness = 1.dp)

        Column(
            modifier = Modifier
                .fillMaxSize()
                .verticalScroll(rememberScrollState())
                .padding(spacing.lg),
            verticalArrangement = Arrangement.spacedBy(spacing.md)
        ) {
            if (state.myChannels.isEmpty()) {
                Text("Create a channel before uploading videos.", style = MaterialTheme.typography.bodyMedium)
                VyroSecondaryButton("Create channel", onCreateChannelClick)
            }

            VyroSecondaryButton(
                text = state.selectedFileName ?: "Pick video file",
                onClick = { picker.launch("video/*") },
                modifier = Modifier.fillMaxWidth()
            )
            OutlinedTextField(state.title, viewModel::updateTitle, label = { Text("Title") }, singleLine = true, modifier = Modifier.fillMaxWidth())
            OutlinedTextField(state.description, viewModel::updateDescription, label = { Text("Description") }, modifier = Modifier.fillMaxWidth())

            Row(horizontalArrangement = Arrangement.spacedBy(spacing.sm)) {
                listOf("Public", "Unlisted", "Private").forEach { vis ->
                    VyroCategoryChip(vis, state.visibility == vis, { viewModel.updateVisibility(vis) })
                }
            }

            Row(verticalAlignment = Alignment.CenterVertically) {
                Checkbox(checked = state.isShort, onCheckedChange = viewModel::toggleShort)
                Text("Mark as Short (vertical video)")
            }
            Row(verticalAlignment = Alignment.CenterVertically) {
                Checkbox(checked = state.isDownloadable, onCheckedChange = viewModel::toggleDownloadable)
                Text("Allow offline saving")
            }

            if (state.isUploading) {
                LinearProgressIndicator(progress = { state.progress }, modifier = Modifier.fillMaxWidth())
            }
            if (state.statusMessage != null) {
                Text(state.statusMessage!!, style = MaterialTheme.typography.labelLarge, color = VyroThemeTokens.colors.success)
            }
            if (state.error != null) {
                Text(state.error!!, style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.error)
            }

            Spacer(Modifier.height(spacing.xs))
            VyroPrimaryButton(
                text = if (state.isUploading) "Uploading..." else "Upload video",
                onClick = viewModel::startChunkedUpload,
                enabled = !state.isUploading,
                modifier = Modifier.fillMaxWidth()
            )
        }
    }
}
