package com.w10m.clockweather.ui

import android.Manifest
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.os.Build
import android.os.Bundle
import android.os.SystemClock
import androidx.activity.ComponentActivity
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.compose.setContent
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.horizontalScroll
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
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.BasicTextField
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Add
import androidx.compose.material.icons.filled.Delete
import androidx.compose.material.icons.filled.Flag
import androidx.compose.material.icons.filled.Notifications
import androidx.compose.material.icons.filled.Pause
import androidx.compose.material.icons.filled.PlayArrow
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.RestartAlt
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableLongStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.saveable.listSaver
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.core.content.ContextCompat
import com.w10m.clockweather.data.DailyForecast
import com.w10m.clockweather.data.OpenMeteoClient
import com.w10m.clockweather.data.WeatherSnapshot
import com.w10m.clockweather.domain.AlarmSchedulerMath
import com.w10m.clockweather.receiver.AlarmRingReceiver
import com.w10m.core.theme.W10mTheme
import com.w10m.core.theme.W10mThemeClient
import com.w10m.core.theme.W10mThemeState
import com.w10m.core.ui.W10mCommandAction
import com.w10m.core.ui.W10mCommandBar
import com.w10m.core.ui.W10mPivotHeader
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import org.json.JSONArray
import org.json.JSONObject
import java.time.Instant
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import java.util.Locale

private val PIVOT_TABS = listOf("alarmes", "relógio", "cronômetro", "temporizador", "clima")

private data class AlarmEntry(
    val id: Int,
    val hour: Int,
    val minute: Int,
    val label: String,
    val repeatDays: Set<Int>,
    val enabled: Boolean
)

private data class WorldCity(
    val name: String,
    val zoneId: String
)

private data class WeatherCity(
    val name: String,
    val lat: Double,
    val lon: Double
)

private data class StopwatchLap(
    val number: Int,
    val splitMs: Long,
    val totalMs: Long
)

private val StopwatchLapsSaver = listSaver<List<StopwatchLap>, Long>(
    save = { laps ->
        buildList(laps.size * 3) {
            laps.forEach { lap ->
                add(lap.number.toLong())
                add(lap.splitMs)
                add(lap.totalMs)
            }
        }
    },
    restore = { flat ->
        buildList {
            var i = 0
            while (i + 2 < flat.size) {
                add(StopwatchLap(flat[i].toInt(), flat[i + 1], flat[i + 2]))
                i += 3
            }
        }
    }
)

private val WORLD_CITIES = listOf(
    WorldCity("São Paulo", "America/Sao_Paulo"),
    WorldCity("Nova York", "America/New_York"),
    WorldCity("Londres", "Europe/London"),
    WorldCity("Lisboa", "Europe/Lisbon"),
    WorldCity("Tóquio", "Asia/Tokyo"),
    WorldCity("Sydney", "Australia/Sydney")
)

private val WEATHER_CITIES = listOf(
    WeatherCity("São Paulo", -23.5505, -46.6333),
    WeatherCity("Rio de Janeiro", -22.9068, -43.1729),
    WeatherCity("Brasília", -15.7975, -47.8919),
    WeatherCity("Lisboa", 38.7223, -9.1393),
    WeatherCity("Nova York", 40.7128, -74.0060),
    WeatherCity("Londres", 51.5074, -0.1278),
    WeatherCity("Tóquio", 35.6762, 139.6503)
)

private val DAY_LABELS = listOf(
    1 to "S",
    2 to "T",
    3 to "Q",
    4 to "Q",
    5 to "S",
    6 to "S",
    7 to "D"
)

class ClockWeatherActivity : ComponentActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        setContent {
            val scope = rememberCoroutineScope()
            var themeState by remember { mutableStateOf(W10mThemeState()) }
            var selectedTab by rememberSaveable { mutableIntStateOf(0) }

            // Notifications permission state (API 33+)
            var hasNotificationPermission by remember {
                mutableStateOf(checkNotificationPermission(this))
            }
            val notificationPermissionLauncher = rememberLauncherForActivityResult(
                contract = ActivityResultContracts.RequestPermission()
            ) { granted ->
                hasNotificationPermission = granted || checkNotificationPermission(this)
            }

            // Alarms state
            var alarms by remember { mutableStateOf<List<AlarmEntry>>(emptyList()) }
            var showAddAlarmEditor by rememberSaveable { mutableStateOf(false) }

            // Stopwatch state (preserved across configuration changes)
            var stopwatchRunning by rememberSaveable { mutableStateOf(false) }
            var stopwatchAccumulatedMs by rememberSaveable { mutableLongStateOf(0L) }
            var stopwatchStartRealtime by rememberSaveable { mutableLongStateOf(0L) }
            var stopwatchDisplayMs by rememberSaveable { mutableLongStateOf(0L) }
            var stopwatchLaps by rememberSaveable(stateSaver = StopwatchLapsSaver) {
                mutableStateOf<List<StopwatchLap>>(emptyList())
            }

            // Timer state (preserved across configuration changes)
            var timerDurationMs by rememberSaveable { mutableLongStateOf(5 * 60 * 1000L) }
            var timerRemainingMs by rememberSaveable { mutableLongStateOf(5 * 60 * 1000L) }
            var timerRunning by rememberSaveable { mutableStateOf(false) }
            var timerEndRealtime by rememberSaveable { mutableLongStateOf(0L) }
            var timerFinished by rememberSaveable { mutableStateOf(false) }

