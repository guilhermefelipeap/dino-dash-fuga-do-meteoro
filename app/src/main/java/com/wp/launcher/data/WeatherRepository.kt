package com.wp.launcher.data

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import kotlinx.serialization.SerialName
import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json
import java.net.HttpURLConnection
import java.net.URL

data class DailyForecast(
    val dateIso: String,
    val minTempC: Double,
    val maxTempC: Double,
    val conditionLabel: String
)

data class WeatherForecast(
    val cityName: String,
    val currentTempC: Double,
    val conditionLabel: String,
    val dailyMinMax: List<DailyForecast>
)

@Serializable
private data class OpenMeteoResponse(
    val current: CurrentBlock,
    val daily: DailyBlock
)

@Serializable
private data class CurrentBlock(
    @SerialName("temperature_2m") val temperature2m: Double,
    @SerialName("weather_code") val weatherCode: Int
)

@Serializable
private data class DailyBlock(
    val time: List<String>,
    @SerialName("temperature_2m_min") val minTemps: List<Double>,
    @SerialName("temperature_2m_max") val maxTemps: List<Double>,
    @SerialName("weather_code") val weatherCodes: List<Int>
)

class WeatherRepository {
    private val json = Json { ignoreUnknownKeys = true }
    @Volatile
    private var cachedForecast: WeatherForecast? = null

    suspend fun fetchWeather(
        latitude: Double = -23.5505,
        longitude: Double = -46.6333,
        cityName: String = "São Paulo"
    ): Result<WeatherForecast> = withContext(Dispatchers.IO) {
        val result = runCatching {
            val endpoint = "https://api.open-meteo.com/v1/forecast" +
                "?latitude=$latitude&longitude=$longitude" +
                "&current=temperature_2m,weather_code" +
                "&daily=weather_code,temperature_2m_max,temperature_2m_min" +
                "&timezone=auto"
            val conn = (URL(endpoint).openConnection() as HttpURLConnection).apply {
                connectTimeout = 8000
                readTimeout = 8000
                requestMethod = "GET"
            }
            conn.useDisconnect {
                if (conn.responseCode !in 200..299) {
                    error("HTTP ${conn.responseCode}")
                }
                val body = conn.inputStream.bufferedReader().use { it.readText() }
                parseOpenMeteoJson(body, cityName)
            }
        }
        result.onSuccess { cachedForecast = it }
        if (result.isFailure && cachedForecast != null) {
            Result.success(cachedForecast!!)
        } else {
            result
        }
    }

    fun parseOpenMeteoJson(rawJson: String, cityName: String): WeatherForecast {
        val parsed = json.decodeFromString<OpenMeteoResponse>(rawJson)
        val count = listOf(
            parsed.daily.time.size,
            parsed.daily.minTemps.size,
            parsed.daily.maxTemps.size,
            parsed.daily.weatherCodes.size
        ).minOrNull() ?: 0

        val dailyList = (0 until count).map { idx ->
            DailyForecast(
                dateIso = parsed.daily.time[idx],
                minTempC = parsed.daily.minTemps[idx],
                maxTempC = parsed.daily.maxTemps[idx],
                conditionLabel = wmoCodeToPortuguese(parsed.daily.weatherCodes[idx])
            )
        }

        return WeatherForecast(
            cityName = cityName,
            currentTempC = parsed.current.temperature2m,
            conditionLabel = wmoCodeToPortuguese(parsed.current.weatherCode),
            dailyMinMax = dailyList
        )
    }

    private fun wmoCodeToPortuguese(code: Int): String = when (code) {
        0 -> "Céu limpo"
        1 -> "Predominantemente limpo"
        2 -> "Parcialmente nublado"
        3 -> "Nublado"
        45, 48 -> "Nevoeiro"
        51, 53, 55 -> "Garoa"
        61 -> "Chuva leve"
        63, 65 -> "Chuva"
        80, 81, 82 -> "Pancadas de chuva"
        95, 96, 99 -> "Tempestade"
        else -> "Variável"
    }

    private inline fun <T> HttpURLConnection.useDisconnect(block: () -> T): T {
        return try {
            block()
        } finally {
            disconnect()
        }
    }
}
