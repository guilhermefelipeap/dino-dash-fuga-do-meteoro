package com.w10m.launcher.ui

import androidx.compose.foundation.ExperimentalFoundationApi
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.combinedClickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxWithConstraints
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.offset
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.pager.HorizontalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowForward
import androidx.compose.material.icons.filled.Apps
import androidx.compose.material.icons.filled.AspectRatio
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.CreateNewFolder
import androidx.compose.material.icons.filled.DeleteOutline
import androidx.compose.material.icons.filled.Folder
import androidx.compose.material.icons.filled.PushPin
import androidx.compose.material.icons.filled.Search
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.w10m.core.theme.LocalW10mThemeState
import com.w10m.core.ui.W10mAlphabetJumpOverlay
import com.w10m.launcher.domain.AppTile
import com.w10m.launcher.domain.PlacedTile
import com.w10m.launcher.domain.TileFolder
import com.w10m.launcher.domain.TileGridEngine
import com.w10m.launcher.domain.TileItem
import com.w10m.launcher.domain.TileSize
import com.w10m.launcher.service.LiveTileData
import kotlinx.coroutines.launch

data class InstalledApp(
    val packageName: String,
    val activityName: String,
    val label: String
)

@OptIn(ExperimentalFoundationApi::class)
@Composable
fun StartScreen(
    tiles: List<TileItem>,
    installedApps: List<InstalledApp>,
    liveTiles: Map<String, LiveTileData>,
    onLaunchApp: (packageName: String, activityName: String) -> Unit,
    onOpenSearch: () -> Unit,
    onUpdateTiles: (List<TileItem>) -> Unit,
    onPinApp: (InstalledApp) -> Unit
) {
    val themeState = LocalW10mThemeState.current
    val pagerState = rememberPagerState(initialPage = 0, pageCount = { 2 })
    val scope = rememberCoroutineScope()

    var expandedFolderId by remember { mutableStateOf<String?>(null) }
    var editingTileId by remember { mutableStateOf<String?>(null) }
    var mergeSourceId by remember { mutableStateOf<String?>(null) }

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(MaterialTheme.colorScheme.background)
            .statusBarsPadding()
    ) {
        HorizontalPager(
            state = pagerState,
            modifier = Modifier.fillMaxSize()
        ) { page ->
            if (page == 0) {
                StartGridPage(
                    tiles = tiles,
                    columns = if (themeState.moreTiles) 6 else 4,
                    tileOpacity = themeState.tileOpacity,
                    liveTiles = liveTiles,
                    expandedFolderId = expandedFolderId,
                    editingTileId = editingTileId,
                    mergeSourceId = mergeSourceId,
                    onTileClick = { item ->
                        val pendingMerge = mergeSourceId
                        if (pendingMerge != null) {
                            if (pendingMerge != item.id) {
                                onUpdateTiles(
                                    TileGridEngine.createOrMergeFolder(
                                        tiles = tiles,
                                        draggedId = pendingMerge,
                                        targetId = item.id
                                    )
                                )
                            }
                            mergeSourceId = null
                            editingTileId = null
                        } else if (editingTileId != null) {
                            editingTileId = if (editingTileId == item.id) null else item.id
                        } else {
                            when (item) {
                                is AppTile -> onLaunchApp(item.packageName, item.activityName)
                                is TileFolder -> {
                                    expandedFolderId = if (expandedFolderId == item.id) null else item.id
                                }
                            }
                        }
                    },
                    onTileLongClick = { item ->
                        expandedFolderId = null
                        mergeSourceId = null
                        editingTileId = if (editingTileId == item.id) null else item.id
                    },
                    onLaunchFolderChild = { child ->
                        expandedFolderId = null
                        onLaunchApp(child.packageName, child.activityName)
                    },
                    onDismissFolder = { expandedFolderId = null },
                    onCycleSize = { id ->
                        onUpdateTiles(
                            tiles.map { tile ->
                                if (tile.id != id) {
                                    tile
                                } else {
                                    val nextSize = when (tile.size) {
                                        TileSize.SMALL -> TileSize.MEDIUM
                                        TileSize.MEDIUM -> TileSize.WIDE
                                        TileSize.WIDE -> TileSize.SMALL
                                    }
                                    when (tile) {
                                        is AppTile -> tile.copy(size = nextSize)
                                        is TileFolder -> tile.copy(size = nextSize)
                                    }
                                }
                            }
                        )
                    },
                    onStartMerge = { id ->
                        mergeSourceId = id
                    },
                    onUnpin = { id ->
                        onUpdateTiles(tiles.filterNot { it.id == id })
                        if (editingTileId == id) editingTileId = null
                        if (expandedFolderId == id) expandedFolderId = null
                    },
                    onClearEdit = {
                        editingTileId = null
                        mergeSourceId = null
                    },
                    onOpenAllApps = {
                        scope.launch { pagerState.animateScrollToPage(1) }
                    },
                    onOpenSearch = onOpenSearch
                )
            } else {
                AllAppsPage(
                    installedApps = installedApps,
                    onLaunchApp = onLaunchApp,
                    onPinApp = { app ->
                        onPinApp(app)
                        scope.launch { pagerState.animateScrollToPage(0) }
                    },
                    onOpenSearch = onOpenSearch
                )
            }
        }
    }
}

