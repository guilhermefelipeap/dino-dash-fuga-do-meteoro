package com.w10m.photos.ui

import android.Manifest
import android.content.ContentUris
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.graphics.BitmapFactory
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.provider.MediaStore
import android.util.LruCache
import android.util.Size
import androidx.activity.ComponentActivity
import androidx.activity.compose.BackHandler
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.compose.setContent
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.Image
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.aspectRatio
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.systemBarsPadding
import androidx.compose.foundation.lazy.grid.GridCells
import androidx.compose.foundation.lazy.grid.GridItemSpan
import androidx.compose.foundation.lazy.grid.LazyVerticalGrid
import androidx.compose.foundation.lazy.grid.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowLeft
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowRight
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Info
import androidx.compose.material.icons.filled.PhotoLibrary
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.Share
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
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.ImageBitmap
import androidx.compose.ui.graphics.asImageBitmap
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.core.content.ContextCompat
import com.w10m.core.theme.W10mTheme
import com.w10m.core.theme.W10mThemeClient
import com.w10m.core.theme.W10mThemeState
import com.w10m.core.ui.W10mCommandAction
import com.w10m.core.ui.W10mCommandBar
import com.w10m.core.ui.W10mPivotHeader
import com.w10m.photos.domain.PhotoAlbumGrouper
import com.w10m.photos.domain.PhotoGroup
import com.w10m.photos.domain.PhotoItem
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import java.time.Instant
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import java.util.Locale

private val PHOTOS_PIVOT_TABS = listOf("coleção", "álbuns")

private val PHOTO_DATE_FORMATTER: DateTimeFormatter =
    DateTimeFormatter.ofPattern("dd/MM/yyyy HH:mm", Locale.US)

private val thumbnailCache = object : LruCache<String, ImageBitmap>(120) {}

class PhotosActivity : ComponentActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        setContent {
            var themeState by remember { mutableStateOf(W10mThemeState()) }
            var selectedTab by rememberSaveable { mutableIntStateOf(0) }
            var selectedAlbumTitle by rememberSaveable { mutableStateOf<String?>(null) }
            var viewerPhotoId by rememberSaveable { mutableStateOf<Long?>(null) }
            var showViewerInfo by rememberSaveable { mutableStateOf(false) }
            var refreshTrigger by remember { mutableIntStateOf(0) }

            var photos by remember { mutableStateOf<List<PhotoItem>>(emptyList()) }
            var isLoading by remember { mutableStateOf(false) }

            var hasPhotosPermission by remember {
                mutableStateOf(checkPhotosPermission(this))
            }
            val permissionLauncher = rememberLauncherForActivityResult(
                contract = ActivityResultContracts.RequestPermission()
            ) { granted ->
                hasPhotosPermission = granted || checkPhotosPermission(this)
                refreshTrigger++
            }

            LaunchedEffect(Unit) {
                themeState = withContext(Dispatchers.IO) {
                    W10mThemeClient(this@PhotosActivity).loadThemeState()
                }
            }

            LaunchedEffect(hasPhotosPermission, refreshTrigger) {
                if (!hasPhotosPermission) {
                    photos = emptyList()
                    return@LaunchedEffect
                }
                isLoading = true
                photos = withContext(Dispatchers.IO) {
                    loadPhotosFromMediaStore(this@PhotosActivity)
                }
                isLoading = false
            }

            val monthGroups = remember(photos) {
                PhotoAlbumGrouper.groupByMonth(photos, ZoneId.systemDefault())
            }
            val albumGroups = remember(photos) {
                PhotoAlbumGrouper.groupByBucket(photos)
            }
            val activeAlbum = remember(albumGroups, selectedAlbumTitle) {
                selectedAlbumTitle?.let { title -> albumGroups.firstOrNull { it.title == title } }
            }

            val viewerList = remember(selectedTab, activeAlbum, photos) {
                if (selectedTab == 1 && activeAlbum != null) {
                    activeAlbum.items
                } else {
                    photos.sortedByDescending { it.dateTakenMs }
                }
            }
            val viewerIndex = remember(viewerList, viewerPhotoId) {
                val id = viewerPhotoId ?: return@remember -1
                viewerList.indexOfFirst { it.id == id }
            }
            val activeViewerPhoto = if (viewerIndex in viewerList.indices) viewerList[viewerIndex] else null

