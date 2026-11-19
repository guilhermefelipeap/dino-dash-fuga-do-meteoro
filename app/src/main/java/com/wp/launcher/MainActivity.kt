package com.wp.launcher

import android.graphics.Bitmap
import android.graphics.BitmapFactory
import android.net.Uri
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.BackHandler
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.activity.viewModels
import androidx.compose.foundation.Image
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.safeDrawingPadding
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.foundation.pager.HorizontalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.produceState
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.asImageBitmap
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.util.lerp
import com.wp.launcher.ui.home.AppListScreen
import com.wp.launcher.ui.home.LauncherViewModel
import com.wp.launcher.ui.home.StartScreen
import com.wp.launcher.ui.theme.BackgroundStyle
import com.wp.launcher.ui.theme.LocalMetroPalette
import com.wp.launcher.ui.theme.MetroTheme
import com.wp.launcher.ui.theme.calculateInSampleSize
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import kotlin.math.absoluteValue

class MainActivity : ComponentActivity() {
    private val viewModel: LauncherViewModel by viewModels()

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        setContent {
            val uiState by viewModel.uiState.collectAsState()
            MetroTheme(appearance = uiState.appearance) {
                LauncherRoot(
                    viewModel = viewModel,
                    wallpaperUri = uiState.appearance.wallpaperUri,
                    backgroundStyle = uiState.appearance.backgroundStyle,
                    immersiveMode = uiState.appearance.immersiveMode
                )
            }
        }
    }

    override fun onResume() {
        super.onResume()
        viewModel.refreshAll()
    }
}

@Composable
private fun LauncherRoot(
    viewModel: LauncherViewModel,
    wallpaperUri: String?,
    backgroundStyle: BackgroundStyle,
    immersiveMode: Boolean
) {
    val uiState by viewModel.uiState.collectAsState()
    val palette = LocalMetroPalette.current
    val pagerState = rememberPagerState(initialPage = 0, pageCount = { 2 })
    val scope = rememberCoroutineScope()
    val context = LocalContext.current

    // Keep launcher immersive: Back exits edit mode, returns from App List to Start Screen, and stays on Home
    BackHandler(enabled = true) {
        when {
            uiState.editingTileId != null -> viewModel.startEditing(null)
            pagerState.currentPage != 0 -> scope.launch { pagerState.animateScrollToPage(0) }
        }
    }

    val wallpaperBitmap by produceState<Bitmap?>(initialValue = null, wallpaperUri, backgroundStyle) {
        value = if (backgroundStyle == BackgroundStyle.WALLPAPER && !wallpaperUri.isNullOrBlank()) {
            withContext(Dispatchers.IO) {
                runCatching {
                    val uri = Uri.parse(wallpaperUri)
                    val bounds = BitmapFactory.Options().apply { inJustDecodeBounds = true }
                    context.contentResolver.openInputStream(uri)?.use { stream ->
                        BitmapFactory.decodeStream(stream, null, bounds)
                    }
                    val sample = calculateInSampleSize(
                        rawWidth = bounds.outWidth.coerceAtLeast(1),
                        rawHeight = bounds.outHeight.coerceAtLeast(1),
                        reqWidth = 1080,
                        reqHeight = 1920
                    )
                    val decodeOpts = BitmapFactory.Options().apply { inSampleSize = sample }
                    context.contentResolver.openInputStream(uri)?.use { stream ->
                        BitmapFactory.decodeStream(stream, null, decodeOpts)
                    }
                }.getOrNull()
            }
        } else {
            null
        }
    }

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(palette.background)
    ) {
        if (wallpaperBitmap != null) {
            Image(
                bitmap = wallpaperBitmap!!.asImageBitmap(),
                contentDescription = null,
                contentScale = ContentScale.Crop,
                modifier = Modifier.fillMaxSize()
            )
            Box(
                modifier = Modifier
                    .fillMaxSize()
                    .background(palette.background.copy(alpha = 0.35f))
            )
        }

        val insetsModifier = if (immersiveMode) {
            Modifier
                .fillMaxSize()
                .statusBarsPadding()
        } else {
            Modifier
                .fillMaxSize()
                .safeDrawingPadding()
        }

        HorizontalPager(
            state = pagerState,
            modifier = insetsModifier
        ) { page ->
            val pageOffset = ((pagerState.currentPage - page) + pagerState.currentPageOffsetFraction).absoluteValue
            val metroTransitionModifier = Modifier.graphicsLayer {
                alpha = lerp(0.55f, 1f, 1f - pageOffset.coerceIn(0f, 1f))
                val scale = lerp(0.95f, 1f, 1f - pageOffset.coerceIn(0f, 1f))
                scaleX = scale
                scaleY = scale
            }

            if (page == 0) {
                StartScreen(
                    uiState = uiState,
                    onTileClick = viewModel::launchTile,
                    onTileLongClick = { tile -> viewModel.startEditing(tile.id) },
                    onCycleSize = viewModel::cycleTileSize,
                    onMoveTile = viewModel::moveTile,
                    onUnpinTile = viewModel::unpinTile,
                    onClearEditing = { viewModel.startEditing(null) },
                    onGoToAppList = {
                        scope.launch { pagerState.animateScrollToPage(1) }
                    },
                    modifier = metroTransitionModifier
                )
            } else {
                AppListScreen(
                    uiState = uiState,
                    onQueryChange = viewModel::setSearchQuery,
                    onLaunchApp = viewModel::launchApp,
                    onPinApp = { app ->
                        viewModel.pinApp(app)
                        scope.launch { pagerState.animateScrollToPage(0) }
                    },
                    onOpenAppInfo = viewModel::openAppInfo,
                    onUninstallApp = viewModel::uninstallApp,
                    onBackToStart = {
                        scope.launch { pagerState.animateScrollToPage(0) }
                    },
                    modifier = metroTransitionModifier
                )
            }
        }
    }
}
