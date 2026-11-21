package com.w10m.files.ui

import android.Manifest
import android.content.Context
import android.content.pm.PackageManager
import android.os.Build
import android.os.Bundle
import android.os.Environment
import androidx.activity.ComponentActivity
import androidx.activity.compose.BackHandler
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.compose.setContent
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.systemBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.InsertDriveFile
import androidx.compose.material.icons.filled.ArrowUpward
import androidx.compose.material.icons.filled.Description
import androidx.compose.material.icons.filled.Download
import androidx.compose.material.icons.filled.Folder
import androidx.compose.material.icons.filled.Home
import androidx.compose.material.icons.filled.Image
import androidx.compose.material.icons.filled.MusicNote
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.Storage
import androidx.compose.material.icons.filled.Videocam
import androidx.compose.material.icons.filled.Visibility
import androidx.compose.material.icons.filled.VisibilityOff
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.core.content.ContextCompat
import com.w10m.core.theme.W10mTheme
import com.w10m.core.theme.W10mThemeClient
import com.w10m.core.theme.W10mThemeState
import com.w10m.core.ui.W10mCommandAction
import com.w10m.core.ui.W10mCommandBar
import com.w10m.core.ui.W10mPivotHeader
import com.w10m.files.domain.FileBrowserLogic
import com.w10m.files.domain.FileNode
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import java.io.File
import java.time.Instant
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import java.util.Locale

private val FILES_PIVOT_TABS = listOf("este dispositivo", "categorias")

private data class QuickCategory(
    val title: String,
    val directoryType: String,
    val icon: ImageVector
)

private val QUICK_CATEGORIES = listOf(
    QuickCategory("Downloads", Environment.DIRECTORY_DOWNLOADS, Icons.Filled.Download),
    QuickCategory("Documentos", Environment.DIRECTORY_DOCUMENTS, Icons.Filled.Description),
    QuickCategory("Imagens", Environment.DIRECTORY_PICTURES, Icons.Filled.Image),
    QuickCategory("Música", Environment.DIRECTORY_MUSIC, Icons.Filled.MusicNote),
    QuickCategory("Vídeos", Environment.DIRECTORY_MOVIES, Icons.Filled.Videocam)
)

private val DATE_FORMATTER: DateTimeFormatter =
    DateTimeFormatter.ofPattern("dd/MM/yyyy HH:mm", Locale.US)

class FilesActivity : ComponentActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        setContent {
            var themeState by remember { mutableStateOf(W10mThemeState()) }
            var selectedTab by rememberSaveable { mutableIntStateOf(0) }
            var storageRootPath by rememberSaveable { mutableStateOf("") }
            var currentPath by rememberSaveable { mutableStateOf("") }
            var showHidden by rememberSaveable { mutableStateOf(false) }
            var refreshTrigger by remember { mutableIntStateOf(0) }
            var entries by remember { mutableStateOf<List<FileNode>>(emptyList()) }
            var isLoading by remember { mutableStateOf(true) }
            var readError by remember { mutableStateOf<String?>(null) }
            var selectedFile by remember { mutableStateOf<FileNode?>(null) }

            var hasStoragePermission by remember {
                mutableStateOf(checkStoragePermission(this))
            }
            val permissionLauncher = rememberLauncherForActivityResult(
                contract = ActivityResultContracts.RequestMultiplePermissions()
            ) {
                hasStoragePermission = checkStoragePermission(this)
                refreshTrigger++
            }

            LaunchedEffect(Unit) {
                val (loadedTheme, resolvedRoot) = withContext(Dispatchers.IO) {
                    val theme = W10mThemeClient(this@FilesActivity).loadThemeState()
                    val root = resolveStorageRoot(this@FilesActivity)
                    theme to root
                }
                themeState = loadedTheme
                storageRootPath = resolvedRoot
                if (currentPath.isBlank()) {
                    currentPath = resolvedRoot
                }
            }