            // Weather state
            var selectedWeatherCityIndex by rememberSaveable { mutableIntStateOf(0) }
            var weatherCache by remember { mutableStateOf<Map<String, WeatherSnapshot>>(emptyMap()) }
            var weatherSnapshot by remember { mutableStateOf<WeatherSnapshot?>(null) }
            var weatherLoading by remember { mutableStateOf(false) }
            var weatherError by remember { mutableStateOf<String?>(null) }
            var weatherRefreshTrigger by remember { mutableIntStateOf(0) }

            // Load theme & persisted alarms on Dispatchers.IO
            LaunchedEffect(Unit) {
                themeState = withContext(Dispatchers.IO) {
                    W10mThemeClient(this@ClockWeatherActivity).loadThemeState()
                }
                alarms = withContext(Dispatchers.IO) {
                    loadAlarms(this@ClockWeatherActivity)
                }
            }

            // Stopwatch ticker
            LaunchedEffect(stopwatchRunning) {
                if (stopwatchRunning) {
                    while (stopwatchRunning) {
                        stopwatchDisplayMs =
                            stopwatchAccumulatedMs + (SystemClock.elapsedRealtime() - stopwatchStartRealtime)
                        delay(33L)
                    }
                } else {
                    stopwatchDisplayMs = stopwatchAccumulatedMs
                }
            }

            // Timer ticker
            LaunchedEffect(timerRunning) {
                if (timerRunning) {
                    while (timerRunning) {
                        val remaining = (timerEndRealtime - SystemClock.elapsedRealtime()).coerceAtLeast(0L)
                        timerRemainingMs = remaining
                        if (remaining == 0L) {
                            timerRunning = false
                            timerFinished = true
                            triggerTimerFinishedNotification(this@ClockWeatherActivity)
                            break
                        }
                        delay(100L)
                    }
                }
            }

            // Weather fetcher
            LaunchedEffect(selectedWeatherCityIndex, weatherRefreshTrigger) {
                val city = WEATHER_CITIES[selectedWeatherCityIndex]
                weatherSnapshot = weatherCache[city.name]
                weatherLoading = true
                weatherError = null
                val result = OpenMeteoClient.fetch(city.lat, city.lon, city.name)
                result.onSuccess { snapshot ->
                    weatherCache = weatherCache + (city.name to snapshot)
                    weatherSnapshot = snapshot
                    weatherError = null
                }.onFailure { err ->
                    if (weatherSnapshot?.cityName != city.name) {
                        weatherSnapshot = null
                    }
                    weatherError = err.message ?: "Sem conexão com Open-Meteo"
                }
                weatherLoading = false
            }

            fun persistAndApplyAlarms(updated: List<AlarmEntry>) {
                alarms = updated
                scope.launch(Dispatchers.IO) {
                    saveAlarms(this@ClockWeatherActivity, updated)
                }
            }

            fun toggleAlarm(entry: AlarmEntry) {
                val nowEnabled = !entry.enabled
                val updatedEntry = entry.copy(enabled = nowEnabled)
                if (nowEnabled) {
                    AlarmRingReceiver.scheduleNextAlarm(
                        context = this,
                        alarmId = updatedEntry.id,
                        label = updatedEntry.label,
                        hour = updatedEntry.hour,
                        minute = updatedEntry.minute,
                        repeatDays = updatedEntry.repeatDays
                    )
                } else {
                    AlarmRingReceiver.cancelAlarm(this, updatedEntry.id)
                }
                persistAndApplyAlarms(alarms.map { if (it.id == entry.id) updatedEntry else it })
            }

            fun deleteAlarm(entry: AlarmEntry) {
                AlarmRingReceiver.cancelAlarm(this, entry.id)
                persistAndApplyAlarms(alarms.filterNot { it.id == entry.id })
            }

            fun addAlarm(hour: Int, minute: Int, label: String, repeatDays: Set<Int>) {
                val nextId = (alarms.maxOfOrNull { it.id } ?: 1000) + 1
                val newEntry = AlarmEntry(
                    id = nextId,
                    hour = hour,
                    minute = minute,
                    label = label.ifBlank { "Alarme" },
                    repeatDays = repeatDays,
                    enabled = true
                )
                AlarmRingReceiver.scheduleNextAlarm(
                    context = this,
                    alarmId = newEntry.id,
                    label = newEntry.label,
                    hour = newEntry.hour,
                    minute = newEntry.minute,
                    repeatDays = newEntry.repeatDays
                )
                persistAndApplyAlarms(alarms + newEntry)
                showAddAlarmEditor = false
            }

            fun startOrPauseStopwatch() {
                if (stopwatchRunning) {
                    stopwatchAccumulatedMs += SystemClock.elapsedRealtime() - stopwatchStartRealtime
                    stopwatchDisplayMs = stopwatchAccumulatedMs
                    stopwatchRunning = false
                } else {
                    stopwatchStartRealtime = SystemClock.elapsedRealtime()
                    stopwatchRunning = true
                }
            }