            BackHandler(enabled = activeViewerPhoto != null || selectedAlbumTitle != null) {
                if (activeViewerPhoto != null) {
                    viewerPhotoId = null
                    showViewerInfo = false
                } else if (selectedAlbumTitle != null) {
                    selectedAlbumTitle = null
                }
            }

            W10mTheme(state = themeState) {
                Box(
                    modifier = Modifier
                        .fillMaxSize()
                        .background(MaterialTheme.colorScheme.background)
                        .systemBarsPadding()
                ) {
                    Column(modifier = Modifier.fillMaxSize()) {
                        W10mPivotHeader(
                            tabs = PHOTOS_PIVOT_TABS,
                            selectedIndex = selectedTab,
                            onSelect = {
                                selectedTab = it
                                selectedAlbumTitle = null
                            }
                        )

                        HorizontalDivider(
                            thickness = 1.dp,
                            color = MaterialTheme.colorScheme.outline
                        )

                        if (!hasPhotosPermission) {
                            PhotosPermissionBanner(
                                onGrantClick = {
                                    permissionLauncher.launch(requiredPhotosPermission())
                                }
                            )
                        }

                        Box(
                            modifier = Modifier
                                .weight(1f)
                                .fillMaxWidth()
                        ) {
                            when {
                                isLoading -> {
                                    Box(
                                        modifier = Modifier
                                            .fillMaxSize()
                                            .padding(24.dp),
                                        contentAlignment = Alignment.TopStart
                                    ) {
                                        Text(
                                            text = "Carregando fotos...",
                                            style = MaterialTheme.typography.bodyLarge,
                                            color = MaterialTheme.colorScheme.onSurfaceVariant
                                        )
                                    }
                                }
                                photos.isEmpty() -> {
                                    Box(
                                        modifier = Modifier
                                            .fillMaxWidth()
                                            .padding(16.dp)
                                            .background(MaterialTheme.colorScheme.surface)
                                            .border(1.dp, MaterialTheme.colorScheme.outline)
                                            .padding(20.dp)
                                    ) {
                                        Text(
                                            text = if (hasPhotosPermission) {
                                                "Nenhuma foto encontrada no dispositivo."
                                            } else {
                                                "Autorize o acesso às imagens para visualizar sua galeria."
                                            },
                                            style = MaterialTheme.typography.bodyLarge,
                                            color = MaterialTheme.colorScheme.onSurfaceVariant
                                        )
                                    }
                                }
                                selectedTab == 0 -> {
                                    CollectionGrid(
                                        groups = monthGroups,
                                        onPhotoClick = { viewerPhotoId = it.id }
                                    )
                                }
                                activeAlbum != null -> {
                                    AlbumDetailGrid(
                                        album = activeAlbum,
                                        onPhotoClick = { viewerPhotoId = it.id }
                                    )
                                }
                                else -> {
                                    AlbumsGrid(
                                        albums = albumGroups,
                                        onAlbumClick = { selectedAlbumTitle = it.title }
                                    )
                                }
                            }
                        }

                        val mainActions = buildList {
                            if (selectedTab == 1 && activeAlbum != null) {
                                add(
                                    W10mCommandAction(
                                        label = "Álbuns",
                                        icon = Icons.AutoMirrored.Filled.ArrowBack,
                                        onClick = { selectedAlbumTitle = null }
                                    )
                                )
                            }
                            add(
                                W10mCommandAction(
                                    label = "Atualizar",
                                    icon = Icons.Filled.Refresh,
                                    onClick = { refreshTrigger++ }
                                )
                            )
                        }

                        W10mCommandBar(actions = mainActions)
                    }

                    if (activeViewerPhoto != null) {
                        FullScreenPhotoViewer(
                            photo = activeViewerPhoto,
                            hasPrev = viewerIndex > 0,
                            hasNext = viewerIndex in 0 until (viewerList.size - 1),
                            showInfo = showViewerInfo,
                            onPrev = {
                                if (viewerIndex > 0) {
                                    viewerPhotoId = viewerList[viewerIndex - 1].id
                                }
                            },
                            onNext = {
                                if (viewerIndex < viewerList.size - 1) {
                                    viewerPhotoId = viewerList[viewerIndex + 1].id
                                }
                            },
                            onToggleInfo = { showViewerInfo = !showViewerInfo },
                            onShare = { sharePhoto(this@PhotosActivity, activeViewerPhoto) },
                            onClose = {
                                viewerPhotoId = null
                                showViewerInfo = false
                            }
                        )
                    }
                }
            }
        }
    }
}

