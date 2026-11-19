package com.wp.launcher.ui.clockweather

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawingPadding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.pager.HorizontalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.RectangleShape
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.wp.launcher.data.ClockStatusProvider
import com.wp.launcher.data.LauncherPreferencesRepository
import com.wp.launcher.data.WeatherRepository
import com.wp.launcher.data.launcherDataStore
import com.wp.launcher.data.presetWeatherLocations
import com.wp.launcher.ui.theme.LocalMetroPalette
import com.wp.launcher.ui.theme.MetroAppearance
import com.wp.launcher.ui.theme.MetroTheme
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

class ClockWeatherActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        val initialTab = intent.getIntExtra("tab", 0).coerceIn(0, 1)
        val repo = LauncherPreferencesRepository(applicationContext.launcherDataStore)

        setContent {
            val appearance by repo.appearanceFlow.collectAsState(initial = MetroAppearance())
            MetroTheme(appearance = appearance) {
                ClockWeatherScreen(
                    prefsRepo = repo,
                    initialTab = initialTab,
                    onBack = { finish() }
                )
            }
        }
    }
}

@Composable
private fun ClockWeatherScreen(
    prefsRepo: LauncherPreferencesRepository,
    initialTab: Int,
    onBack: () -> Unit
) {
    val palette = LocalMetroPalette.current
    val context = LocalContext.current
    val clockProvider = remember { ClockStatusProvider(context) }
    val weatherRepo = remember { WeatherRepository() }
    val pagerState = rememberPagerState(initialPage = initialTab, pageCount = { 2 })
    val scope = rememberCoroutineScope()
    val tabs = listOf("relógio", "clima")

    val selectedLocation by prefsRepo.weatherLocationFlow.collectAsState(initial = presetWeatherLocations.first())
    val cachedForecast by prefsRepo.cachedWeatherFlow.collectAsState(initial = null)

    var nowMillis by remember { mutableStateOf(System.currentTimeMillis()) }
    var nextAlarm by remember { mutableStateOf(clockProvider.getNextAlarmFormatted()) }
    var weatherError by remember { mutableStateOf(false) }
    var showCityMenu by remember { mutableStateOf(false) }

    LaunchedEffect(Unit) {
        while (true) {
            nowMillis = System.currentTimeMillis()
            nextAlarm = clockProvider.getNextAlarmFormatted()
            delay(1000L)
        }
    }

    LaunchedEffect(selectedLocation) {
        weatherRepo.fetchWeather(
            latitude = selectedLocation.latitude,
            longitude = selectedLocation.longitude,
            cityName = selectedLocation.cityName
        ).onSuccess {
            weatherError = false
            prefsRepo.saveCachedWeather(it)
        }.onFailure {
            weatherError = true
        }
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(palette.background)
            .safeDrawingPadding()
            .padding(horizontal = 16.dp, vertical = 12.dp)
    ) {
        Row(verticalAlignment = Alignment.CenterVertically) {
            IconButton(onClick = onBack) {
                Icon(Icons.AutoMirrored.Filled.ArrowBack, contentDescription = "Voltar", tint = palette.onBackground)
            }
            Text("RELÓGIO & CLIMA", color = palette.accent, fontSize = 13.sp, fontWeight = FontWeight.Bold)
        }

        Row(
            modifier = Modifier
                .fillMaxWidth()
                .padding(vertical = 8.dp),
            horizontalArrangement = Arrangement.spacedBy(24.dp)
        ) {
            tabs.forEachIndexed { idx, title ->
                val selected = pagerState.currentPage == idx
                Text(
                    text = title,
                    color = if (selected) palette.onBackground else palette.secondaryText,
                    fontSize = 32.sp,
                    fontWeight = FontWeight.Light,
                    modifier = Modifier.clickable {
                        scope.launch { pagerState.animateScrollToPage(idx) }
                    }
                )
            }
        }

        HorizontalPager(state = pagerState, modifier = Modifier.fillMaxSize()) { page ->
            if (page == 0) {
                val timeStr = SimpleDateFormat("HH:mm:ss", Locale.getDefault()).format(Date(nowMillis))
                val dateStr = SimpleDateFormat("EEEE, dd 'de' MMMM", Locale("pt", "BR")).format(Date(nowMillis))
                Column(
                    modifier = Modifier
                        .fillMaxSize()
                        .padding(top = 24.dp)
                ) {
                    Text(timeStr, color = palette.onBackground, fontSize = 54.sp, fontWeight = FontWeight.Light)
                    Text(dateStr, color = palette.secondaryText, fontSize = 20.sp, fontWeight = FontWeight.Light)
                    Spacer(modifier = Modifier.height(28.dp))
                    Text("próximo alarme do sistema", color = palette.secondaryText, fontSize = 14.sp)
                    Text(
                        text = nextAlarm ?: "nenhum alarme agendado",
                        color = palette.onBackground,
                        fontSize = 22.sp,
                        fontWeight = FontWeight.Light,
                        modifier = Modifier.padding(vertical = 6.dp)
                    )
                    Spacer(modifier = Modifier.height(20.dp))
                    Button(
                        onClick = { clockProvider.openSetAlarm() },
                        shape = RectangleShape,
                        colors = ButtonDefaults.buttonColors(containerColor = palette.accent),
                        modifier = Modifier.fillMaxWidth()
                    ) {
                        Text("novo alarme", color = Color.White)
                    }
                    Spacer(modifier = Modifier.height(10.dp))
                    Button(
                        onClick = { clockProvider.openAllAlarms() },
                        shape = RectangleShape,
                        colors = ButtonDefaults.buttonColors(containerColor = palette.cardBackground),
                        modifier = Modifier.fillMaxWidth()
                    ) {
                        Text("ver todos os alarmes no relógio", color = palette.onBackground)
                    }
                }
            } else {
                Column(
                    modifier = Modifier
                        .fillMaxSize()
                        .padding(top = 16.dp)
                ) {
                    Box {
                        Text(
                            text = "${selectedLocation.cityName} (trocar cidade)",
                            color = palette.accent,
                            fontSize = 16.sp,
                            modifier = Modifier
                                .clickable { showCityMenu = true }
                                .padding(bottom = 8.dp)
                        )
                        DropdownMenu(
                            expanded = showCityMenu,
                            onDismissRequest = { showCityMenu = false }
                        ) {
                            presetWeatherLocations.forEach { loc ->
                                DropdownMenuItem(
                                    text = { Text(loc.cityName) },
                                    onClick = {
                                        showCityMenu = false
                                        scope.launch { prefsRepo.saveWeatherLocation(loc) }
                                    }
                                )
                            }
                        }
                    }

                    val current = cachedForecast
                    if (current == null) {
                        Text(
                            text = if (weatherError) "Sem conexão para atualizar o clima." else "Carregando previsão...",
                            color = palette.secondaryText,
                            fontSize = 18.sp
                        )
                    } else {
                        Text(
                            text = "${current.currentTempC.toInt()}°C",
                            color = palette.onBackground,
                            fontSize = 58.sp,
                            fontWeight = FontWeight.Light
                        )
                        Text(current.conditionLabel, color = palette.accent, fontSize = 22.sp, fontWeight = FontWeight.Light)
                        Spacer(modifier = Modifier.height(20.dp))
                        LazyColumn(verticalArrangement = Arrangement.spacedBy(10.dp)) {
                            items(current.dailyMinMax) { day ->
                                Row(
                                    modifier = Modifier
                                        .fillMaxWidth()
                                        .background(palette.cardBackground)
                                        .padding(14.dp),
                                    horizontalArrangement = Arrangement.SpaceBetween
                                ) {
                                    Column {
                                        Text(day.dateIso, color = palette.onBackground, fontSize = 16.sp)
                                        Text(day.conditionLabel, color = palette.secondaryText, fontSize = 13.sp)
                                    }
                                    Text(
                                        text = "${day.minTempC.toInt()}° / ${day.maxTempC.toInt()}°",
                                        color = palette.onBackground,
                                        fontSize = 18.sp,
                                        fontWeight = FontWeight.Light
                                    )
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}
