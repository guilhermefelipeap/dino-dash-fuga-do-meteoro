package com.wp.launcher.ui.home

import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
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
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowForward
import androidx.compose.material3.Icon
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.wp.launcher.domain.TileGridPacker
import com.wp.launcher.model.TileItem
import com.wp.launcher.ui.theme.LocalMetroPalette

@Composable
fun StartScreen(
    uiState: LauncherUiState,
    onTileClick: (TileItem) -> Unit,
    onTileLongClick: (TileItem) -> Unit,
    onCycleSize: (String) -> Unit,
    onMoveTile: (String, Int) -> Unit,
    onUnpinTile: (String) -> Unit,
    onClearEditing: () -> Unit,
    onGoToAppList: () -> Unit,
    modifier: Modifier = Modifier
) {
    val palette = LocalMetroPalette.current
    val scrollState = rememberScrollState()

    Column(
        modifier = modifier
            .fillMaxSize()
            .verticalScroll(scrollState)
            .padding(horizontal = 16.dp, vertical = 20.dp)
            .clickable(enabled = uiState.editingTileId != null, onClick = onClearEditing)
    ) {
        BoxWithConstraints(modifier = Modifier.fillMaxWidth()) {
            val spacing = 8.dp
            val unitSize = (maxWidth - spacing * (TileGridPacker.GRID_COLUMNS - 1)) / TileGridPacker.GRID_COLUMNS
            val maxRows = (uiState.tiles.maxOfOrNull { it.row + it.size.rows } ?: 4).coerceAtLeast(1)
            val totalHeight = unitSize * maxRows + spacing * (maxRows - 1)

            Box(
                modifier = Modifier
                    .fillMaxWidth()
                    .height(totalHeight)
            ) {
                uiState.tiles.forEach { tile ->
                    val width = unitSize * tile.size.cols + spacing * (tile.size.cols - 1)
                    val height = unitSize * tile.size.rows + spacing * (tile.size.rows - 1)
                    val xOffset = (unitSize + spacing) * tile.col
                    val yOffset = (unitSize + spacing) * tile.row

                    LiveTileCard(
                        tile = tile,
                        notification = tile.packageName?.let { uiState.notifications[it] },
                        weather = uiState.weather,
                        nextAlarm = uiState.nextAlarm,
                        isEditing = uiState.editingTileId == tile.id,
                        onClick = { onTileClick(tile) },
                        onLongClick = { onTileLongClick(tile) },
                        onCycleSize = { onCycleSize(tile.id) },
                        onMoveUp = { onMoveTile(tile.id, -1) },
                        onMoveDown = { onMoveTile(tile.id, 1) },
                        onUnpin = { onUnpinTile(tile.id) },
                        modifier = Modifier
                            .offset(x = xOffset, y = yOffset)
                            .width(width)
                            .height(height)
                    )
                }
            }
        }

        Spacer(modifier = Modifier.height(24.dp))

        Row(
            modifier = Modifier
                .fillMaxWidth()
                .clickable(onClick = onGoToAppList)
                .padding(vertical = 8.dp),
            horizontalArrangement = Arrangement.End,
            verticalAlignment = Alignment.CenterVertically
        ) {
            Text(
                text = "todos os aplicativos",
                color = palette.onBackground,
                fontSize = 16.sp,
                fontWeight = FontWeight.Light
            )
            Spacer(modifier = Modifier.width(10.dp))
            Box(
                modifier = Modifier
                    .size(34.dp)
                    .clip(CircleShape)
                    .border(1.5.dp, palette.onBackground, CircleShape),
                contentAlignment = Alignment.Center
            ) {
                Icon(
                    imageVector = Icons.AutoMirrored.Filled.ArrowForward,
                    contentDescription = "Todos os aplicativos",
                    tint = palette.onBackground,
                    modifier = Modifier.size(18.dp)
                )
            }
        }

        Spacer(modifier = Modifier.height(24.dp))
    }
}
