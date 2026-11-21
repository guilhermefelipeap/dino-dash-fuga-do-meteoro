package com.w10m.clockweather.data

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import org.json.JSONObject
import java.io.IOException
import java.net.HttpURLConnection
import java.net.URL
import java.util.Locale

data class DailyForecast(
    val dateIso: String,
    val weatherCode: Int,
    val conditionLabel: String,
    val tempMaxC: Double,
    val tempMinC: Double
)

data class WeatherSnapshot(
    val cityName: String,
    val tempC: Double,
    val conditionLabel: String,
    val dailyForecasts: List<DailyForecast>
)

object OpenMeteoClient {

    private const val CONNECT_TIMEOUT_MS = 8_000
    private const val READ_TIMEOUT_MS = 8_000

    suspend fun fetch(lat: Double, lon: Double, cityName: String): Result<WeatherSnapshot> {
        return withContext(Dispatchers.IO) {
            runCatching {
                val endpoint = String.format(
                    Locale.US,
                    "https://api.open-meteo.com/v1/forecast?latitude=%.4f&longitude=%.4f&current=temperature_2m,weather_code&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=5",
                    lat,
                    lon
                )
                val connection = (URL(endpoint).openConnection() as HttpURLConnection).apply {
                    requestMethod = "GET"
                    connectTimeout = CONNECT_TIMEOUT_MS
                    readTimeout = READ_TIMEOUT_MS
                    setRequestProperty("Accept", "application/json")
                    setRequestProperty("User-Agent", "W10mClockWeather/1.0")
                }

                try {
                    val code = connection.responseCode
                    if (code !in 200..299) {
                        throw IOException("HTTP $code ao consultar Open-Meteo")
                    }
                    val body = connection.inputStream.bufferedReader(Charsets.UTF_8).use { it.readText() }
                    parseOpenMeteoJson(body, cityName)
                } finally {
                    connection.disconnect()
                }
            }
        }
    }

    fun parseOpenMeteoJson(json: String, cityName: String): WeatherSnapshot {
        val root = JSONObject(json)

        val currentObj = root.optJSONObject("current")
        val legacyCurrentObj = root.optJSONObject("current_weather")

        val tempC = when {
            currentObj != null && currentObj.has("temperature_2m") -> currentObj.getDouble("temperature_2m")
            legacyCurrentObj != null && legacyCurrentObj.has("temperature") -> legacyCurrentObj.getDouble("temperature")
            else -> throw IllegalArgumentException("Missing current temperature in Open-Meteo response")
        }

        val currentCode = when {
            currentObj != null && currentObj.has("weather_code") -> currentObj.getInt("weather_code")
            legacyCurrentObj != null && legacyCurrentObj.has("weathercode") -> legacyCurrentObj.getInt("weathercode")
            else -> -1
        }

        val forecasts = mutableListOf<DailyForecast>()
        val dailyObj = root.optJSONObject("daily")
        if (dailyObj != null) {
            val times = dailyObj.optJSONArray("time")
            val codes = dailyObj.optJSONArray("weather_code")
            val maxTemps = dailyObj.optJSONArray("temperature_2m_max")
            val minTemps = dailyObj.optJSONArray("temperature_2m_min")

            if (times != null && maxTemps != null && minTemps != null) {
                val count = minOf(times.length(), maxTemps.length(), minTemps.length())
                for (i in 0 until count) {
                    val dayCode = if (codes != null && i < codes.length()) codes.optInt(i, -1) else -1
                    forecasts += DailyForecast(
                        dateIso = times.getString(i),
                        weatherCode = dayCode,
                        conditionLabel = weatherCodeToLabel(dayCode),
                        tempMaxC = maxTemps.getDouble(i),
                        tempMinC = minTemps.getDouble(i)
                    )
                }
            }
        }

        return WeatherSnapshot(
            cityName = cityName,
            tempC = tempC,
            conditionLabel = weatherCodeToLabel(currentCode),
            dailyForecasts = forecasts
        )
    }

    fun weatherCodeToLabel(code: Int): String = when (code) {
        0 -> "Céu limpo"
        1, 2 -> "Parcialmente nublado"
        3 -> "Nublado"
        45, 48 -> "Neblina"
        51, 53, 55, 56, 57 -> "Garoa"
        61, 63, 65, 66, 67 -> "Chuva"
        71, 73, 75, 77 -> "Neve"
        80, 81, 82 -> "Pancadas de chuva"
        85, 86 -> "Pancadas de neve"
        95, 96, 99 -> "Tempestade"
        else -> "Condição desconhecida"
    }
}