@Composable
private fun PhotosPermissionBanner(onGrantClick: () -> Unit) {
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
            imageVector = Icons.Filled.PhotoLibrary,
            contentDescription = null,
            tint = MaterialTheme.colorScheme.primary,
            modifier = Modifier.size(20.dp)
        )
        Column(modifier = Modifier.weight(1f)) {
            Text(
                text = "Permitir acesso às fotos",
                style = MaterialTheme.typography.titleMedium,
                color = MaterialTheme.colorScheme.onSurface
            )
            Text(
                text = "Toque para carregar sua coleção e álbuns do MediaStore.",
                style = MaterialTheme.typography.bodyMedium,
                color = MaterialTheme.colorScheme.onSurfaceVariant
            )
        }
    }
}

@Composable
private fun CollectionGrid(
    groups: List<PhotoGroup>,
    onPhotoClick: (PhotoItem) -> Unit
) {
    LazyVerticalGrid(
        columns = GridCells.Fixed(3),
        modifier = Modifier.fillMaxSize(),
        contentPadding = PaddingValues(8.dp),
        horizontalArrangement = Arrangement.spacedBy(2.dp),
        verticalArrangement = Arrangement.spacedBy(2.dp)
    ) {
        groups.forEach { group ->
            item(
                key = "header_${group.title}",
                span = { GridItemSpan(maxLineSpan) }
            ) {
                Text(
                    text = group.title,
                    style = MaterialTheme.typography.titleMedium,
                    color = MaterialTheme.colorScheme.primary,
                    modifier = Modifier.padding(top = 12.dp, bottom = 6.dp, start = 4.dp)
                )
            }
            items(group.items, key = { it.id }) { photo ->
                PhotoSquareTile(
                    photo = photo,
                    onClick = { onPhotoClick(photo) }
                )
            }
        }
    }
}

@Composable
private fun AlbumsGrid(
    albums: List<PhotoGroup>,
    onAlbumClick: (PhotoGroup) -> Unit
) {
    LazyVerticalGrid(
        columns = GridCells.Fixed(2),
        modifier = Modifier.fillMaxSize(),
        contentPadding = PaddingValues(12.dp),
        horizontalArrangement = Arrangement.spacedBy(8.dp),
        verticalArrangement = Arrangement.spacedBy(8.dp)
    ) {
        items(albums, key = { it.title }) { album ->
            val cover = album.items.firstOrNull()
            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(MaterialTheme.colorScheme.surface)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .clickable { onAlbumClick(album) }
            ) {
                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .aspectRatio(1f)
                        .background(MaterialTheme.colorScheme.background)
                ) {
                    if (cover != null) {
                        PhotoThumbnailImage(
                            contentUri = cover.contentUri,
                            contentDescription = album.title,
                            modifier = Modifier.fillMaxSize()
                        )
                    }
                }
                Column(modifier = Modifier.padding(10.dp)) {
                    Text(
                        text = album.title,
                        style = MaterialTheme.typography.titleMedium,
                        color = MaterialTheme.colorScheme.onSurface,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                    Text(
                        text = String.format(Locale.US, "%d fotos", album.items.size),
                        style = MaterialTheme.typography.bodyMedium,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
            }
        }
    }
}

@Composable
private fun AlbumDetailGrid(
    album: PhotoGroup,
    onPhotoClick: (PhotoItem) -> Unit
) {
    LazyVerticalGrid(
        columns = GridCells.Fixed(3),
        modifier = Modifier.fillMaxSize(),
        contentPadding = PaddingValues(8.dp),
        horizontalArrangement = Arrangement.spacedBy(2.dp),
        verticalArrangement = Arrangement.spacedBy(2.dp)
    ) {
        item(span = { GridItemSpan(maxLineSpan) }) {
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(horizontal = 4.dp, vertical = 10.dp),
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.SpaceBetween
            ) {
                Text(
                    text = album.title,
                    style = MaterialTheme.typography.titleLarge,
                    color = MaterialTheme.colorScheme.onBackground,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis,
                    modifier = Modifier.weight(1f)
                )
                Text(
                    text = String.format(Locale.US, "%d", album.items.size),
                    style = MaterialTheme.typography.labelMedium,
                    color = MaterialTheme.colorScheme.primary
                )
            }
        }
        items(album.items, key = { it.id }) { photo ->
            PhotoSquareTile(
                photo = photo,
                onClick = { onPhotoClick(photo) }
            )
        }
    }
}

