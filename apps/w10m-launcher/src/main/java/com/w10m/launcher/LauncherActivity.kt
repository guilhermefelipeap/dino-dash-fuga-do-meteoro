package com.w10m.launcher

import android.content.ComponentName
import android.content.Intent
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import com.w10m.core.theme.W10mTheme
import com.w10m.core.theme.W10mThemeClient
import com.w10m.core.theme.W10mThemeState
import com.w10m.launcher.domain.AppTile
import com.w10m.launcher.domain.TileFolder
import com.w10m.launcher.domain.TileItem
import com.w10m.launcher.domain.TileSize
import com.w10m.launcher.service.W10mNotificationListener
import com.w10m.launcher.ui.InstalledApp
import com.w10m.launcher.ui.StartScreen
import com.w10m.launcher.ui.UniversalSearchActivity

class LauncherActivity : ComponentActivity() {

    private var themeState by mutableStateOf(W10mThemeState())
    private var installedApps by mutableStateOf<List<InstalledApp>>(emptyList())
    private var pinnedTiles by mutableStateOf<List<TileItem>>(emptyList())

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        refreshState(initializeTiles = true)

        setContent {
            val liveTiles by W10mNotificationListener.liveTiles.collectAsState()
            W10mTheme(state = themeState) {
                StartScreen(
                    tiles = pinnedTiles,
                    installedApps = installedApps,
                    liveTiles = liveTiles,
                    onLaunchApp = { pkg, activity -> launchApp(pkg, activity) },
                    onOpenSearch = {
                        startActivity(Intent(this, UniversalSearchActivity::class.java))
                    },
                    onUpdateTiles = { updated -> pinnedTiles = updated },
                    onPinApp = { app -> pinApp(app) }
                )
            }
        }
    }

    override fun onResume() {
        super.onResume()
        refreshState(initializeTiles = pinnedTiles.isEmpty())
    }

    private fun refreshState(initializeTiles: Boolean) {
        themeState = W10mThemeClient(this).loadThemeState()
        val apps = queryInstalledApps()
        installedApps = apps
        if (initializeTiles) {
            pinnedTiles = buildDefaultTiles(apps)
        }
    }

    private fun queryInstalledApps(): List<InstalledApp> {
        val intent = Intent(Intent.ACTION_MAIN).addCategory(Intent.CATEGORY_LAUNCHER)
        val resolved = runCatching {
            packageManager.queryIntentActivities(intent, 0)
        }.getOrDefault(emptyList())

        return resolved
            .mapNotNull { info ->
                val activityInfo = info.activityInfo ?: return@mapNotNull null
                val pkg = activityInfo.packageName ?: return@mapNotNull null
                if (pkg == packageName) return@mapNotNull null
                val label = info.loadLabel(packageManager)?.toString()?.trim().orEmpty()
                if (label.isEmpty()) return@mapNotNull null
                InstalledApp(
                    packageName = pkg,
                    activityName = activityInfo.name,
                    label = label
                )
            }
            .distinctBy { "${it.packageName}/${it.activityName}" }
            .sortedBy { it.label.lowercase() }
    }

    private fun buildDefaultTiles(apps: List<InstalledApp>): List<TileItem> {
        if (apps.isEmpty()) {
            return listOf(
                AppTile(id = "default_phone", label = "Phone", size = TileSize.MEDIUM, packageName = "com.w10m.phone"),
                AppTile(id = "default_sms", label = "Messaging", size = TileSize.MEDIUM, packageName = "com.w10m.messaging"),
                AppTile(id = "default_mail", label = "Mail", size = TileSize.WIDE, packageName = "com.w10m.mail"),
                AppTile(id = "default_camera", label = "Camera", size = TileSize.MEDIUM, packageName = "com.w10m.camera"),
                AppTile(id = "default_settings", label = "Settings", size = TileSize.MEDIUM, packageName = "com.w10m.settings")
            )
        }

        val featured = apps.take(6)
        val tiles = mutableListOf<TileItem>()
        featured.forEachIndexed { idx, app ->
            val size = when (idx) {
                2 -> TileSize.WIDE
                4, 5 -> TileSize.SMALL
                else -> TileSize.MEDIUM
            }
            tiles.add(
                AppTile(
                    id = "tile_${app.packageName}_$idx",
                    label = app.label,
                    size = size,
                    packageName = app.packageName,
                    activityName = app.activityName
                )
            )
        }
        return tiles
    }

    private fun pinApp(app: InstalledApp) {
        val alreadyPinned = pinnedTiles.any { item ->
            when (item) {
                is AppTile -> item.packageName == app.packageName
                is TileFolder -> item.children.any { it.packageName == app.packageName }
            }
        }
        if (alreadyPinned) return
        pinnedTiles = pinnedTiles + AppTile(
            id = "tile_${app.packageName}_${System.currentTimeMillis()}",
            label = app.label,
            size = TileSize.MEDIUM,
            packageName = app.packageName,
            activityName = app.activityName
        )
    }

    private fun launchApp(pkg: String, activityName: String) {
        if (pkg.isBlank()) return
        val intent = if (activityName.isNotBlank()) {
            Intent(Intent.ACTION_MAIN).apply {
                addCategory(Intent.CATEGORY_LAUNCHER)
                component = ComponentName(pkg, activityName)
                addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
            }
        } else {
            packageManager.getLaunchIntentForPackage(pkg)?.apply {
                addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
            }
        } ?: return

        runCatching { startActivity(intent) }
    }
}