@OptIn(ExperimentalFoundationApi::class)
@Composable
private fun StartGridPage(
    tiles: List<TileItem>,
    columns: Int,
    tileOpacity: Float,
    liveTiles: Map<String, LiveTileData>,
    expandedFolderId: String?,
    editingTileId: String?,
    mergeSourceId: String?,
    onTileClick: (TileItem) -> Unit,
    onTileLongClick: (TileItem) -> Unit,
    onLaunchFolderChild: (AppTile) -> Unit,
    onDismissFolder: () -> Unit,
    onCycleSize: (String) -> Unit,
    onStartMerge: (String) -> Unit,
    onUnpin: (String) -> Unit,
    onClearEdit: () -> Unit,
    onOpenAllApps: () -> Unit,
    onOpenSearch: () -> Unit
) {
    val placedTiles = remember(tiles, columns) { TileGridEngine.pack(tiles, columns) }
    val expandedFolder = remember(tiles, expandedFolderId) {
        tiles.filterIsInstance<TileFolder>().firstOrNull { it.id == expandedFolderId }
    }
    val scrollState = rememberScrollState()
    val gap = 6.dp

    Column(
        modifier = Modifier
            .fillMaxSize()
            .verticalScroll(scrollState)
            .padding(horizontal = 12.dp, vertical = 12.dp)
    ) {
        if (mergeSourceId != null) {
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(MaterialTheme.colorScheme.surface)
                    .border(1.dp, MaterialTheme.colorScheme.primary)
                    .padding(horizontal = 12.dp, vertical = 8.dp),
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.SpaceBetween
            ) {
                Text(
                    text = "Tap another tile to create or merge folder",
                    style = MaterialTheme.typography.bodyMedium,
                    color = MaterialTheme.colorScheme.onSurface
                )
                Icon(
                    imageVector = Icons.Filled.Close,
                    contentDescription = "Cancel merge",
                    tint = MaterialTheme.colorScheme.onSurface,
                    modifier = Modifier
                        .size(20.dp)
                        .clickable { onClearEdit() }
                )
            }
            Spacer(modifier = Modifier.height(8.dp))
        } else if (editingTileId != null) {
            TileEditBar(
                onCycleSize = { onCycleSize(editingTileId) },
                onMerge = { onStartMerge(editingTileId) },
                onUnpin = { onUnpin(editingTileId) },
                onClose = onClearEdit
            )
            Spacer(modifier = Modifier.height(8.dp))
        }

        if (expandedFolder != null) {
            ExpandedFolderPanel(
                folder = expandedFolder,
                tileOpacity = tileOpacity,
                liveTiles = liveTiles,
                onLaunchChild = onLaunchFolderChild,
                onDismiss = onDismissFolder
            )
            Spacer(modifier = Modifier.height(10.dp))
        }

        BoxWithConstraints(modifier = Modifier.fillMaxWidth()) {
            val cellSize: Dp = (maxWidth - gap * (columns - 1)) / columns
            val totalRows = placedTiles.maxOfOrNull { it.row + it.item.size.rowSpan } ?: 0
            val gridHeight = if (totalRows > 0) {
                cellSize * totalRows + gap * (totalRows - 1)
            } else {
                0.dp
            }

            Box(
                modifier = Modifier
                    .fillMaxWidth()
                    .height(gridHeight)
            ) {
                placedTiles.forEach { placed ->
                    PlacedTileBox(
                        placed = placed,
                        columns = columns,
                        cellSize = cellSize,
                        gap = gap,
                        tileOpacity = tileOpacity,
                        liveTiles = liveTiles,
                        isEditing = editingTileId == placed.item.id || mergeSourceId == placed.item.id,
                        onClick = { onTileClick(placed.item) },
                        onLongClick = { onTileLongClick(placed.item) }
                    )
                }
            }
        }

        Spacer(modifier = Modifier.height(20.dp))

        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.SpaceBetween,
            verticalAlignment = Alignment.CenterVertically
        ) {
            Row(
                modifier = Modifier
                    .background(MaterialTheme.colorScheme.surface)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .clickable { onOpenSearch() }
                    .padding(horizontal = 14.dp, vertical = 10.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                Icon(
                    imageVector = Icons.Filled.Search,
                    contentDescription = "Search",
                    tint = MaterialTheme.colorScheme.onSurface,
                    modifier = Modifier.size(18.dp)
                )
                Spacer(modifier = Modifier.width(8.dp))
                Text(
                    text = "Search",
                    style = MaterialTheme.typography.bodyMedium,
                    color = MaterialTheme.colorScheme.onSurface
                )
            }

            Row(
                modifier = Modifier
                    .clickable { onOpenAllApps() }
                    .padding(horizontal = 8.dp, vertical = 10.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                Text(
                    text = "All apps",
                    style = MaterialTheme.typography.bodyLarge,
                    color = MaterialTheme.colorScheme.onBackground
                )
                Spacer(modifier = Modifier.width(6.dp))
                Icon(
                    imageVector = Icons.AutoMirrored.Filled.ArrowForward,
                    contentDescription = "All apps",
                    tint = MaterialTheme.colorScheme.onBackground,
                    modifier = Modifier.size(18.dp)
                )
            }
        }

        Spacer(modifier = Modifier.height(24.dp))
    }
}