            fun recordLap() {
                if (!stopwatchRunning && stopwatchDisplayMs == 0L) return
                val total = if (stopwatchRunning) {
                    stopwatchAccumulatedMs + (SystemClock.elapsedRealtime() - stopwatchStartRealtime)
                } else {
                    stopwatchDisplayMs
                }
                val previousTotal = stopwatchLaps.firstOrNull()?.totalMs ?: 0L
                val split = (total - previousTotal).coerceAtLeast(0L)
                val nextNum = stopwatchLaps.size + 1
                stopwatchLaps = listOf(StopwatchLap(nextNum, split, total)) + stopwatchLaps
            }

            fun resetStopwatch() {
                stopwatchRunning = false
                stopwatchAccumulatedMs = 0L
                stopwatchDisplayMs = 0L
                stopwatchLaps = emptyList()
            }

            fun startOrPauseTimer() {
                timerFinished = false
                if (timerRunning) {
                    timerRemainingMs = (timerEndRealtime - SystemClock.elapsedRealtime()).coerceAtLeast(0L)
                    timerRunning = false
                } else {
                    val base = if (timerRemainingMs > 0L) timerRemainingMs else timerDurationMs
                    if (base > 0L) {
                        timerRemainingMs = base
                        timerEndRealtime = SystemClock.elapsedRealtime() + base
                        timerRunning = true
                    }
                }
            }

            fun resetTimer() {
                timerRunning = false
                timerFinished = false
                timerRemainingMs = timerDurationMs
            }

            val commandActions: List<W10mCommandAction> = when (selectedTab) {
                0 -> listOf(
                    W10mCommandAction(
                        label = "Adicionar",
                        icon = Icons.Filled.Add,
                        onClick = { showAddAlarmEditor = !showAddAlarmEditor }
                    )
                )
                2 -> listOf(
                    W10mCommandAction(
                        label = if (stopwatchRunning) "Pausar" else "Iniciar",
                        icon = if (stopwatchRunning) Icons.Filled.Pause else Icons.Filled.PlayArrow,
                        onClick = { startOrPauseStopwatch() }
                    ),
                    W10mCommandAction(
                        label = "Volta",
                        icon = Icons.Filled.Flag,
                        onClick = { recordLap() }
                    ),
                    W10mCommandAction(
                        label = "Zerar",
                        icon = Icons.Filled.RestartAlt,
                        onClick = { resetStopwatch() }
                    )
                )
                3 -> listOf(
                    W10mCommandAction(
                        label = if (timerRunning) "Pausar" else "Iniciar",
                        icon = if (timerRunning) Icons.Filled.Pause else Icons.Filled.PlayArrow,
                        onClick = { startOrPauseTimer() }
                    ),
                    W10mCommandAction(
                        label = "Zerar",
                        icon = Icons.Filled.RestartAlt,
                        onClick = { resetTimer() }
                    )
                )
                4 -> listOf(
                    W10mCommandAction(
                        label = "Atualizar",
                        icon = Icons.Filled.Refresh,
                        onClick = { weatherRefreshTrigger++ }
                    )
                )
                else -> emptyList()
            }

            W10mTheme(state = themeState) {
                Column(
                    modifier = Modifier
                        .fillMaxSize()
                        .background(MaterialTheme.colorScheme.background)
                        .systemBarsPadding()
                ) {
                    W10mPivotHeader(
                        tabs = PIVOT_TABS,
                        selectedIndex = selectedTab,
                        onSelect = { selectedTab = it }
                    )

                    HorizontalDivider(
                        thickness = 1.dp,
                        color = MaterialTheme.colorScheme.outline
                    )

                    Box(
                        modifier = Modifier
                            .weight(1f)
                            .fillMaxWidth()
                    ) {
                        when (selectedTab) {
                            0 -> AlarmsTab(
                                alarms = alarms,
                                showEditor = showAddAlarmEditor,
                                showNotificationBanner = !hasNotificationPermission &&
                                    Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU,
                                onRequestNotifications = {
                                    if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
                                        notificationPermissionLauncher.launch(Manifest.permission.POST_NOTIFICATIONS)
                                    }
                                },
                                onToggleAlarm = ::toggleAlarm,
                                onDeleteAlarm = ::deleteAlarm,
                                onSaveNewAlarm = ::addAlarm,
                                onCancelEditor = { showAddAlarmEditor = false }
                            )
                            1 -> WorldClockTab()
                            2 -> StopwatchTab(
                                elapsedMs = stopwatchDisplayMs,
                                laps = stopwatchLaps
                            )
                            3 -> TimerTab(
                                remainingMs = timerRemainingMs,
                                running = timerRunning,
                                finished = timerFinished,
                                onSelectPresetMs = { presetMs ->
                                    timerRunning = false
                                    timerFinished = false
                                    timerDurationMs = presetMs
                                    timerRemainingMs = presetMs
                                },
                                onAdjustMs = { deltaMs ->
                                    if (!timerRunning) {
                                        timerFinished = false
                                        val next = (timerRemainingMs + deltaMs).coerceIn(10_000L, 12 * 3600_000L)
                                        timerDurationMs = next
                                        timerRemainingMs = next
                                    }
                                }
                            )
                            4 -> WeatherTab(
                                selectedCityIndex = selectedWeatherCityIndex,
                                onSelectCity = { selectedWeatherCityIndex = it },
                                snapshot = weatherSnapshot,
                                loading = weatherLoading,
                                error = weatherError,
                                onRetry = { weatherRefreshTrigger++ }
                            )
                        }
                    }

                    if (commandActions.isNotEmpty()) {
                        W10mCommandBar(actions = commandActions)
                    }
                }
            }
        }
    }
}

