package com.wp.launcher.ui.home

import android.app.Application
import android.content.ComponentName
import android.content.Intent
import androidx.lifecycle.AndroidViewModel
import androidx.lifecycle.viewModelScope
import com.wp.launcher.data.AppListRepository
import com.wp.launcher.data.ClockStatusProvider
import com.wp.launcher.data.LauncherPreferencesRepository
import com.wp.launcher.data.NotificationStore
import com.wp.launcher.data.PhonePeopleRepository
import com.wp.launcher.data.TileNotificationState
import com.wp.launcher.data.WeatherForecast
import com.wp.launcher.data.WeatherRepository
import com.wp.launcher.data.launcherDataStore
import com.wp.launcher.data.tileKindForBuiltInEntry
import com.wp.launcher.domain.AppIndexer
import com.wp.launcher.domain.IndexedAppSection
import com.wp.launcher.domain.TileGridPacker
import com.wp.launcher.model.AppEntry
import com.wp.launcher.model.TileItem
import com.wp.launcher.model.TileKind
import com.wp.launcher.model.TileSize
import com.wp.launcher.ui.theme.MetroAppearance
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch

data class LiveHubMetrics(
    val missedCallsCount: Int = 0,
    val lastMissedCaller: String? = null,
    val contactNames: List<String> = emptyList()
)

data class LauncherUiState(
    val appearance: MetroAppearance = MetroAppearance(),
    val tiles: List<TileItem> = emptyList(),
    val notifications: Map<String, TileNotificationState> = emptyMap(),
    val weather: WeatherForecast? = null,
    val nextAlarm: String? = null,
    val hubMetrics: LiveHubMetrics = LiveHubMetrics(),
    val appSections: List<IndexedAppSection> = emptyList(),
    val searchQuery: String = "",
    val editingTileId: String? = null
)

class LauncherViewModel(application: Application) : AndroidViewModel(application) {
    private val prefsRepo = LauncherPreferencesRepository(application.launcherDataStore)
    private val appRepo = AppListRepository(application)
    private val phoneRepo = PhonePeopleRepository(application)
    private val weatherRepo = WeatherRepository()
    private val clockProvider = ClockStatusProvider(application)

    private val rawApps = MutableStateFlow<List<AppEntry>>(emptyList())
    private val searchQuery = MutableStateFlow("")
    private val editingTileId = MutableStateFlow<String?>(null)
    private val weather = MutableStateFlow<WeatherForecast?>(null)
    private val nextAlarm = MutableStateFlow<String?>(null)
    private val hubMetrics = MutableStateFlow(LiveHubMetrics())

    private val dynamicDataFlow = combine(
        NotificationStore.states,
        prefsRepo.cachedWeatherFlow,
        weather,
        nextAlarm,
        hubMetrics
    ) { notifications, cachedForecast, liveForecast, alarm, metrics ->
        DynamicSnapshot(
            notifications = notifications,
            weather = liveForecast ?: cachedForecast,
            nextAlarm = alarm,
            hubMetrics = metrics
        )
    }

    private val appListFlow = combine(rawApps, searchQuery) { apps, query ->
        AppIndexer.index(apps, query) to query
    }

    val uiState: StateFlow<LauncherUiState> = combine(
        prefsRepo.appearanceFlow,
        prefsRepo.tilesFlow,
        dynamicDataFlow,
        appListFlow,
        editingTileId
    ) { appearance, tiles, snapshot, (sections, query), editingId ->
        LauncherUiState(
            appearance = appearance,
            tiles = tiles,
            notifications = snapshot.notifications,
            weather = snapshot.weather,
            nextAlarm = snapshot.nextAlarm,
            hubMetrics = snapshot.hubMetrics,
            appSections = sections,
            searchQuery = query,
            editingTileId = editingId
        )
    }.stateIn(
        scope = viewModelScope,
        started = SharingStarted.WhileSubscribed(5000),
        initialValue = LauncherUiState(tiles = prefsRepo.defaultTiles())
    )

    init {
        refreshAll()
    }

    fun refreshAll() {
        viewModelScope.launch(Dispatchers.IO) {
            rawApps.value = appRepo.loadInstalledApps()
            nextAlarm.value = clockProvider.getNextAlarmFormatted()
            val recentCalls = phoneRepo.loadRecentCalls(limit = 20)
            val missed = recentCalls.filter { it.typeLabel == "Perdida" }
            val contacts = phoneRepo.loadContacts().take(18).map { it.name }
            hubMetrics.value = LiveHubMetrics(
                missedCallsCount = missed.size,
                lastMissedCaller = missed.firstOrNull()?.displayName,
                contactNames = contacts
            )
        }
        viewModelScope.launch {
            val location = prefsRepo.weatherLocationFlow.first()
            weatherRepo.fetchWeather(
                latitude = location.latitude,
                longitude = location.longitude,
                cityName = location.cityName
            ).onSuccess { forecast ->
                weather.value = forecast
                prefsRepo.saveCachedWeather(forecast)
            }
        }
    }