@Composable
private fun TileEditBar(
    onCycleSize: () -> Unit,
    onMerge: () -> Unit,
    onUnpin: () -> Unit,
    onClose: () -> Unit
) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .border(1.dp, MaterialTheme.colorScheme.outline)
            .padding(horizontal = 10.dp, vertical = 8.dp),
        horizontalArrangement = Arrangement.SpaceBetween,
        verticalAlignment = Alignment.CenterVertically
    ) {
        Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
            EditActionButton(icon = Icons.Filled.AspectRatio, label = "Resize", onClick = onCycleSize)
            EditActionButton(icon = Icons.Filled.CreateNewFolder, label = "Folder", onClick = onMerge)
            EditActionButton(icon = Icons.Filled.DeleteOutline, label = "Unpin", onClick = onUnpin)
        }
        Icon(
            imageVector = Icons.Filled.Close,
            contentDescription = "Done editing",
            tint = MaterialTheme.colorScheme.onSurface,
            modifier = Modifier
                .size(20.dp)
                .clickable { onClose() }
        )
    }
}

@Composable
private fun EditActionButton(
    icon: androidx.compose.ui.graphics.vector.ImageVector,
    label: String,
    onClick: () -> Unit
) {
    Row(
        modifier = Modifier
            .clickable { onClick() }
            .padding(horizontal = 4.dp, vertical = 2.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Icon(
            imageVector = icon,
            contentDescription = label,
            tint = MaterialTheme.colorScheme.onSurface,
            modifier = Modifier.size(18.dp)
        )
        Spacer(modifier = Modifier.width(4.dp))
        Text(
            text = label,
            style = MaterialTheme.typography.labelMedium,
            color = MaterialTheme.colorScheme.onSurface
        )
    }
}

@OptIn(ExperimentalFoundationApi::class)
@Composable
private fun PlacedTileBox(
    placed: PlacedTile,
    columns: Int,
    cellSize: Dp,
    gap: Dp,
    tileOpacity: Float,
    liveTiles: Map<String, LiveTileData>,
    isEditing: Boolean,
    onClick: () -> Unit,
    onLongClick: () -> Unit
) {
    val item = placed.item
    val spanCols = item.size.colSpan.coerceAtMost(columns)
    val spanRows = item.size.rowSpan

    val width = cellSize * spanCols + gap * (spanCols - 1)
    val height = cellSize * spanRows + gap * (spanRows - 1)
    val offsetX = (cellSize + gap) * placed.col
    val offsetY = (cellSize + gap) * placed.row

    val baseAccent = when (item) {
        is AppTile -> item.accentOverrideHex?.let { Color(it) } ?: MaterialTheme.colorScheme.primary
        is TileFolder -> MaterialTheme.colorScheme.primary
    }
    val tileColor = baseAccent.copy(alpha = tileOpacity.coerceIn(0.2f, 1.0f))

    val liveInfo: LiveTileData? = when (item) {
        is AppTile -> liveTiles[item.packageName]
        is TileFolder -> {
            val childLive = item.children.mapNotNull { liveTiles[it.packageName] }
            if (childLive.isEmpty()) {
                null
            } else {
                val latest = childLive.maxByOrNull { it.updatedAtMillis }
                LiveTileData(
                    packageName = item.id,
                    count = childLive.sumOf { it.count },
                    latestTitle = latest?.latestTitle.orEmpty(),
                    latestText = latest?.latestText.orEmpty()
                )
            }
        }
    }

    val borderColor = if (isEditing) Color.White else MaterialTheme.colorScheme.outline

    Box(
        modifier = Modifier
            .offset(x = offsetX, y = offsetY)
            .size(width = width, height = height)
            .background(tileColor)
            .border(width = if (isEditing) 2.dp else 1.dp, color = borderColor)
            .combinedClickable(
                onClick = onClick,
                onLongClick = onLongClick
            )
            .padding(if (item.size == TileSize.SMALL) 6.dp else 10.dp)
    ) {
        if (liveInfo != null && liveInfo.count > 0) {
            Text(
                text = liveInfo.count.toString(),
                style = MaterialTheme.typography.labelMedium,
                color = Color.White,
                fontWeight = FontWeight.SemiBold,
                modifier = Modifier.align(Alignment.TopEnd)
            )
        }

        when (item) {
            is AppTile -> {
                if (item.size != TileSize.SMALL && liveInfo != null && liveInfo.latestTitle.isNotBlank()) {
                    Column(
                        modifier = Modifier
                            .align(Alignment.TopStart)
                            .padding(end = 20.dp)
                    ) {
                        Text(
                            text = liveInfo.latestTitle,
                            style = MaterialTheme.typography.labelMedium,
                            color = Color.White,
                            maxLines = 1,
                            overflow = TextOverflow.Ellipsis
                        )
                        if (liveInfo.latestText.isNotBlank()) {
                            Text(
                                text = liveInfo.latestText,
                                style = MaterialTheme.typography.labelSmall,
                                color = Color.White.copy(alpha = 0.85f),
                                maxLines = if (item.size == TileSize.WIDE) 2 else 1,
                                overflow = TextOverflow.Ellipsis
                            )
                        }
                    }
                } else {
                    Icon(
                        imageVector = Icons.Filled.Apps,
                        contentDescription = item.label,
                        tint = Color.White,
                        modifier = Modifier
                            .align(Alignment.Center)
                            .size(if (item.size == TileSize.SMALL) 22.dp else 32.dp)
                    )
                }

                if (item.size != TileSize.SMALL) {
                    Text(
                        text = item.label,
                        style = MaterialTheme.typography.labelMedium,
                        color = Color.White,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis,
                        modifier = Modifier.align(Alignment.BottomStart)
                    )
                }
            }

            is TileFolder -> {
                Column(
                    modifier = Modifier.fillMaxSize(),
                    verticalArrangement = Arrangement.SpaceBetween
                ) {
                    FolderMiniMosaic(children = item.children)
                    if (item.size != TileSize.SMALL) {
                        Text(
                            text = item.label,
                            style = MaterialTheme.typography.labelMedium,
                            color = Color.White,
                            maxLines = 1,
                            overflow = TextOverflow.Ellipsis
                        )
                    }
                }
            }
        }
    }
}

@Composable
private fun FolderMiniMosaic(children: List<AppTile>) {
    val preview = children.take(4)
    Column(verticalArrangement = Arrangement.spacedBy(3.dp)) {
        for (row in 0 until 2) {
            Row(horizontalArrangement = Arrangement.spacedBy(3.dp)) {
                for (col in 0 until 2) {
                    val idx = row * 2 + col
                    val child = preview.getOrNull(idx)
                    Box(
                        modifier = Modifier
                            .size(20.dp)
                            .background(
                                if (child != null) Color.White.copy(alpha = 0.25f)
                                else Color.Transparent
                            ),
                        contentAlignment = Alignment.Center
                    ) {
                        if (child != null) {
                            Text(
                                text = child.label.take(1).uppercase(),
                                fontSize = 10.sp,
                                color = Color.White,
                                fontWeight = FontWeight.SemiBold
                            )
                        }
                    }
                }
            }
        }
    }
}

@Composable
private fun ExpandedFolderPanel(
    folder: TileFolder,
    tileOpacity: Float,
    liveTiles: Map<String, LiveTileData>,
    onLaunchChild: (AppTile) -> Unit,
    onDismiss: () -> Unit
) {
    Column(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .border(1.dp, MaterialTheme.colorScheme.outline)
            .padding(12.dp)
    ) {
        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.SpaceBetween,
            verticalAlignment = Alignment.CenterVertically
        ) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Icon(
                    imageVector = Icons.Filled.Folder,
                    contentDescription = folder.label,
                    tint = MaterialTheme.colorScheme.primary,
                    modifier = Modifier.size(18.dp)
                )
                Spacer(modifier = Modifier.width(8.dp))
                Text(
                    text = folder.label,
                    style = MaterialTheme.typography.titleMedium,
                    color = MaterialTheme.colorScheme.onSurface
                )
            }
            Icon(
                imageVector = Icons.Filled.Close,
                contentDescription = "Close folder",
                tint = MaterialTheme.colorScheme.onSurface,
                modifier = Modifier
                    .size(20.dp)
                    .clickable { onDismiss() }
            )
        }

        Spacer(modifier = Modifier.height(10.dp))

        Row(
            modifier = Modifier
                .fillMaxWidth()
                .horizontalScroll(rememberScrollState()),
            horizontalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            folder.children.forEach { child ->
                val live = liveTiles[child.packageName]
                Box(
                    modifier = Modifier
                        .size(84.dp)
                        .background(MaterialTheme.colorScheme.primary.copy(alpha = tileOpacity))
                        .border(1.dp, MaterialTheme.colorScheme.outline)
                        .clickable { onLaunchChild(child) }
                        .padding(8.dp)
                ) {
                    if (live != null && live.count > 0) {
                        Text(
                            text = live.count.toString(),
                            style = MaterialTheme.typography.labelSmall,
                            color = Color.White,
                            modifier = Modifier.align(Alignment.TopEnd)
                        )
                    }
                    Text(
                        text = child.label,
                        style = MaterialTheme.typography.labelSmall,
                        color = Color.White,
                        maxLines = 2,
                        overflow = TextOverflow.Ellipsis,
                        modifier = Modifier.align(Alignment.BottomStart)
                    )
                }
            }
        }
    }
}

