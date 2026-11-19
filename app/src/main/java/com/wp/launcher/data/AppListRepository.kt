package com.wp.launcher.data

import android.content.ComponentName
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.net.Uri
import android.provider.Settings
import com.wp.launcher.model.AppEntry
import com.wp.launcher.model.TileKind

private const val BUILTIN_PREFIX = "builtin:"

fun builtInAppEntries(packageName: String): List<AppEntry> = listOf(
    AppEntry("Telefone", packageName, "${BUILTIN_PREFIX}${TileKind.PHONE.name}", isSystemIntegrated = true),
    AppEntry("Pessoas", packageName, "${BUILTIN_PREFIX}${TileKind.PEOPLE.name}", isSystemIntegrated = true),
    AppEntry("Relógio", packageName, "${BUILTIN_PREFIX}${TileKind.CLOCK.name}", isSystemIntegrated = true),
    AppEntry("Clima", packageName, "${BUILTIN_PREFIX}${TileKind.WEATHER.name}", isSystemIntegrated = true),
    AppEntry("Configurações (Metro)", packageName, "${BUILTIN_PREFIX}${TileKind.SETTINGS.name}", isSystemIntegrated = true)
)

fun tileKindForBuiltInEntry(entry: AppEntry): TileKind? {
    if (!entry.isSystemIntegrated || !entry.activityName.startsWith(BUILTIN_PREFIX)) return null
    val raw = entry.activityName.removePrefix(BUILTIN_PREFIX)
    return runCatching { TileKind.valueOf(raw) }.getOrNull()
}

class AppListRepository(private val context: Context) {

    fun loadInstalledApps(): List<AppEntry> {
        val pm = context.packageManager
        val intent = Intent(Intent.ACTION_MAIN).apply {
            addCategory(Intent.CATEGORY_LAUNCHER)
        }
        val resolved = pm.queryIntentActivities(intent, PackageManager.MATCH_ALL)
        val externalApps = resolved.mapNotNull { info ->
            val pkg = info.activityInfo?.packageName ?: return@mapNotNull null
            val activity = info.activityInfo?.name ?: return@mapNotNull null
            if (pkg == context.packageName) return@mapNotNull null
            val label = info.loadLabel(pm)?.toString()?.takeIf { it.isNotBlank() } ?: pkg
            AppEntry(
                label = label,
                packageName = pkg,
                activityName = activity,
                isSystemIntegrated = false
            )
        }
        return builtInAppEntries(context.packageName) + externalApps
    }

    fun launchApp(entry: AppEntry): Boolean {
        val launchIntent = Intent(Intent.ACTION_MAIN).apply {
            addCategory(Intent.CATEGORY_LAUNCHER)
            component = ComponentName(entry.packageName, entry.activityName)
            addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_RESET_TASK_IF_NEEDED)
        }
        return runCatching { context.startActivity(launchIntent) }.isSuccess
    }

    fun launchPackage(packageName: String): Boolean {
        val intent = context.packageManager.getLaunchIntentForPackage(packageName)?.apply {
            addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
        } ?: return false
        return runCatching { context.startActivity(intent) }.isSuccess
    }

    fun openAppInfo(packageName: String) {
        val intent = Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS).apply {
            data = Uri.fromParts("package", packageName, null)
            addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
        }
        runCatching { context.startActivity(intent) }
    }

    fun requestUninstall(packageName: String) {
        val intent = Intent(Intent.ACTION_DELETE).apply {
            data = Uri.fromParts("package", packageName, null)
            addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
        }
        runCatching { context.startActivity(intent) }
    }
}
