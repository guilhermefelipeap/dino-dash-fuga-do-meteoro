package com.wp.launcher.ui.home

import androidx.compose.animation.AnimatedContent
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.slideInVertically
import androidx.compose.animation.slideOutVertically
import androidx.compose.animation.togetherWith
import androidx.compose.foundation.ExperimentalFoundationApi
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.combinedClickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Apps
import androidx.compose.material.icons.filled.ArrowDownward
import androidx.compose.material.icons.filled.ArrowUpward
import androidx.compose.material.icons.filled.AspectRatio
import androidx.compose.material.icons.filled.Call
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Group
import androidx.compose.material.icons.filled.Schedule
import androidx.compose.material.icons.filled.Settings
import androidx.compose.material.icons.filled.WbSunny
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.wp.launcher.data.TileNotificationState
import com.wp.launcher.data.WeatherForecast
import com.wp.launcher.model.TileItem
import com.wp.launcher.model.TileKind
import com.wp.launcher.model.TileSize
import com.wp.launcher.ui.theme.LocalMetroPalette
import kotlinx.coroutines.delay
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

@OptIn(ExperimentalFoundationApi::class)
@Composable
fun LiveTileCard(
    tile: TileItem,
    notification: TileNotificationState?,
    weather: WeatherForecast?,
    nextAlarm: String?,
    isEditing: Boolean,
    onClick: () -> Unit,
    onLongClick: () -> Unit,
    onCycleSize: () -> Unit,
    onMoveUp: () -> Unit,
    onMoveDown: () -> Unit,
    onUnpin: () -> Unit,
    modifier: Modifier = Modifier
) {
    val palette = LocalMetroPalette.current
    val liveContent = resolveLivePreview(tile, notification, weather, nextAlarm)
    var showLiveFace by remember(tile.id) { mutableStateOf(false) }

    LaunchedEffect(tile.id, liveContent) {
        if (liveContent == null || tile.size == TileSize.SMALL) {
            showLiveFace = false
        } else {
            while (true) {
                delay(4200L + (tile.id.hashCode().and(0x3) * 700L))
                showLiveFace = !showLiveFace
            }
        }
    }

    val borderModifier = if (isEditing) {
        Modifier.border(2.dp, Color.White)
    } else {
        Modifier
    }

    Box(
        modifier = modifier
            .then(borderModifier)
            .background(palette.tileContainer)
            .combinedClickable(
                onClick = onClick,
                onLongClick = onLongClick
            )
            .padding(if (tile.size == TileSize.SMALL) 8.dp else 12.dp)
    ) {
        AnimatedContent(
            targetState = showLiveFace && !isEditing && liveContent != null,
            transitionSpec = {
                (slideInVertically { it / 2 } + fadeIn()) togetherWith
                    (slideOutVertically { -it / 2 } + fadeOut())
            },
            label = "live_tile_flip"
        ) { showingLive ->
            if (showingLive && liveContent != null) {
                Column(
                    modifier = Modifier.fillMaxSize(),
                    verticalArrangement = Arrangement.SpaceBetween
                ) {
                    Column {
                        Text(
                            text = liveContent.headline,
                            color = Color.White,
                            fontSize = if (tile.size == TileSize.WIDE) 22.sp else 16.sp,
                            fontWeight = FontWeight.Light,
                            maxLines = 1,
                            overflow = TextOverflow.Ellipsis
                        )
                        if (!liveContent.body.isNullOrBlank()) {
                            Text(
                                text = liveContent.body,
                                color = Color.White.copy(alpha = 0.88f),
                                fontSize = 13.sp,
                                maxLines = 2,
                                overflow = TextOverflow.Ellipsis
                            )
                        }
                    }
                    Text(
                        text = tile.label,
                        color = Color.White.copy(alpha = 0.9f),
                        fontSize = 12.sp,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }
            } else {
                Box(modifier = Modifier.fillMaxSize()) {
                    Icon(
                        imageVector = iconForTile(tile.kind),
                        contentDescription = tile.label,
                        tint = Color.White,
                        modifier = Modifier
                            .size(if (tile.size == TileSize.SMALL) 28.dp else 44.dp)
                            .align(Alignment.Center)
                    )
                    if (notification != null && notification.count > 0) {
                        Text(
                            text = notification.count.toString(),
                            color = Color.White,
                            fontSize = if (tile.size == TileSize.SMALL) 14.sp else 18.sp,
                            fontWeight = FontWeight.Light,
                            modifier = Modifier.align(Alignment.TopEnd)
                        )
                    }
                    if (tile.size != TileSize.SMALL) {
                        Text(
                            text = tile.label,
                            color = Color.White,
                            fontSize = 13.sp,
                            maxLines = 1,
                            overflow = TextOverflow.Ellipsis,
                            modifier = Modifier.align(Alignment.BottomStart)
                        )
                    }
                }
            }
        }

        if (isEditing) {
            if (tile.size == TileSize.SMALL) {
                Column(
                    modifier = Modifier
                        .fillMaxSize()
                        .background(Color.Black.copy(alpha = 0.65f)),
                    verticalArrangement = Arrangement.SpaceBetween
                ) {
                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        horizontalArrangement = Arrangement.SpaceBetween
                    ) {
                        IconButton(onClick = onCycleSize, modifier = Modifier.size(24.dp)) {
                            Icon(Icons.Default.AspectRatio, contentDescription = "Tamanho", tint = Color.White, modifier = Modifier.size(14.dp))
                        }
                        IconButton(onClick = onUnpin, modifier = Modifier.size(24.dp)) {
                            Icon(Icons.Default.Close, contentDescription = "Desafixar", tint = Color.White, modifier = Modifier.size(14.dp))
                        }
                    }
                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        horizontalArrangement = Arrangement.SpaceBetween
                    ) {
                        IconButton(onClick = onMoveUp, modifier = Modifier.size(24.dp)) {
                            Icon(Icons.Default.ArrowUpward, contentDescription = "Subir", tint = Color.White, modifier = Modifier.size(14.dp))
                        }
                        IconButton(onClick = onMoveDown, modifier = Modifier.size(24.dp)) {
                            Icon(Icons.Default.ArrowDownward, contentDescription = "Descer", tint = Color.White, modifier = Modifier.size(14.dp))
                        }
                    }
                }
            } else {
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .align(Alignment.TopCenter)
                        .background(Color.Black.copy(alpha = 0.65f)),
                    horizontalArrangement = Arrangement.SpaceBetween
                ) {
                    IconButton(onClick = onCycleSize, modifier = Modifier.size(28.dp)) {
                        Icon(Icons.Default.AspectRatio, contentDescription = "Tamanho", tint = Color.White, modifier = Modifier.size(16.dp))
                    }
                    IconButton(onClick = onMoveUp, modifier = Modifier.size(28.dp)) {
                        Icon(Icons.Default.ArrowUpward, contentDescription = "Subir", tint = Color.White, modifier = Modifier.size(16.dp))
                    }
                    IconButton(onClick = onMoveDown, modifier = Modifier.size(28.dp)) {
                        Icon(Icons.Default.ArrowDownward, contentDescription = "Descer", tint = Color.White, modifier = Modifier.size(16.dp))
                    }
                    IconButton(onClick = onUnpin, modifier = Modifier.size(28.dp)) {
                        Icon(Icons.Default.Close, contentDescription = "Desafixar", tint = Color.White, modifier = Modifier.size(16.dp))
                    }
                }
            }
        }
    }
}