@Composable
private fun AlarmsTab(
    alarms: List<AlarmEntry>,
    showEditor: Boolean,
    showNotificationBanner: Boolean,
    onRequestNotifications: () -> Unit,
    onToggleAlarm: (AlarmEntry) -> Unit,
    onDeleteAlarm: (AlarmEntry) -> Unit,
    onSaveNewAlarm: (Int, Int, String, Set<Int>) -> Unit,
    onCancelEditor: () -> Unit
) {
    LazyColumn(
        modifier = Modifier.fillMaxSize(),
        contentPadding = PaddingValues(16.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp)
    ) {
        if (showNotificationBanner) {
            item {
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .background(MaterialTheme.colorScheme.surface)
                        .border(1.dp, MaterialTheme.colorScheme.primary)
                        .clickable { onRequestNotifications() }
                        .padding(12.dp),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(12.dp)
                ) {
                    Icon(
                        imageVector = Icons.Filled.Notifications,
                        contentDescription = null,
                        tint = MaterialTheme.colorScheme.primary,
                        modifier = Modifier.size(20.dp)
                    )
                    Column(modifier = Modifier.weight(1f)) {
                        Text(
                            text = "Permitir notificações de alarme",
                            style = MaterialTheme.typography.titleMedium,
                            color = MaterialTheme.colorScheme.onSurface
                        )
                        Text(
                            text = "Toque para autorizar alertas sonoros na barra de status.",
                            style = MaterialTheme.typography.bodyMedium,
                            color = MaterialTheme.colorScheme.onSurfaceVariant
                        )
                    }
                }
            }
        }

        if (showEditor) {
            item {
                AddAlarmEditor(
                    onSave = onSaveNewAlarm,
                    onCancel = onCancelEditor
                )
            }
        }

        if (alarms.isEmpty()) {
            item {
                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .background(MaterialTheme.colorScheme.surface)
                        .border(1.dp, MaterialTheme.colorScheme.outline)
                        .padding(20.dp)
                ) {
                    Text(
                        text = "Nenhum alarme configurado. Use o botão + abaixo para criar um alarme.",
                        style = MaterialTheme.typography.bodyLarge,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
            }
        } else {
            items(alarms, key = { it.id }) { alarm ->
                AlarmRow(
                    alarm = alarm,
                    onToggle = { onToggleAlarm(alarm) },
                    onDelete = { onDeleteAlarm(alarm) }
                )
            }
        }
    }
}