    fun setSearchQuery(query: String) {
        searchQuery.value = query
    }

    fun startEditing(tileId: String?) {
        editingTileId.value = tileId
    }

    fun cycleTileSize(tileId: String) {
        val current = uiState.value.tiles
        val target = current.firstOrNull { it.id == tileId } ?: return
        val nextSize = when (target.size) {
            TileSize.SMALL -> TileSize.MEDIUM
            TileSize.MEDIUM -> TileSize.WIDE
            TileSize.WIDE -> TileSize.SMALL
        }
        val updated = TileGridPacker.resizeTile(current, tileId, nextSize)
        viewModelScope.launch { prefsRepo.saveTiles(updated) }
    }

    fun moveTile(tileId: String, deltaRow: Int) {
        val updated = TileGridPacker.moveTile(uiState.value.tiles, tileId, deltaRow)
        viewModelScope.launch { prefsRepo.saveTiles(updated) }
    }

    fun unpinTile(tileId: String) {
        val updated = TileGridPacker.removeTile(uiState.value.tiles, tileId)
        editingTileId.value = null
        viewModelScope.launch { prefsRepo.saveTiles(updated) }
    }

    fun pinApp(app: AppEntry) {
        val builtInKind = tileKindForBuiltInEntry(app)
        val newTile = if (builtInKind != null) {
            TileItem(
                id = "builtin_${builtInKind.name.lowercase()}",
                label = app.label.removeSuffix(" (Metro)"),
                kind = builtInKind,
                packageName = null,
                size = TileSize.MEDIUM
            )
        } else {
            TileItem(
                id = "app_${app.packageName}",
                label = app.label,
                kind = TileKind.APP,
                packageName = app.packageName,
                size = TileSize.MEDIUM
            )
        }
        val updated = TileGridPacker.addTile(uiState.value.tiles, newTile)
        viewModelScope.launch { prefsRepo.saveTiles(updated) }
    }

    fun launchTile(tile: TileItem) {
        if (editingTileId.value != null) {
            editingTileId.value = null
            return
        }
        when (tile.kind) {
            TileKind.APP -> tile.packageName?.let { appRepo.launchPackage(it) }
            TileKind.PHONE -> launchInternalActivity("com.wp.launcher.ui.phone.PhonePeopleActivity", "tab" to 0)
            TileKind.PEOPLE -> launchInternalActivity("com.wp.launcher.ui.phone.PhonePeopleActivity", "tab" to 2)
            TileKind.SETTINGS -> launchInternalActivity("com.wp.launcher.ui.settings.MetroSettingsActivity")
            TileKind.CLOCK -> launchInternalActivity("com.wp.launcher.ui.clockweather.ClockWeatherActivity", "tab" to 0)
            TileKind.WEATHER -> launchInternalActivity("com.wp.launcher.ui.clockweather.ClockWeatherActivity", "tab" to 1)
        }
    }

    fun launchApp(entry: AppEntry) {
        val builtInKind = tileKindForBuiltInEntry(entry)
        if (builtInKind != null) {
            when (builtInKind) {
                TileKind.PHONE -> launchInternalActivity("com.wp.launcher.ui.phone.PhonePeopleActivity", "tab" to 0)
                TileKind.PEOPLE -> launchInternalActivity("com.wp.launcher.ui.phone.PhonePeopleActivity", "tab" to 2)
                TileKind.SETTINGS -> launchInternalActivity("com.wp.launcher.ui.settings.MetroSettingsActivity")
                TileKind.CLOCK -> launchInternalActivity("com.wp.launcher.ui.clockweather.ClockWeatherActivity", "tab" to 0)
                TileKind.WEATHER -> launchInternalActivity("com.wp.launcher.ui.clockweather.ClockWeatherActivity", "tab" to 1)
                TileKind.APP -> appRepo.launchApp(entry)
            }
        } else {
            appRepo.launchApp(entry)
        }
    }

    fun openAppInfo(entry: AppEntry) {
        appRepo.openAppInfo(entry.packageName)
    }

    fun uninstallApp(entry: AppEntry) {
        appRepo.requestUninstall(entry.packageName)
    }

    private fun launchInternalActivity(className: String, extraInt: Pair<String, Int>? = null) {
        val ctx = getApplication<Application>()
        val intent = Intent().apply {
            component = ComponentName(ctx.packageName, className)
            addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
            if (extraInt != null) {
                putExtra(extraInt.first, extraInt.second)
            }
        }
        runCatching { ctx.startActivity(intent) }
    }
}

private data class DynamicSnapshot(
    val notifications: Map<String, TileNotificationState>,
    val weather: WeatherForecast?,
    val nextAlarm: String?,
    val hubMetrics: LiveHubMetrics
)