            LaunchedEffect(currentPath, showHidden, refreshTrigger, hasStoragePermission) {
                if (currentPath.isBlank()) {
                    isLoading = true
                    return@LaunchedEffect
                }
                isLoading = true
                readError = null
                val result = withContext(Dispatchers.IO) {
                    readDirectoryEntries(currentPath, showHidden)
                }
                result.onSuccess { list ->
                    entries = list
                }.onFailure { err ->
                    entries = emptyList()
                    readError = err.message ?: "Não foi possível ler esta pasta."
                }
                isLoading = false
            }

            val canNavigateUp = remember(currentPath, storageRootPath) {
                if (currentPath.isBlank() || storageRootPath.isBlank() || currentPath == storageRootPath) {
                    false
                } else {
                    val normalizedRoot = storageRootPath.trimEnd(File.separatorChar)
                    val normalizedCurrent = currentPath.trimEnd(File.separatorChar)
                    val parent = File(normalizedCurrent).parentFile?.absolutePath
                    parent != null && normalizedCurrent.startsWith("$normalizedRoot${File.separator}")
                }
            }

            fun navigateUp() {
                if (!canNavigateUp) return
                selectedFile = null
                val parent = File(currentPath).parentFile
                if (parent != null) {
                    currentPath = parent.absolutePath
                }
            }

            BackHandler(enabled = selectedFile != null || (selectedTab == 0 && canNavigateUp)) {
                if (selectedFile != null) {
                    selectedFile = null
                } else {
                    navigateUp()
                }
            }

            val commandActions = listOf(
                W10mCommandAction(
                    label = "Acima",
                    icon = Icons.Filled.ArrowUpward,
                    onClick = { if (canNavigateUp) navigateUp() }
                ),
                W10mCommandAction(
                    label = "Início",
                    icon = Icons.Filled.Home,
                    onClick = {
                        selectedFile = null
                        selectedTab = 0
                        if (storageRootPath.isNotBlank()) {
                            currentPath = storageRootPath
                        }
                    }
                ),
                W10mCommandAction(
                    label = "Atualizar",
                    icon = Icons.Filled.Refresh,
                    onClick = { refreshTrigger++ }
                )
            )

            val overflowActions = listOf(
                W10mCommandAction(
                    label = if (showHidden) "Ocultar arquivos ocultos" else "Mostrar arquivos ocultos",
                    icon = if (showHidden) Icons.Filled.VisibilityOff else Icons.Filled.Visibility,
                    onClick = { showHidden = !showHidden }
                )
            )

            W10mTheme(state = themeState) {
                Column(
                    modifier = Modifier
                        .fillMaxSize()
                        .background(MaterialTheme.colorScheme.background)
                        .systemBarsPadding()
                ) {
                    W10mPivotHeader(
                        tabs = FILES_PIVOT_TABS,
                        selectedIndex = selectedTab,
                        onSelect = {
                            selectedTab = it
                            selectedFile = null
                        }
                    )

                    HorizontalDivider(
                        thickness = 1.dp,
                        color = MaterialTheme.colorScheme.outline
                    )

                    if (!hasStoragePermission) {
                        StoragePermissionBanner(
                            onGrantClick = {
                                permissionLauncher.launch(requiredStoragePermissions())
                            }
                        )
                    }

                    Box(
                        modifier = Modifier
                            .weight(1f)
                            .fillMaxWidth()
                    ) {
                        when (selectedTab) {
                            0 -> DirectoryBrowserTab(
                                storageRootPath = storageRootPath,
                                currentPath = currentPath,
                                entries = entries,
                                isLoading = isLoading,
                                readError = readError,
                                selectedFile = selectedFile,
                                onOpenFolder = { folder ->
                                    selectedFile = null
                                    currentPath = folder.path
                                },
                                onSelectFile = { file ->
                                    selectedFile = if (selectedFile?.path == file.path) null else file
                                },
                                onNavigateRoot = {
                                    selectedFile = null
                                    currentPath = storageRootPath
                                }
                            )
                            else -> QuickCategoriesTab(
                                storageRootPath = storageRootPath,
                                onOpenCategory = { path ->
                                    selectedFile = null
                                    currentPath = path
                                    selectedTab = 0
                                }
                            )
                        }
                    }

                    W10mCommandBar(
                        actions = commandActions,
                        overflowActions = overflowActions
                    )
                }
            }
        }
    }
}