@Composable
private fun PhotoSquareTile(
    photo: PhotoItem,
    onClick: () -> Unit
) {
    Box(
        modifier = Modifier
            .fillMaxWidth()
            .aspectRatio(1f)
            .background(MaterialTheme.colorScheme.surface)
            .border(1.dp, MaterialTheme.colorScheme.outline)
            .clickable { onClick() }
    ) {
        PhotoThumbnailImage(
            contentUri = photo.contentUri,
            contentDescription = photo.displayName,
            modifier = Modifier.fillMaxSize()
        )
    }
}

@Composable
private fun PhotoThumbnailImage(
    contentUri: String,
    contentDescription: String,
    modifier: Modifier = Modifier
) {
    val context = LocalContext.current
    var bitmap by remember(contentUri) { mutableStateOf(thumbnailCache.get(contentUri)) }

    LaunchedEffect(contentUri) {
        if (bitmap == null) {
            val loaded = withContext(Dispatchers.IO) {
                decodeThumbnail(context, contentUri)
            }
            if (loaded != null) {
                thumbnailCache.put(contentUri, loaded)
                bitmap = loaded
            }
        }
    }

    val current = bitmap
    if (current != null) {
        Image(
            bitmap = current,
            contentDescription = contentDescription,
            contentScale = ContentScale.Crop,
            modifier = modifier
        )
    } else {
        Box(
            modifier = modifier.background(MaterialTheme.colorScheme.surface),
            contentAlignment = Alignment.Center
        ) {
            Icon(
                imageVector = Icons.Filled.PhotoLibrary,
                contentDescription = null,
                tint = MaterialTheme.colorScheme.onSurfaceVariant,
                modifier = Modifier.size(20.dp)
            )
        }
    }
}

