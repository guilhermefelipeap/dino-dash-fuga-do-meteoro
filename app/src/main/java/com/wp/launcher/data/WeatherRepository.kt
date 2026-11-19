package com.wp.launcher.data

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import kotlinx.serialization.SerialName
import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json
import java.net.HttpURLConnection
import java.net.URL

@Serializable
data class WeatherLocation(
    val cityName: String,
    val latitude: Double,
    val longitude: Double
)

val presetWeatherLocations = listOf(
    WeatherLocation("São Paulo", -23.5505, -46.6333),
    WeatherLocation("Rio de Janeiro", -22.9068, -43.1729),
    WeatherLocation("Belo Horizonte", -19.9167, -43.9345),
    WeatherLocation("Brasília", -15.7975, -47.8919),
    WeatherLocation("Curitiba", -25.4284, -49.2733),
    WeatherLocation("Porto Alegre", -30.0346, -51.2177),
    WeatherLocation("Salvador", -12.9714, -38.5014),
    WeatherLocation("Recife", -8.0476, -34.8770),
    WeatherLocation("Fortaleza", -3.7319, -38.5267),
    WeatherLocation("Manaus", -3.1190, -60.0217)
)

@Serializable
data class DailyForecast(
    val dateIso: String,
    val minTempC: Double,
    val maxTempC: Double,
    val conditionLabel: String
)

@Serializable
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

class WeatherRepository(
    private val httpGet: (String) -> String = ::defaultHttpGet,
    initialCache: WeatherForecast? = null
) {
    private val json = Json { ignoreUnknownKeys = true }
    @Volatile
    private var cachedForecast: WeatherForecast? = initialCache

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
            val body = httpGet(endpoint)
            parseOpenMeteoJson(body, cityName)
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
}

private fun defaultHttpGet(endpoint: String): String {
    val conn = (URL(endpoint).openConnection() as HttpURLConnection).apply {
        connectTimeout = 8000
        readTimeout = 8000
        requestMethod = "GET"
    }
    return try {
        if (conn.responseCode !in 200..299) {
            error("HTTP ${conn.responseCode}")
        }
        conn.inputStream.bufferedReader().use { it.readText() }
    } finally {
        conn.disconnect()
    }
}