@Composable
private fun StoragePermissionBanner(onGrantClick: () -> Unit) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .border(1.dp, MaterialTheme.colorScheme.primary)
            .clickable { onGrantClick() }
            .padding(12.dp),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.spacedBy(12.dp)
    ) {
        Icon(
            imageVector = Icons.Filled.Storage,
            contentDescription = null,
            tint = MaterialTheme.colorScheme.primary,
            modifier = Modifier.size(20.dp)
        )
        Column(modifier = Modifier.weight(1f)) {
            Text(
                text = "Permitir acesso aos arquivos",
                style = MaterialTheme.typography.titleMedium,
                color = MaterialTheme.colorScheme.onSurface
            )
            Text(
                text = "Toque para autorizar leitura do armazenamento local.",
                style = MaterialTheme.typography.bodyMedium,
                color = MaterialTheme.colorScheme.onSurfaceVariant
            )
        }
    }
}

@Composable
private fun DirectoryBrowserTab(
    storageRootPath: String,
    currentPath: String,
    entries: List<FileNode>,
    isLoading: Boolean,
    readError: String?,
    selectedFile: FileNode?,
    onOpenFolder: (FileNode) -> Unit,
    onSelectFile: (FileNode) -> Unit,
    onNavigateRoot: () -> Unit
) {
    val displayPath = remember(currentPath, storageRootPath) {
        if (currentPath == storageRootPath) {
            "Este dispositivo"
        } else {
            val relative = currentPath.removePrefix(storageRootPath).trimStart(File.separatorChar)
            if (relative.isBlank()) currentPath else "Este dispositivo > ${relative.replace(File.separatorChar, '>')}"
        }
    }

    Column(modifier = Modifier.fillMaxSize()) {
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .background(MaterialTheme.colorScheme.surface)
                .clickable { onNavigateRoot() }
                .padding(horizontal = 16.dp, vertical = 10.dp),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            Icon(
                imageVector = Icons.Filled.Storage,
                contentDescription = null,
                tint = MaterialTheme.colorScheme.primary,
                modifier = Modifier.size(16.dp)
            )
            Text(
                text = displayPath,
                style = MaterialTheme.typography.labelMedium,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis,
                modifier = Modifier.weight(1f)
            )
        }

        HorizontalDivider(
            thickness = 1.dp,
            color = MaterialTheme.colorScheme.outline
        )

        if (selectedFile != null) {
            FileDetailsPanel(file = selectedFile)
            HorizontalDivider(
                thickness = 1.dp,
                color = MaterialTheme.colorScheme.outline
            )
        }

        when {
            isLoading -> {
                Box(
                    modifier = Modifier
                        .fillMaxSize()
                        .padding(24.dp),
                    contentAlignment = Alignment.TopStart
                ) {
                    Text(
                        text = "Carregando pasta...",
                        style = MaterialTheme.typography.bodyLarge,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
            }
            readError != null -> {
                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .padding(16.dp)
                        .background(MaterialTheme.colorScheme.surface)
                        .border(1.dp, MaterialTheme.colorScheme.outline)
                        .padding(16.dp)
                ) {
                    Text(
                        text = readError,
                        style = MaterialTheme.typography.bodyLarge,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
            }
            entries.isEmpty() -> {
                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .padding(16.dp)
                        .background(MaterialTheme.colorScheme.surface)
                        .border(1.dp, MaterialTheme.colorScheme.outline)
                        .padding(16.dp)
                ) {
                    Text(
                        text = "Esta pasta está vazia.",
                        style = MaterialTheme.typography.bodyLarge,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
            }
            else -> {
                LazyColumn(
                    modifier = Modifier.fillMaxSize(),
                    contentPadding = PaddingValues(16.dp),
                    verticalArrangement = Arrangement.spacedBy(8.dp)
                ) {
                    items(entries, key = { it.path }) { node ->
                        FileNodeRow(
                            node = node,
                            selected = selectedFile?.path == node.path,
                            onClick = {
                                if (node.isDirectory) {
                                    onOpenFolder(node)
                                } else {
                                    onSelectFile(node)
                                }
                            }
                        )
                    }
                }
            }
        }
    }
}

@Composable
private fun FileNodeRow(
    node: FileNode,
    selected: Boolean,
    onClick: () -> Unit
) {
    val modifiedText = remember(node.lastModifiedMs) {
        formatModifiedDate(node.lastModifiedMs)
    }
    val subtitle = if (node.isDirectory) {
        "Pasta · $modifiedText"
    } else {
        "${FileBrowserLogic.formatSize(node.sizeBytes)} · $modifiedText"
    }

    Row(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .border(
                width = 1.dp,
                color = if (selected) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.outline
            )
            .clickable { onClick() }
            .padding(horizontal = 14.dp, vertical = 12.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Box(
            modifier = Modifier
                .size(36.dp)
                .background(
                    if (node.isDirectory) MaterialTheme.colorScheme.primary
                    else MaterialTheme.colorScheme.background
                )
                .border(1.dp, MaterialTheme.colorScheme.outline),
            contentAlignment = Alignment.Center
        ) {
            Icon(
                imageVector = if (node.isDirectory) Icons.Filled.Folder else Icons.AutoMirrored.Filled.InsertDriveFile,
                contentDescription = null,
                tint = if (node.isDirectory) MaterialTheme.colorScheme.onPrimary else MaterialTheme.colorScheme.onSurface,
                modifier = Modifier.size(20.dp)
            )
        }

        Spacer(modifier = Modifier.width(12.dp))

        Column(modifier = Modifier.weight(1f)) {
            Text(
                text = node.name,
                style = MaterialTheme.typography.titleMedium,
                color = MaterialTheme.colorScheme.onSurface,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
            Text(
                text = subtitle,
                style = MaterialTheme.typography.bodyMedium,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
        }
    }
}

@Composable
private fun FileDetailsPanel(file: FileNode) {
    Column(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .padding(horizontal = 16.dp, vertical = 12.dp),
        verticalArrangement = Arrangement.spacedBy(4.dp)
    ) {
        Text(
            text = "DETALHES DO ARQUIVO",
            style = MaterialTheme.typography.labelMedium,
            color = MaterialTheme.colorScheme.primary
        )
        Text(
            text = file.name,
            style = MaterialTheme.typography.titleMedium,
            color = MaterialTheme.colorScheme.onSurface,
            maxLines = 1,
            overflow = TextOverflow.Ellipsis
        )
        Text(
            text = "Tamanho: ${FileBrowserLogic.formatSize(file.sizeBytes)} · Modificado: ${formatModifiedDate(file.lastModifiedMs)}",
            style = MaterialTheme.typography.bodyMedium,
            color = MaterialTheme.colorScheme.onSurfaceVariant
        )
        Text(
            text = file.path,
            style = MaterialTheme.typography.labelSmall,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
            maxLines = 2,
            overflow = TextOverflow.Ellipsis
        )
    }
}

@Composable
private fun QuickCategoriesTab(
    storageRootPath: String,
    onOpenCategory: (String) -> Unit
) {
    LazyColumn(
        modifier = Modifier.fillMaxSize(),
        contentPadding = PaddingValues(16.dp),
        verticalArrangement = Arrangement.spacedBy(10.dp)
    ) {
        item {
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(MaterialTheme.colorScheme.surface)
                    .border(1.dp, MaterialTheme.colorScheme.primary)
                    .clickable { onOpenCategory(storageRootPath) }
                    .padding(16.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                Box(
                    modifier = Modifier
                        .size(44.dp)
                        .background(MaterialTheme.colorScheme.primary),
                    contentAlignment = Alignment.Center
                ) {
                    Icon(
                        imageVector = Icons.Filled.Storage,
                        contentDescription = null,
                        tint = MaterialTheme.colorScheme.onPrimary,
                        modifier = Modifier.size(24.dp)
                    )
                }
                Spacer(modifier = Modifier.width(14.dp))
                Column(modifier = Modifier.weight(1f)) {
                    Text(
                        text = "Armazenamento Interno",
                        style = MaterialTheme.typography.titleMedium,
                        color = MaterialTheme.colorScheme.onSurface
                    )
                    Text(
                        text = storageRootPath,
                        style = MaterialTheme.typography.bodyMedium,
                        color = MaterialTheme.colorScheme.onSurfaceVariant,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }
            }
        }

        items(QUICK_CATEGORIES, key = { it.title }) { category ->
            val targetDir = remember(category.directoryType, storageRootPath) {
                Environment.getExternalStoragePublicDirectory(category.directoryType)?.absolutePath
                    ?: File(storageRootPath, category.directoryType).absolutePath
            }

            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(MaterialTheme.colorScheme.surface)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .clickable { onOpenCategory(targetDir) }
                    .padding(16.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                Box(
                    modifier = Modifier
                        .size(44.dp)
                        .background(MaterialTheme.colorScheme.primary),
                    contentAlignment = Alignment.Center
                ) {
                    Icon(
                        imageVector = category.icon,
                        contentDescription = null,
                        tint = MaterialTheme.colorScheme.onPrimary,
                        modifier = Modifier.size(24.dp)
                    )
                }
                Spacer(modifier = Modifier.width(14.dp))
                Column(modifier = Modifier.weight(1f)) {
                    Text(
                        text = category.title,
                        style = MaterialTheme.typography.titleMedium,
                        color = MaterialTheme.colorScheme.onSurface
                    )
                    Spacer(modifier = Modifier.height(2.dp))
                    Text(
                        text = targetDir,
                        style = MaterialTheme.typography.bodyMedium,
                        color = MaterialTheme.colorScheme.onSurfaceVariant,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }
            }
        }
    }
}

private fun resolveStorageRoot(context: Context): String {
    val external = Environment.getExternalStorageDirectory()
    if (external != null && external.exists() && external.canRead()) {
        return external.absolutePath
    }
    return context.filesDir.absolutePath
}

private fun readDirectoryEntries(path: String, showHidden: Boolean): Result<List<FileNode>> {
    return runCatching {
        val dir = File(path)
        if (!dir.exists()) {
            throw IllegalStateException("Pasta não encontrada: $path")
        }
        val children = dir.listFiles()
            ?: throw SecurityException("Sem permissão para ler esta pasta.")
        val nodes = children
            .asSequence()
            .filter { showHidden || !it.name.startsWith(".") }
            .map { file ->
                FileNode(
                    name = file.name,
                    path = file.absolutePath,
                    isDirectory = file.isDirectory,
                    sizeBytes = if (file.isDirectory) 0L else file.length(),
                    lastModifiedMs = file.lastModified()
                )
            }
            .toList()
        FileBrowserLogic.sortEntries(nodes)
    }
}

private fun formatModifiedDate(epochMs: Long): String {
    if (epochMs <= 0L) return "--"
    return Instant.ofEpochMilli(epochMs)
        .atZone(ZoneId.systemDefault())
        .format(DATE_FORMATTER)
}

private fun requiredStoragePermissions(): Array<String> {
    return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
        arrayOf(
            Manifest.permission.READ_MEDIA_IMAGES,
            Manifest.permission.READ_MEDIA_VIDEO,
            Manifest.permission.READ_MEDIA_AUDIO
        )
    } else {
        arrayOf(Manifest.permission.READ_EXTERNAL_STORAGE)
    }
}

private fun checkStoragePermission(context: Context): Boolean {
    return requiredStoragePermissions().any { perm ->
        ContextCompat.checkSelfPermission(context, perm) == PackageManager.PERMISSION_GRANTED
    }
}