@Composable
private fun FullScreenPhotoViewer(
    photo: PhotoItem,
    hasPrev: Boolean,
    hasNext: Boolean,
    showInfo: Boolean,
    onPrev: () -> Unit,
    onNext: () -> Unit,
    onToggleInfo: () -> Unit,
    onShare: () -> Unit,
    onClose: () -> Unit
) {
    val context = LocalContext.current
    var fullBitmap by remember(photo.contentUri) { mutableStateOf<ImageBitmap?>(null) }

    LaunchedEffect(photo.contentUri) {
        fullBitmap = withContext(Dispatchers.IO) {
            decodeFullImage(context, photo.contentUri)
        }
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(Color.Black)
    ) {
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .background(Color(0xFF1F1F1F))
                .padding(horizontal = 16.dp, vertical = 12.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Column(modifier = Modifier.weight(1f)) {
                Text(
                    text = photo.displayName,
                    style = MaterialTheme.typography.titleMedium,
                    color = Color.White,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis
                )
                Text(
                    text = "${photo.bucketName.ifBlank { "Outros" }} · ${formatPhotoDate(photo.dateTakenMs)}",
                    style = MaterialTheme.typography.bodyMedium,
                    color = Color(0xFFA6A6A6),
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis
                )
            }
        }

        HorizontalDivider(thickness = 1.dp, color = Color(0xFF333333))

        Box(
            modifier = Modifier
                .weight(1f)
                .fillMaxWidth()
                .background(Color.Black),
            contentAlignment = Alignment.Center
        ) {
            val loaded = fullBitmap ?: thumbnailCache.get(photo.contentUri)
            if (loaded != null) {
                Image(
                    bitmap = loaded,
                    contentDescription = photo.displayName,
                    contentScale = ContentScale.Fit,
                    modifier = Modifier.fillMaxSize()
                )
            } else {
                Text(
                    text = "Carregando imagem...",
                    style = MaterialTheme.typography.bodyLarge,
                    color = Color(0xFFA6A6A6)
                )
            }

            if (hasPrev) {
                Box(
                    modifier = Modifier
                        .align(Alignment.CenterStart)
                        .padding(start = 8.dp)
                        .size(44.dp)
                        .background(Color(0xAA1F1F1F))
                        .border(1.dp, Color(0xFF333333))
                        .clickable { onPrev() },
                    contentAlignment = Alignment.Center
                ) {
                    Icon(
                        imageVector = Icons.AutoMirrored.Filled.KeyboardArrowLeft,
                        contentDescription = "Anterior",
                        tint = Color.White
                    )
                }
            }

            if (hasNext) {
                Box(
                    modifier = Modifier
                        .align(Alignment.CenterEnd)
                        .padding(end = 8.dp)
                        .size(44.dp)
                        .background(Color(0xAA1F1F1F))
                        .border(1.dp, Color(0xFF333333))
                        .clickable { onNext() },
                    contentAlignment = Alignment.Center
                ) {
                    Icon(
                        imageVector = Icons.AutoMirrored.Filled.KeyboardArrowRight,
                        contentDescription = "Próxima",
                        tint = Color.White
                    )
                }
            }
        }

        if (showInfo) {
            HorizontalDivider(thickness = 1.dp, color = Color(0xFF333333))
            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(Color(0xFF1F1F1F))
                    .padding(horizontal = 16.dp, vertical = 10.dp),
                verticalArrangement = Arrangement.spacedBy(4.dp)
            ) {
                Text(
                    text = "INFORMAÇÕES",
                    style = MaterialTheme.typography.labelMedium,
                    color = MaterialTheme.colorScheme.primary
                )
                Text(
                    text = "Arquivo: ${photo.displayName}",
                    style = MaterialTheme.typography.bodyMedium,
                    color = Color.White
                )
                Text(
                    text = "Álbum: ${photo.bucketName.ifBlank { "Outros" }}",
                    style = MaterialTheme.typography.bodyMedium,
                    color = Color(0xFFA6A6A6)
                )
                Text(
                    text = "Data: ${formatPhotoDate(photo.dateTakenMs)}",
                    style = MaterialTheme.typography.bodyMedium,
                    color = Color(0xFFA6A6A6)
                )
            }
        }

        W10mCommandBar(
            actions = listOf(
                W10mCommandAction(
                    label = "Compartilhar",
                    icon = Icons.Filled.Share,
                    onClick = onShare
                ),
                W10mCommandAction(
                    label = "Detalhes",
                    icon = Icons.Filled.Info,
                    onClick = onToggleInfo
                ),
                W10mCommandAction(
                    label = "Fechar",
                    icon = Icons.Filled.Close,
                    onClick = onClose
                )
            )
        )
    }
}

