package com.wp.launcher.ui.home

import android.graphics.Bitmap
import android.graphics.Canvas
import android.graphics.drawable.BitmapDrawable
import android.graphics.drawable.Drawable
import androidx.compose.animation.core.Animatable
import androidx.compose.animation.core.Spring
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.spring
import androidx.compose.animation.core.tween
import androidx.compose.foundation.ExperimentalFoundationApi
import androidx.compose.foundation.Image
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.combinedClickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.interaction.collectIsPressedAsState
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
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
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.produceState
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.ImageBitmap
import androidx.compose.ui.graphics.asImageBitmap
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.LocalDensity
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
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

private val defaultPeopleInitials = listOf("A", "B", "C", "D", "E", "L", "M", "P", "R")

fun peopleMosaicInitials(names: List<String>): List<String> {
    val extracted = names
        .mapNotNull { it.trim().firstOrNull()?.uppercaseChar()?.toString() }
        .filter { it.isNotBlank() }
    if (extracted.isEmpty()) return defaultPeopleInitials
    return List(9) { idx -> extracted[idx % extracted.size] }
}

@OptIn(ExperimentalFoundationApi::class)
@Composable
fun LiveTileCard(
    tile: TileItem,
    tileIndex: Int,
    notification: TileNotificationState?,
    weather: WeatherForecast?,
    nextAlarm: String?,
    hubMetrics: LiveHubMetrics,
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
    val density = LocalDensity.current.density
    val context = LocalContext.current
    val interactionSource = remember { MutableInteractionSource() }
    val isPressed by interactionSource.collectIsPressedAsState()

    // Staggered Turnstile entrance animation (classic Windows Phone)
    val entranceRotationY = remember(tile.id) { Animatable(-55f) }
    val entranceAlpha = remember(tile.id) { Animatable(0f) }
    LaunchedEffect(tile.id) {
        delay((tileIndex * 45L).coerceAtMost(360L))
        launch {
            entranceAlpha.animateTo(1f, animationSpec = tween(220))
        }
        entranceRotationY.animateTo(
            targetValue = 0f,
            animationSpec = spring(dampingRatio = 0.78f, stiffness = Spring.StiffnessMediumLow)
        )
    }

    // 3D Tilt effect on press
    val pressScale by animateFloatAsState(
        targetValue = if (isPressed) 0.94f else 1f,
        animationSpec = spring(dampingRatio = 0.65f, stiffness = Spring.StiffnessMedium),
        label = "tile_press_scale"
    )
    val pressTiltX by animateFloatAsState(
        targetValue = if (isPressed) -6f else 0f,
        animationSpec = spring(dampingRatio = 0.7f, stiffness = Spring.StiffnessMedium),
        label = "tile_press_tilt_x"
    )
    val pressTiltY by animateFloatAsState(
        targetValue = if (isPressed) 5f else 0f,
        animationSpec = spring(dampingRatio = 0.7f, stiffness = Spring.StiffnessMedium),
        label = "tile_press_tilt_y"
    )

    // Clock ticker for Clock tile
    var nowMillis by remember { mutableStateOf(System.currentTimeMillis()) }
    LaunchedEffect(tile.kind) {
        if (tile.kind == TileKind.CLOCK) {
            while (true) {
                nowMillis = System.currentTimeMillis()
                delay(15_000L)
            }
        }
    }

    // Load real app icon for APP tiles
    val appIconBitmap by produceState<ImageBitmap?>(initialValue = null, tile.packageName) {
        value = if (tile.kind == TileKind.APP && !tile.packageName.isNullOrBlank()) {
            withContext(Dispatchers.IO) {
                runCatching {
                    drawableToImageBitmap(context.packageManager.getApplicationIcon(tile.packageName))
                }.getOrNull()
            }
        } else {
            null
        }
    }

    val backFaceContent = resolveBackFaceContent(tile, notification, weather, nextAlarm, hubMetrics)
    var showBackFace by remember(tile.id) { mutableStateOf(false) }

    LaunchedEffect(tile.id, backFaceContent, isEditing) {
        if (backFaceContent == null || tile.size == TileSize.SMALL || isEditing) {
            showBackFace = false
        } else {
            val baseDelay = 3800L + (tile.id.hashCode().and(0x3) * 900L)
            while (true) {
                delay(baseDelay)
                showBackFace = !showBackFace
            }
        }
    }

    // Real 3D Flip along X axis (0f -> 180f)
    val flipRotationX by animateFloatAsState(
        targetValue = if (showBackFace && !isEditing && backFaceContent != null) 180f else 0f,
        animationSpec = spring(dampingRatio = 0.82f, stiffness = Spring.StiffnessVeryLow),
        label = "tile_3d_flip"
    )
    val showingBackHalf = flipRotationX > 90f

    val borderModifier = if (isEditing) {
        Modifier.border(2.dp, Color.White)
    } else {
        Modifier
    }

    Box(
        modifier = modifier
            .graphicsLayer {
                cameraDistance = 14f * density
                alpha = entranceAlpha.value
                scaleX = pressScale
                scaleY = pressScale
                rotationY = entranceRotationY.value + pressTiltY
                rotationX = flipRotationX + pressTiltX
            }
            .then(borderModifier)
            .background(palette.tileContainer)
            .combinedClickable(
                interactionSource = interactionSource,
                indication = null,
                onClick = onClick,
                onLongClick = onLongClick
            )
    ) {
        // Flip back-face content upright when rotationX > 90
        Box(
            modifier = Modifier
                .fillMaxSize()
                .graphicsLayer {
                    rotationX = if (showingBackHalf) 180f else 0f
                }
                .padding(if (tile.size == TileSize.SMALL) 6.dp else 12.dp)
        ) {
            if (showingBackHalf && backFaceContent != null) {
                BackFaceLayout(tile = tile, content = backFaceContent)
            } else {
                FrontFaceLayout(
                    tile = tile,
                    notification = notification,
                    weather = weather,
                    nowMillis = nowMillis,
                    hubMetrics = hubMetrics,
                    appIconBitmap = appIconBitmap
                )
            }
        }

        if (isEditing) {
            TileEditControls(
                size = tile.size,
                onCycleSize = onCycleSize,
                onMoveUp = onMoveUp,
                onMoveDown = onMoveDown,
                onUnpin = onUnpin
            )
        }
    }
}