private data class LivePreviewData(val headline: String, val body: String?)

private fun resolveLivePreview(
    tile: TileItem,
    notification: TileNotificationState?,
    weather: WeatherForecast?,
    nextAlarm: String?
): LivePreviewData? {
    if (notification != null && notification.count > 0) {
        val headline = notification.latestTitle?.takeIf { it.isNotBlank() } ?: "${notification.count} notificações"
        return LivePreviewData(headline = headline, body = notification.latestText)
    }
    return when (tile.kind) {
        TileKind.WEATHER -> weather?.let {
            LivePreviewData(
                headline = "${it.currentTempC.toInt()}°C · ${it.cityName}",
                body = it.conditionLabel
            )
        }
        TileKind.CLOCK -> {
            val now = SimpleDateFormat("HH:mm", Locale.getDefault()).format(Date())
            val alarmLine = nextAlarm?.let { "Alarme: $it" } ?: "Sem alarme ativo"
            LivePreviewData(headline = now, body = alarmLine)
        }
        else -> null
    }
}

private fun iconForTile(kind: TileKind): ImageVector = when (kind) {
    TileKind.PHONE -> Icons.Default.Call
    TileKind.PEOPLE -> Icons.Default.Group
    TileKind.SETTINGS -> Icons.Default.Settings
    TileKind.CLOCK -> Icons.Default.Schedule
    TileKind.WEATHER -> Icons.Default.WbSunny
    TileKind.APP -> Icons.Default.Apps
}