private fun loadPhotosFromMediaStore(context: Context): List<PhotoItem> {
    val result = mutableListOf<PhotoItem>()
    val projection = arrayOf(
        MediaStore.Images.Media._ID,
        MediaStore.Images.Media.DISPLAY_NAME,
        MediaStore.Images.Media.BUCKET_DISPLAY_NAME,
        MediaStore.Images.Media.DATE_TAKEN,
        MediaStore.Images.Media.DATE_ADDED
    )
    val sortOrder = "${MediaStore.Images.Media.DATE_TAKEN} DESC, ${MediaStore.Images.Media.DATE_ADDED} DESC"
    return try {
        context.contentResolver.query(
            MediaStore.Images.Media.EXTERNAL_CONTENT_URI,
            projection,
            null,
            null,
            sortOrder
        )?.use { cursor ->
            val idCol = cursor.getColumnIndexOrThrow(MediaStore.Images.Media._ID)
            val nameCol = cursor.getColumnIndexOrThrow(MediaStore.Images.Media.DISPLAY_NAME)
            val bucketCol = cursor.getColumnIndexOrThrow(MediaStore.Images.Media.BUCKET_DISPLAY_NAME)
            val dateTakenCol = cursor.getColumnIndexOrThrow(MediaStore.Images.Media.DATE_TAKEN)
            val dateAddedCol = cursor.getColumnIndexOrThrow(MediaStore.Images.Media.DATE_ADDED)

            while (cursor.moveToNext()) {
                val id = cursor.getLong(idCol)
                val name = cursor.getString(nameCol) ?: "IMG_$id"
                val bucket = cursor.getString(bucketCol) ?: "Outros"
                val dateTaken = cursor.getLong(dateTakenCol)
                val dateAddedSec = cursor.getLong(dateAddedCol)
                val effectiveDateMs = if (dateTaken > 0L) dateTaken else dateAddedSec * 1000L
                val uri = ContentUris.withAppendedId(
                    MediaStore.Images.Media.EXTERNAL_CONTENT_URI,
                    id
                ).toString()

                result.add(
                    PhotoItem(
                        id = id,
                        displayName = name,
                        bucketName = bucket,
                        dateTakenMs = effectiveDateMs,
                        contentUri = uri
                    )
                )
            }
        }
        result
    } catch (_: SecurityException) {
        emptyList()
    }
}

private fun decodeThumbnail(context: Context, contentUri: String): ImageBitmap? {
    return runCatching {
        val uri = Uri.parse(contentUri)
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
            context.contentResolver.loadThumbnail(uri, Size(256, 256), null).asImageBitmap()
        } else {
            decodeSampledBitmap(context, uri, maxDim = 256)
        }
    }.getOrNull()
}

private fun decodeFullImage(context: Context, contentUri: String): ImageBitmap? {
    return runCatching {
        decodeSampledBitmap(context, Uri.parse(contentUri), maxDim = 1600)
    }.getOrNull()
}

private fun decodeSampledBitmap(context: Context, uri: Uri, maxDim: Int): ImageBitmap? {
    val bounds = BitmapFactory.Options().apply { inJustDecodeBounds = true }
    context.contentResolver.openInputStream(uri)?.use { stream ->
        BitmapFactory.decodeStream(stream, null, bounds)
    }
    if (bounds.outWidth <= 0 || bounds.outHeight <= 0) return null

    var sampleSize = 1
    while (bounds.outWidth / sampleSize > maxDim || bounds.outHeight / sampleSize > maxDim) {
        sampleSize *= 2
    }

    val opts = BitmapFactory.Options().apply { inSampleSize = sampleSize }
    return context.contentResolver.openInputStream(uri)?.use { stream ->
        BitmapFactory.decodeStream(stream, null, opts)?.asImageBitmap()
    }
}

private fun sharePhoto(context: Context, photo: PhotoItem) {
    val intent = Intent(Intent.ACTION_SEND).apply {
        type = "image/*"
        putExtra(Intent.EXTRA_STREAM, Uri.parse(photo.contentUri))
        addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
    }
    runCatching {
        context.startActivity(Intent.createChooser(intent, "Compartilhar foto"))
    }
}

private fun formatPhotoDate(epochMs: Long): String {
    if (epochMs <= 0L) return "--"
    return Instant.ofEpochMilli(epochMs)
        .atZone(ZoneId.systemDefault())
        .format(PHOTO_DATE_FORMATTER)
}

private fun requiredPhotosPermission(): String {
    return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
        Manifest.permission.READ_MEDIA_IMAGES
    } else {
        Manifest.permission.READ_EXTERNAL_STORAGE
    }
}

private fun checkPhotosPermission(context: Context): Boolean {
    return ContextCompat.checkSelfPermission(
        context,
        requiredPhotosPermission()
    ) == PackageManager.PERMISSION_GRANTED
}