private sealed interface AppListRow {
    data class Header(val letter: Char) : AppListRow
    data class Entry(val app: InstalledApp) : AppListRow
}

@OptIn(ExperimentalFoundationApi::class)
@Composable
private fun AllAppsPage(
    installedApps: List<InstalledApp>,
    onLaunchApp: (packageName: String, activityName: String) -> Unit,
    onPinApp: (InstalledApp) -> Unit,
    onOpenSearch: () -> Unit
) {
    val listState = rememberLazyListState()
    val scope = rememberCoroutineScope()
    var showJumpOverlay by remember { mutableStateOf(false) }

    val grouped = remember(installedApps) {
        installedApps
            .sortedBy { it.label.lowercase() }
            .groupBy { app ->
                val first = app.label.firstOrNull()?.uppercaseChar()
                if (first != null && first in 'A'..'Z') first else '#'
            }
    }

    val rows = remember(grouped) {
        buildList {
            val orderedKeys = grouped.keys.sortedWith(
                compareBy<Char> { if (it == '#') 0 else 1 }.thenBy { it }
            )
            for (letter in orderedKeys) {
                add(AppListRow.Header(letter))
                grouped[letter].orEmpty().forEach { app ->
                    add(AppListRow.Entry(app))
                }
            }
        }
    }

    val headerIndices = remember(rows) {
        rows.mapIndexedNotNull { index, row ->
            if (row is AppListRow.Header) row.letter to index else null
        }.toMap()
    }

    Box(modifier = Modifier.fillMaxSize()) {
        Column(modifier = Modifier.fillMaxSize()) {
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(horizontal = 16.dp, vertical = 12.dp)
                    .background(MaterialTheme.colorScheme.surface)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .clickable { onOpenSearch() }
                    .padding(horizontal = 12.dp, vertical = 10.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                Icon(
                    imageVector = Icons.Filled.Search,
                    contentDescription = "Search",
                    tint = MaterialTheme.colorScheme.onSurfaceVariant,
                    modifier = Modifier.size(18.dp)
                )
                Spacer(modifier = Modifier.width(10.dp))
                Text(
                    text = "Search apps, contacts, settings…",
                    style = MaterialTheme.typography.bodyMedium,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }

            HorizontalDivider(thickness = 1.dp, color = MaterialTheme.colorScheme.outline)

            LazyColumn(
                state = listState,
                modifier = Modifier.fillMaxSize()
            ) {
                items(
                    items = rows,
                    key = { row ->
                        when (row) {
                            is AppListRow.Header -> "hdr_${row.letter}"
                            is AppListRow.Entry -> "app_${row.app.packageName}_${row.app.activityName}"
                        }
                    }
                ) { row ->
                    when (row) {
                        is AppListRow.Header -> {
                            Box(
                                modifier = Modifier
                                    .padding(start = 16.dp, top = 14.dp, bottom = 6.dp)
                                    .size(36.dp)
                                    .border(1.dp, MaterialTheme.colorScheme.primary)
                                    .clickable { showJumpOverlay = true },
                                contentAlignment = Alignment.Center
                            ) {
                                Text(
                                    text = row.letter.toString(),
                                    style = MaterialTheme.typography.titleMedium,
                                    color = MaterialTheme.colorScheme.primary
                                )
                            }
                        }

                        is AppListRow.Entry -> {
                            Row(
                                modifier = Modifier
                                    .fillMaxWidth()
                                    .combinedClickable(
                                        onClick = {
                                            onLaunchApp(row.app.packageName, row.app.activityName)
                                        },
                                        onLongClick = { onPinApp(row.app) }
                                    )
                                    .padding(horizontal = 16.dp, vertical = 8.dp),
                                verticalAlignment = Alignment.CenterVertically
                            ) {
                                Box(
                                    modifier = Modifier
                                        .size(36.dp)
                                        .background(MaterialTheme.colorScheme.primary),
                                    contentAlignment = Alignment.Center
                                ) {
                                    Text(
                                        text = row.app.label.take(1).uppercase(),
                                        style = MaterialTheme.typography.titleMedium,
                                        color = Color.White
                                    )
                                }
                                Spacer(modifier = Modifier.width(12.dp))
                                Text(
                                    text = row.app.label,
                                    style = MaterialTheme.typography.bodyLarge,
                                    color = MaterialTheme.colorScheme.onBackground,
                                    maxLines = 1,
                                    overflow = TextOverflow.Ellipsis,
                                    modifier = Modifier.weight(1f)
                                )
                                Icon(
                                    imageVector = Icons.Filled.PushPin,
                                    contentDescription = "Pin to Start",
                                    tint = MaterialTheme.colorScheme.onSurfaceVariant,
                                    modifier = Modifier
                                        .size(18.dp)
                                        .clickable { onPinApp(row.app) }
                                )
                            }
                        }
                    }
                }
            }
        }

        if (showJumpOverlay) {
            W10mAlphabetJumpOverlay(
                availableLetters = grouped.keys,
                onSelect = { letter ->
                    showJumpOverlay = false
                    headerIndices[letter]?.let { targetIdx ->
                        scope.launch { listState.scrollToItem(targetIdx) }
                    }
                },
                onDismiss = { showJumpOverlay = false }
            )
        }
    }
}
