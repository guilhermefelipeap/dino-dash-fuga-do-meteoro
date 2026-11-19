package com.wp.launcher.data

import android.content.Context
import androidx.datastore.core.DataStore
import androidx.datastore.preferences.core.Preferences
import androidx.datastore.preferences.core.edit
import androidx.datastore.preferences.core.stringPreferencesKey
import androidx.datastore.preferences.preferencesDataStore
import com.wp.launcher.domain.TileGridPacker
import com.wp.launcher.model.TileItem
import com.wp.launcher.model.TileKind
import com.wp.launcher.model.TileSize
import com.wp.launcher.ui.theme.MetroAppearance
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.map
import kotlinx.serialization.encodeToString
import kotlinx.serialization.json.Json

val Context.launcherDataStore: DataStore<Preferences> by preferencesDataStore(name = "metro_launcher_prefs")

class LauncherPreferencesRepository(
    private val dataStore: DataStore<Preferences>
) {
    private val json = Json { ignoreUnknownKeys = true }

    private val appearanceKey = stringPreferencesKey("metro_appearance_json")
    private val tilesKey = stringPreferencesKey("metro_tiles_json")
    private val weatherLocationKey = stringPreferencesKey("weather_location_json")
    private val cachedWeatherKey = stringPreferencesKey("cached_weather_json")

    val weatherLocationFlow: Flow<WeatherLocation> = dataStore.data.map { prefs ->
        val raw = prefs[weatherLocationKey]
        if (raw.isNullOrBlank()) {
            presetWeatherLocations.first()
        } else {
            runCatching { json.decodeFromString<WeatherLocation>(raw) }.getOrDefault(presetWeatherLocations.first())
        }
    }

    val cachedWeatherFlow: Flow<WeatherForecast?> = dataStore.data.map { prefs ->
        val raw = prefs[cachedWeatherKey]
        if (raw.isNullOrBlank()) null
        else runCatching { json.decodeFromString<WeatherForecast>(raw) }.getOrNull()
    }

    suspend fun saveWeatherLocation(location: WeatherLocation) {
        dataStore.edit { prefs ->
            prefs[weatherLocationKey] = json.encodeToString(location)
        }
    }

    suspend fun saveCachedWeather(forecast: WeatherForecast) {
        dataStore.edit { prefs ->
            prefs[cachedWeatherKey] = json.encodeToString(forecast)
        }
    }

    val appearanceFlow: Flow<MetroAppearance> = dataStore.data.map { prefs ->
        val raw = prefs[appearanceKey]
        if (raw.isNullOrBlank()) {
            MetroAppearance()
        } else {
            runCatching { json.decodeFromString<MetroAppearance>(raw) }.getOrDefault(MetroAppearance())
        }
    }

    val tilesFlow: Flow<List<TileItem>> = dataStore.data.map { prefs ->
        val raw = prefs[tilesKey]
        if (raw.isNullOrBlank()) {
            defaultTiles()
        } else {
            runCatching { json.decodeFromString<List<TileItem>>(raw) }
                .getOrElse { defaultTiles() }
                .let { TileGridPacker.pack(it) }
        }
    }

    suspend fun saveAppearance(appearance: MetroAppearance) {
        dataStore.edit { prefs ->
            prefs[appearanceKey] = json.encodeToString(appearance)
        }
    }

    suspend fun saveTiles(tiles: List<TileItem>) {
        val packed = TileGridPacker.pack(tiles)
        dataStore.edit { prefs ->
            prefs[tilesKey] = json.encodeToString(packed)
        }
    }

    fun defaultTiles(): List<TileItem> = TileGridPacker.pack(
        listOf(
            TileItem(
                id = "builtin_phone",
                label = "Telefone",
                kind = TileKind.PHONE,
                size = TileSize.MEDIUM
            ),
            TileItem(
                id = "builtin_people",
                label = "Pessoas",
                kind = TileKind.PEOPLE,
                size = TileSize.MEDIUM
            ),
            TileItem(
                id = "builtin_weather",
                label = "Clima",
                kind = TileKind.WEATHER,
                size = TileSize.WIDE
            ),
            TileItem(
                id = "builtin_clock",
                label = "Relógio",
                kind = TileKind.CLOCK,
                size = TileSize.MEDIUM
            ),
            TileItem(
                id = "builtin_settings",
                label = "Configurações",
                kind = TileKind.SETTINGS,
                size = TileSize.MEDIUM
            )
        )
    )
}