@Composable
private fun AlarmRow(
    alarm: AlarmEntry,
    onToggle: () -> Unit,
    onDelete: () -> Unit
) {
    val timeText = String.format(Locale.US, "%02d:%02d", alarm.hour, alarm.minute)
    val repeatSummary = formatRepeatSummary(alarm.repeatDays)

    Row(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .border(1.dp, MaterialTheme.colorScheme.outline)
            .padding(16.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Column(modifier = Modifier.weight(1f)) {
            Text(
                text = timeText,
                fontSize = 36.sp,
                fontWeight = FontWeight.Light,
                color = if (alarm.enabled) {
                    MaterialTheme.colorScheme.onSurface
                } else {
                    MaterialTheme.colorScheme.onSurfaceVariant
                }
            )
            Text(
                text = alarm.label,
                style = MaterialTheme.typography.titleMedium,
                color = MaterialTheme.colorScheme.onSurface,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
            Text(
                text = repeatSummary,
                style = MaterialTheme.typography.bodyMedium,
                color = MaterialTheme.colorScheme.onSurfaceVariant
            )
        }

        // Flat W10M square toggle switch
        Box(
            modifier = Modifier
                .width(56.dp)
                .height(28.dp)
                .background(
                    if (alarm.enabled) MaterialTheme.colorScheme.primary
                    else MaterialTheme.colorScheme.background
                )
                .border(1.dp, MaterialTheme.colorScheme.outline)
                .clickable { onToggle() }
                .padding(3.dp),
            contentAlignment = if (alarm.enabled) Alignment.CenterEnd else Alignment.CenterStart
        ) {
            Box(
                modifier = Modifier
                    .width(20.dp)
                    .height(20.dp)
                    .background(MaterialTheme.colorScheme.onBackground)
            )
        }

        Spacer(modifier = Modifier.width(12.dp))

        Box(
            modifier = Modifier
                .size(36.dp)
                .border(1.dp, MaterialTheme.colorScheme.outline)
                .clickable { onDelete() },
            contentAlignment = Alignment.Center
        ) {
            Icon(
                imageVector = Icons.Filled.Delete,
                contentDescription = "Excluir alarme",
                tint = MaterialTheme.colorScheme.onSurfaceVariant,
                modifier = Modifier.size(18.dp)
            )
        }
    }
}

@Composable
private fun AddAlarmEditor(
    onSave: (Int, Int, String, Set<Int>) -> Unit,
    onCancel: () -> Unit
) {
    var hour by remember { mutableIntStateOf(7) }
    var minute by remember { mutableIntStateOf(0) }
    var label by remember { mutableStateOf("Despertar") }
    var selectedDays by remember { mutableStateOf(setOf(1, 2, 3, 4, 5)) }

    Column(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .border(1.dp, MaterialTheme.colorScheme.primary)
            .padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp)
    ) {
        Text(
            text = "NOVO ALARME",
            style = MaterialTheme.typography.labelMedium,
            color = MaterialTheme.colorScheme.primary
        )

        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.SpaceEvenly,
            verticalAlignment = Alignment.CenterVertically
        ) {
            TimeStepper(
                value = hour,
                label = "HORA",
                onDecrement = { hour = (hour + 23) % 24 },
                onIncrement = { hour = (hour + 1) % 24 }
            )
            Text(
                text = ":",
                fontSize = 36.sp,
                fontWeight = FontWeight.Light,
                color = MaterialTheme.colorScheme.onSurface
            )
            TimeStepper(
                value = minute,
                label = "MIN",
                onDecrement = { minute = (minute + 55) % 60 },
                onIncrement = { minute = (minute + 5) % 60 }
            )
        }

        Column(verticalArrangement = Arrangement.spacedBy(4.dp)) {
            Text(
                text = "RÓTULO",
                style = MaterialTheme.typography.labelSmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant
            )
            BasicTextField(
                value = label,
                onValueChange = { label = it },
                singleLine = true,
                textStyle = MaterialTheme.typography.bodyLarge.copy(
                    color = MaterialTheme.colorScheme.onBackground
                ),
                cursorBrush = SolidColor(MaterialTheme.colorScheme.primary),
                modifier = Modifier
                    .fillMaxWidth()
                    .background(MaterialTheme.colorScheme.background)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .padding(horizontal = 12.dp, vertical = 10.dp)
            )
        }

        Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Text(
                text = "REPETIR",
                style = MaterialTheme.typography.labelSmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant
            )
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.spacedBy(6.dp)
            ) {
                DAY_LABELS.forEach { (dayValue, dayShort) ->
                    val active = dayValue in selectedDays
                    Box(
                        modifier = Modifier
                            .weight(1f)
                            .height(36.dp)
                            .background(
                                if (active) MaterialTheme.colorScheme.primary
                                else MaterialTheme.colorScheme.background
                            )
                            .border(1.dp, MaterialTheme.colorScheme.outline)
                            .clickable {
                                selectedDays = if (active) selectedDays - dayValue else selectedDays + dayValue
                            },
                        contentAlignment = Alignment.Center
                    ) {
                        Text(
                            text = dayShort,
                            style = MaterialTheme.typography.labelMedium,
                            color = if (active) MaterialTheme.colorScheme.onPrimary
                            else MaterialTheme.colorScheme.onSurfaceVariant
                        )
                    }
                }
            }
        }

        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            W10mFlatButton(
                text = "Salvar",
                primary = true,
                modifier = Modifier.weight(1f),
                onClick = { onSave(hour, minute, label, selectedDays) }
            )
            W10mFlatButton(
                text = "Cancelar",
                primary = false,
                modifier = Modifier.weight(1f),
                onClick = onCancel
            )
        }
    }
}

@Composable
private fun TimeStepper(
    value: Int,
    label: String,
    onDecrement: () -> Unit,
    onIncrement: () -> Unit
) {
    Column(horizontalAlignment = Alignment.CenterHorizontally) {
        Text(
            text = label,
            style = MaterialTheme.typography.labelSmall,
            color = MaterialTheme.colorScheme.onSurfaceVariant
        )
        Spacer(modifier = Modifier.height(4.dp))
        Row(verticalAlignment = Alignment.CenterVertically) {
            Box(
                modifier = Modifier
                    .size(36.dp)
                    .background(MaterialTheme.colorScheme.background)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .clickable { onDecrement() },
                contentAlignment = Alignment.Center
            ) {
                Text(text = "-", style = MaterialTheme.typography.titleLarge, color = MaterialTheme.colorScheme.onBackground)
            }
            Text(
                text = String.format(Locale.US, "%02d", value),
                fontSize = 32.sp,
                fontWeight = FontWeight.Light,
                color = MaterialTheme.colorScheme.onSurface,
                modifier = Modifier.padding(horizontal = 12.dp)
            )
            Box(
                modifier = Modifier
                    .size(36.dp)
                    .background(MaterialTheme.colorScheme.background)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .clickable { onIncrement() },
                contentAlignment = Alignment.Center
            ) {
                Text(text = "+", style = MaterialTheme.typography.titleLarge, color = MaterialTheme.colorScheme.onBackground)
            }
        }
    }
}