@Composable
private fun FrontFaceLayout(
    tile: TileItem,
    notification: TileNotificationState?,
    weather: WeatherForecast?,
    nowMillis: Long,
    hubMetrics: LiveHubMetrics,
    appIconBitmap: ImageBitmap?
) {
    when {
        tile.kind == TileKind.PEOPLE && tile.size != TileSize.SMALL -> {
            PeopleMosaicFront(
                label = tile.label,
                initials = peopleMosaicInitials(hubMetrics.contactNames)
            )
        }
        tile.kind == TileKind.WEATHER && weather != null && tile.size != TileSize.SMALL -> {
            WeatherFront(tile = tile, weather = weather)
        }
        tile.kind == TileKind.CLOCK && tile.size != TileSize.SMALL -> {
            ClockFront(tile = tile, nowMillis = nowMillis)
        }
        else -> {
            val badgeCount = when {
                notification != null && notification.count > 0 -> notification.count
                tile.kind == TileKind.PHONE && hubMetrics.missedCallsCount > 0 -> hubMetrics.missedCallsCount
                else -> 0
            }
            Box(modifier = Modifier.fillMaxSize()) {
                if (appIconBitmap != null) {
                    Image(
                        bitmap = appIconBitmap,
                        contentDescription = tile.label,
                        modifier = Modifier
                            .size(if (tile.size == TileSize.SMALL) 32.dp else 48.dp)
                            .align(Alignment.Center)
                    )
                } else {
                    Icon(
                        imageVector = iconForTile(tile.kind),
                        contentDescription = tile.label,
                        tint = Color.White,
                        modifier = Modifier
                            .size(if (tile.size == TileSize.SMALL) 28.dp else 46.dp)
                            .align(Alignment.Center)
                    )
                }

                if (badgeCount > 0) {
                    Text(
                        text = badgeCount.toString(),
                        color = Color.White,
                        fontSize = if (tile.size == TileSize.SMALL) 14.sp else 20.sp,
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
}

@Composable
private fun PeopleMosaicFront(label: String, initials: List<String>) {
    var activeFlipCell by remember { mutableIntStateOf(0) }
    LaunchedEffect(Unit) {
        while (true) {
            delay(1800L)
            activeFlipCell = (activeFlipCell + 2) % 9
        }
    }

    Box(modifier = Modifier.fillMaxSize()) {
        Column(
            modifier = Modifier
                .fillMaxSize()
                .padding(bottom = 18.dp),
            verticalArrangement = Arrangement.spacedBy(3.dp)
        ) {
            for (r in 0 until 3) {
                Row(
                    modifier = Modifier
                        .weight(1f)
                        .fillMaxWidth(),
                    horizontalArrangement = Arrangement.spacedBy(3.dp)
                ) {
                    for (c in 0 until 3) {
                        val idx = r * 3 + c
                        val highlighted = idx == activeFlipCell
                        val cellRot by animateFloatAsState(
                            targetValue = if (highlighted) 360f else 0f,
                            animationSpec = tween(550),
                            label = "mosaic_cell_$idx"
                        )
                        val shadeAlpha = when {
                            highlighted -> 0.38f
                            (r + c) % 2 == 0 -> 0.18f
                            else -> 0.28f
                        }
                        Box(
                            modifier = Modifier
                                .weight(1f)
                                .fillMaxHeight()
                                .graphicsLayer { rotationY = cellRot }
                                .background(Color.White.copy(alpha = shadeAlpha)),
                            contentAlignment = Alignment.Center
                        ) {
                            Text(
                                text = initials[idx],
                                color = Color.White,
                                fontSize = 13.sp,
                                fontWeight = FontWeight.Light
                            )
                        }
                    }
                }
            }
        }
        Text(
            text = label,
            color = Color.White,
            fontSize = 13.sp,
            maxLines = 1,
            modifier = Modifier.align(Alignment.BottomStart)
        )
    }
}

@Composable
private fun WeatherFront(tile: TileItem, weather: WeatherForecast) {
    val today = weather.dailyMinMax.firstOrNull()
    Box(modifier = Modifier.fillMaxSize()) {
        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.SpaceBetween,
            verticalAlignment = Alignment.Top
        ) {
            Column(modifier = Modifier.weight(1f)) {
                Text(
                    text = "${weather.currentTempC.toInt()}°",
                    color = Color.White,
                    fontSize = if (tile.size == TileSize.WIDE) 44.sp else 34.sp,
                    fontWeight = FontWeight.ExtraLight
                )
                Text(
                    text = weather.conditionLabel,
                    color = Color.White.copy(alpha = 0.92f),
                    fontSize = 14.sp,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis
                )
                if (today != null) {
                    Text(
                        text = "${today.minTempC.toInt()}° / ${today.maxTempC.toInt()}°",
                        color = Color.White.copy(alpha = 0.78f),
                        fontSize = 12.sp
                    )
                }
            }
            Icon(
                imageVector = Icons.Default.WbSunny,
                contentDescription = null,
                tint = Color.White.copy(alpha = 0.9f),
                modifier = Modifier.size(if (tile.size == TileSize.WIDE) 48.dp else 32.dp)
            )
        }

        Text(
            text = weather.cityName,
            color = Color.White,
            fontSize = 13.sp,
            maxLines = 1,
            overflow = TextOverflow.Ellipsis,
            modifier = Modifier.align(Alignment.BottomStart)
        )
    }
}

@Composable
private fun ClockFront(tile: TileItem, nowMillis: Long) {
    val timeText = SimpleDateFormat("HH:mm", Locale.getDefault()).format(Date(nowMillis))
    val dateText = SimpleDateFormat("EEE, dd MMM", Locale("pt", "BR")).format(Date(nowMillis))
    Box(modifier = Modifier.fillMaxSize()) {
        Column(modifier = Modifier.align(Alignment.TopStart)) {
            Text(
                text = timeText,
                color = Color.White,
                fontSize = if (tile.size == TileSize.WIDE) 44.sp else 32.sp,
                fontWeight = FontWeight.ExtraLight
            )
            Text(
                text = dateText,
                color = Color.White.copy(alpha = 0.88f),
                fontSize = 13.sp,
                maxLines = 1
            )
        }
        Text(
            text = tile.label,
            color = Color.White,
            fontSize = 13.sp,
            modifier = Modifier.align(Alignment.BottomStart)
        )
    }
}

@Composable
private fun BackFaceLayout(tile: TileItem, content: BackFaceContent) {
    Column(
        modifier = Modifier.fillMaxSize(),
        verticalArrangement = Arrangement.SpaceBetween
    ) {
        Column {
            Text(
                text = content.headline,
                color = Color.White,
                fontSize = if (tile.size == TileSize.WIDE) 20.sp else 16.sp,
                fontWeight = FontWeight.Light,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
            if (!content.line1.isNullOrBlank()) {
                Spacer(modifier = Modifier.height(4.dp))
                Text(
                    text = content.line1,
                    color = Color.White.copy(alpha = 0.9f),
                    fontSize = 13.sp,
                    maxLines = 2,
                    overflow = TextOverflow.Ellipsis
                )
            }
            if (!content.line2.isNullOrBlank()) {
                Spacer(modifier = Modifier.height(2.dp))
                Text(
                    text = content.line2,
                    color = Color.White.copy(alpha = 0.78f),
                    fontSize = 12.sp,
                    maxLines = 1,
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
}

@Composable
private fun TileEditControls(
    size: TileSize,
    onCycleSize: () -> Unit,
    onMoveUp: () -> Unit,
    onMoveDown: () -> Unit,
    onUnpin: () -> Unit
) {
    if (size == TileSize.SMALL) {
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

private data class BackFaceContent(
    val headline: String,
    val line1: String?,
    val line2: String? = null
)

private fun resolveBackFaceContent(
    tile: TileItem,
    notification: TileNotificationState?,
    weather: WeatherForecast?,
    nextAlarm: String?,
    hubMetrics: LiveHubMetrics
): BackFaceContent? {
    if (notification != null && notification.count > 0) {
        val headline = notification.latestTitle?.takeIf { it.isNotBlank() } ?: "${notification.count} notificações"
        return BackFaceContent(headline = headline, line1 = notification.latestText)
    }
    return when (tile.kind) {
        TileKind.WEATHER -> weather?.let { w ->
            val tomorrow = w.dailyMinMax.getOrNull(1)
            val dayAfter = w.dailyMinMax.getOrNull(2)
            if (tomorrow != null) {
                BackFaceContent(
                    headline = "próximos dias",
                    line1 = "${tomorrow.dateIso.takeLast(5)}: ${tomorrow.minTempC.toInt()}°/${tomorrow.maxTempC.toInt()}° · ${tomorrow.conditionLabel}",
                    line2 = dayAfter?.let { "${it.dateIso.takeLast(5)}: ${it.minTempC.toInt()}°/${it.maxTempC.toInt()}° · ${it.conditionLabel}" }
                )
            } else {
                null
            }
        }
        TileKind.CLOCK -> BackFaceContent(
            headline = "próximo alarme",
            line1 = nextAlarm ?: "nenhum alarme ativo"
        )
        TileKind.PHONE -> if (hubMetrics.missedCallsCount > 0) {
            BackFaceContent(
                headline = "${hubMetrics.missedCallsCount} perdida(s)",
                line1 = hubMetrics.lastMissedCaller
            )
        } else {
            null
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

private fun drawableToImageBitmap(drawable: Drawable): ImageBitmap {
    if (drawable is BitmapDrawable && drawable.bitmap != null) {
        return drawable.bitmap.asImageBitmap()
    }
    val width = drawable.intrinsicWidth.coerceIn(64, 192)
    val height = drawable.intrinsicHeight.coerceIn(64, 192)
    val bitmap = Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888)
    val canvas = Canvas(bitmap)
    drawable.setBounds(0, 0, canvas.width, canvas.height)
    drawable.draw(canvas)
    return bitmap.asImageBitmap()
}