@Composable
private fun WorldClockTab() {
    var nowMillis by remember { mutableLongStateOf(System.currentTimeMillis()) }

    LaunchedEffect(Unit) {
        while (true) {
            nowMillis = System.currentTimeMillis()
            delay(1000L)
        }
    }

    val instant = Instant.ofEpochMilli(nowMillis)
    val localZdt = instant.atZone(ZoneId.systemDefault())
    val localTimeFormatter = remember { DateTimeFormatter.ofPattern("HH:mm:ss", Locale.US) }
    val cityTimeFormatter = remember { DateTimeFormatter.ofPattern("HH:mm", Locale.US) }
    val dateFormatter = remember { DateTimeFormatter.ofPattern("EEEE, dd/MM/yyyy", Locale.forLanguageTag("pt-BR")) }

    LazyColumn(
        modifier = Modifier.fillMaxSize(),
        contentPadding = PaddingValues(16.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp)
    ) {
        item {
            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(MaterialTheme.colorScheme.surface)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .padding(20.dp)
            ) {
                Text(
                    text = "HORA LOCAL",
                    style = MaterialTheme.typography.labelMedium,
                    color = MaterialTheme.colorScheme.primary
                )
                Spacer(modifier = Modifier.height(6.dp))
                Text(
                    text = localZdt.format(localTimeFormatter),
                    fontSize = 48.sp,
                    fontWeight = FontWeight.Light,
                    color = MaterialTheme.colorScheme.onSurface
                )
                Text(
                    text = "${localZdt.format(dateFormatter)} • ${ZoneId.systemDefault().id}",
                    style = MaterialTheme.typography.bodyMedium,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }
        }

        items(WORLD_CITIES, key = { it.zoneId }) { city ->
            val cityZdt = instant.atZone(ZoneId.of(city.zoneId))
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(MaterialTheme.colorScheme.surface)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .padding(horizontal = 16.dp, vertical = 14.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                Column(modifier = Modifier.weight(1f)) {
                    Text(
                        text = city.name,
                        style = MaterialTheme.typography.titleMedium,
                        color = MaterialTheme.colorScheme.onSurface
                    )
                    Text(
                        text = "UTC${cityZdt.offset} • ${cityZdt.toLocalDate()}",
                        style = MaterialTheme.typography.bodyMedium,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
                Text(
                    text = cityZdt.format(cityTimeFormatter),
                    fontSize = 30.sp,
                    fontWeight = FontWeight.Light,
                    color = MaterialTheme.colorScheme.onSurface
                )
            }
        }
    }
}

@Composable
private fun StopwatchTab(
    elapsedMs: Long,
    laps: List<StopwatchLap>
) {
    Column(
        modifier = Modifier
            .fillMaxSize()
            .padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(16.dp)
    ) {
        Box(
            modifier = Modifier
                .fillMaxWidth()
                .background(MaterialTheme.colorScheme.surface)
                .border(1.dp, MaterialTheme.colorScheme.outline)
                .padding(vertical = 32.dp, horizontal = 16.dp),
            contentAlignment = Alignment.Center
        ) {
            Text(
                text = AlarmSchedulerMath.formatStopwatch(elapsedMs),
                fontSize = 52.sp,
                fontWeight = FontWeight.Light,
                color = MaterialTheme.colorScheme.onSurface
            )
        }

        Text(
            text = "VOLTAS",
            style = MaterialTheme.typography.labelMedium,
            color = MaterialTheme.colorScheme.primary
        )

        if (laps.isEmpty()) {
            Box(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(MaterialTheme.colorScheme.surface)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .padding(16.dp)
            ) {
                Text(
                    text = "Nenhuma volta registrada.",
                    style = MaterialTheme.typography.bodyMedium,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }
        } else {
            LazyColumn(
                modifier = Modifier.weight(1f),
                verticalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                itemsIndexed(laps, key = { _, lap -> lap.number }) { _, lap ->
                    Row(
                        modifier = Modifier
                            .fillMaxWidth()
                            .background(MaterialTheme.colorScheme.surface)
                            .border(1.dp, MaterialTheme.colorScheme.outline)
                            .padding(horizontal = 16.dp, vertical = 12.dp),
                        horizontalArrangement = Arrangement.SpaceBetween,
                        verticalAlignment = Alignment.CenterVertically
                    ) {
                        Text(
                            text = String.format(Locale.US, "#%02d", lap.number),
                            style = MaterialTheme.typography.titleMedium,
                            color = MaterialTheme.colorScheme.primary
                        )
                        Text(
                            text = "+${AlarmSchedulerMath.formatStopwatch(lap.splitMs)}",
                            style = MaterialTheme.typography.bodyLarge,
                            color = MaterialTheme.colorScheme.onSurfaceVariant
                        )
                        Text(
                            text = AlarmSchedulerMath.formatStopwatch(lap.totalMs),
                            style = MaterialTheme.typography.titleMedium,
                            color = MaterialTheme.colorScheme.onSurface
                        )
                    }
                }
            }
        }
    }
}

@Composable
private fun TimerTab(
    remainingMs: Long,
    running: Boolean,
    finished: Boolean,
    onSelectPresetMs: (Long) -> Unit,
    onAdjustMs: (Long) -> Unit
) {
    val presets = listOf(
        "1m" to 60_000L,
        "5m" to 300_000L,
        "10m" to 600_000L,
        "15m" to 900_000L,
        "30m" to 1_800_000L
    )

    Column(
        modifier = Modifier
            .fillMaxSize()
            .padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(16.dp)
    ) {
        Box(
            modifier = Modifier
                .fillMaxWidth()
                .background(MaterialTheme.colorScheme.surface)
                .border(
                    1.dp,
                    if (finished) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.outline
                )
                .padding(vertical = 32.dp, horizontal = 16.dp),
            contentAlignment = Alignment.Center
        ) {
            Column(horizontalAlignment = Alignment.CenterHorizontally) {
                Text(
                    text = AlarmSchedulerMath.formatTimer(remainingMs),
                    fontSize = 56.sp,
                    fontWeight = FontWeight.Light,
                    color = MaterialTheme.colorScheme.onSurface
                )
                if (finished) {
                    Spacer(modifier = Modifier.height(8.dp))
                    Text(
                        text = "TEMPO ESGOTADO",
                        style = MaterialTheme.typography.labelMedium,
                        color = MaterialTheme.colorScheme.primary
                    )
                }
            }
        }

        Text(
            text = "PREDEFINIÇÕES",
            style = MaterialTheme.typography.labelMedium,
            color = MaterialTheme.colorScheme.primary
        )

        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            presets.forEach { (label, durationMs) ->
                Box(
                    modifier = Modifier
                        .weight(1f)
                        .height(42.dp)
                        .background(MaterialTheme.colorScheme.surface)
                        .border(1.dp, MaterialTheme.colorScheme.outline)
                        .clickable { onSelectPresetMs(durationMs) },
                    contentAlignment = Alignment.Center
                ) {
                    Text(
                        text = label,
                        style = MaterialTheme.typography.titleMedium,
                        color = MaterialTheme.colorScheme.onSurface
                    )
                }
            }
        }

        if (!running) {
            Text(
                text = "AJUSTE RÁPIDO",
                style = MaterialTheme.typography.labelMedium,
                color = MaterialTheme.colorScheme.onSurfaceVariant
            )
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                W10mFlatButton(
                    text = "-1m",
                    primary = false,
                    modifier = Modifier.weight(1f),
                    onClick = { onAdjustMs(-60_000L) }
                )
                W10mFlatButton(
                    text = "+10s",
                    primary = false,
                    modifier = Modifier.weight(1f),
                    onClick = { onAdjustMs(10_000L) }
                )
                W10mFlatButton(
                    text = "+1m",
                    primary = false,
                    modifier = Modifier.weight(1f),
                    onClick = { onAdjustMs(60_000L) }
                )
            }
        }
    }
}

@Composable
private fun WeatherTab(
    selectedCityIndex: Int,
    onSelectCity: (Int) -> Unit,
    snapshot: WeatherSnapshot?,
    loading: Boolean,
    error: String?,
    onRetry: () -> Unit
) {
    LazyColumn(
        modifier = Modifier.fillMaxSize(),
        contentPadding = PaddingValues(16.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp)
    ) {
        item {
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .horizontalScroll(rememberScrollState()),
                horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                WEATHER_CITIES.forEachIndexed { index, city ->
                    val selected = index == selectedCityIndex
                    Box(
                        modifier = Modifier
                            .background(
                                if (selected) MaterialTheme.colorScheme.primary
                                else MaterialTheme.colorScheme.surface
                            )
                            .border(1.dp, MaterialTheme.colorScheme.outline)
                            .clickable { onSelectCity(index) }
                            .padding(horizontal = 14.dp, vertical = 10.dp)
                    ) {
                        Text(
                            text = city.name,
                            style = MaterialTheme.typography.labelMedium,
                            color = if (selected) MaterialTheme.colorScheme.onPrimary
                            else MaterialTheme.colorScheme.onSurface
                        )
                    }
                }
            }
        }

        if (loading) {
            item {
                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .background(MaterialTheme.colorScheme.surface)
                        .border(1.dp, MaterialTheme.colorScheme.outline)
                        .padding(20.dp)
                ) {
                    Text(
                        text = "Consultando Open-Meteo...",
                        style = MaterialTheme.typography.bodyLarge,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
            }
        }

        if (error != null) {
            item {
                Column(
                    modifier = Modifier
                        .fillMaxWidth()
                        .background(MaterialTheme.colorScheme.surface)
                        .border(1.dp, MaterialTheme.colorScheme.primary)
                        .padding(16.dp),
                    verticalArrangement = Arrangement.spacedBy(10.dp)
                ) {
                    Text(
                        text = "MODO OFFLINE / ERRO DE REDE",
                        style = MaterialTheme.typography.labelMedium,
                        color = MaterialTheme.colorScheme.primary
                    )
                    Text(
                        text = error,
                        style = MaterialTheme.typography.bodyMedium,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                    W10mFlatButton(
                        text = "Tentar novamente",
                        primary = true,
                        modifier = Modifier.fillMaxWidth(),
                        onClick = onRetry
                    )
                }
            }
        }

        if (snapshot != null) {
            item {
                Column(
                    modifier = Modifier
                        .fillMaxWidth()
                        .background(MaterialTheme.colorScheme.surface)
                        .border(1.dp, MaterialTheme.colorScheme.outline)
                        .padding(20.dp),
                    verticalArrangement = Arrangement.spacedBy(4.dp)
                ) {
                    Text(
                        text = snapshot.cityName.uppercase(Locale.US),
                        style = MaterialTheme.typography.labelMedium,
                        color = MaterialTheme.colorScheme.primary
                    )
                    Text(
                        text = String.format(Locale.US, "%.1f°C", snapshot.tempC),
                        fontSize = 56.sp,
                        fontWeight = FontWeight.Light,
                        color = MaterialTheme.colorScheme.onSurface
                    )
                    Text(
                        text = snapshot.conditionLabel,
                        style = MaterialTheme.typography.titleLarge,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
            }

            if (snapshot.dailyForecasts.isNotEmpty()) {
                item {
                    Text(
                        text = "PREVISÃO 5 DIAS",
                        style = MaterialTheme.typography.labelMedium,
                        color = MaterialTheme.colorScheme.primary
                    )
                }

                items(snapshot.dailyForecasts, key = { it.dateIso }) { day ->
                    ForecastRow(day = day)
                }
            }
        }
    }
}

@Composable
private fun ForecastRow(day: DailyForecast) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .border(1.dp, MaterialTheme.colorScheme.outline)
            .padding(horizontal = 16.dp, vertical = 12.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Column(modifier = Modifier.weight(1f)) {
            Text(
                text = day.dateIso,
                style = MaterialTheme.typography.titleMedium,
                color = MaterialTheme.colorScheme.onSurface
            )
            Text(
                text = day.conditionLabel,
                style = MaterialTheme.typography.bodyMedium,
                color = MaterialTheme.colorScheme.onSurfaceVariant
            )
        }
        Text(
            text = String.format(Locale.US, "%.0f° / %.0f°", day.tempMaxC, day.tempMinC),
            style = MaterialTheme.typography.titleLarge,
            color = MaterialTheme.colorScheme.onSurface
        )
    }
}

@Composable
private fun W10mFlatButton(
    text: String,
    primary: Boolean,
    modifier: Modifier = Modifier,
    onClick: () -> Unit
) {
    Box(
        modifier = modifier
            .height(42.dp)
            .background(
                if (primary) MaterialTheme.colorScheme.primary
                else MaterialTheme.colorScheme.background
            )
            .border(1.dp, MaterialTheme.colorScheme.outline)
            .clickable { onClick() },
        contentAlignment = Alignment.Center
    ) {
        Text(
            text = text,
            style = MaterialTheme.typography.titleMedium,
            color = if (primary) MaterialTheme.colorScheme.onPrimary
            else MaterialTheme.colorScheme.onBackground
        )
    }
}

private fun formatRepeatSummary(repeatDays: Set<Int>): String {
    if (repeatDays.isEmpty()) return "Uma vez"
    if (repeatDays.size == 7) return "Todos os dias"
    if (repeatDays == setOf(1, 2, 3, 4, 5)) return "Seg a Sex"
    if (repeatDays == setOf(6, 7)) return "Fins de semana"
    val names = mapOf(
        1 to "Seg",
        2 to "Ter",
        3 to "Qua",
        4 to "Qui",
        5 to "Sex",
        6 to "Sáb",
        7 to "Dom"
    )
    return repeatDays.sorted().mapNotNull { names[it] }.joinToString(", ")
}

private fun checkNotificationPermission(context: Context): Boolean {
    return Build.VERSION.SDK_INT < Build.VERSION_CODES.TIRAMISU ||
        ContextCompat.checkSelfPermission(context, Manifest.permission.POST_NOTIFICATIONS) ==
        PackageManager.PERMISSION_GRANTED
}

private fun triggerTimerFinishedNotification(context: Context) {
    val intent = Intent(context, AlarmRingReceiver::class.java).apply {
        action = AlarmRingReceiver.ACTION_ALARM_RING
        putExtra(AlarmRingReceiver.EXTRA_ALARM_ID, 9999)
        putExtra(AlarmRingReceiver.EXTRA_ALARM_LABEL, "Temporizador concluído")
    }
    context.sendBroadcast(intent)
}

private fun loadAlarms(context: Context): List<AlarmEntry> {
    val prefs = context.getSharedPreferences(AlarmRingReceiver.PREFS_NAME, Context.MODE_PRIVATE)
    val raw = prefs.getString(AlarmRingReceiver.KEY_ALARMS_JSON, null)
    if (raw.isNullOrBlank()) {
        return listOf(
            AlarmEntry(
                id = 1001,
                hour = 7,
                minute = 0,
                label = "Despertar",
                repeatDays = setOf(1, 2, 3, 4, 5),
                enabled = false
            )
        )
    }
    return runCatching {
        val arr = JSONArray(raw)
        buildList {
            for (i in 0 until arr.length()) {
                val obj = arr.getJSONObject(i)
                val daysArr = obj.optJSONArray("repeatDays")
                val days = buildSet {
                    if (daysArr != null) {
                        for (j in 0 until daysArr.length()) {
                            add(daysArr.getInt(j))
                        }
                    }
                }
                add(
                    AlarmEntry(
                        id = obj.getInt("id"),
                        hour = obj.getInt("hour"),
                        minute = obj.getInt("minute"),
                        label = obj.optString("label", "Alarme"),
                        repeatDays = days,
                        enabled = obj.optBoolean("enabled", false)
                    )
                )
            }
        }
    }.getOrElse { emptyList() }
}

private fun saveAlarms(context: Context, alarms: List<AlarmEntry>) {
    val arr = JSONArray()
    alarms.forEach { alarm ->
        val daysArr = JSONArray()
        alarm.repeatDays.sorted().forEach { daysArr.put(it) }
        val obj = JSONObject().apply {
            put("id", alarm.id)
            put("hour", alarm.hour)
            put("minute", alarm.minute)
            put("label", alarm.label)
            put("repeatDays", daysArr)
            put("enabled", alarm.enabled)
        }
        arr.put(obj)
    }
    context.getSharedPreferences(AlarmRingReceiver.PREFS_NAME, Context.MODE_PRIVATE)
        .edit()
        .putString(AlarmRingReceiver.KEY_ALARMS_JSON, arr.toString())
        .apply()
}
