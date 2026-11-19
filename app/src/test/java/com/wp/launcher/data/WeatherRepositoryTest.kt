package com.wp.launcher.data

import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class WeatherRepositoryTest {

    @Test
    fun `parseOpenMeteoJson extracts current temp, condition label, and daily forecast`() {
        val sampleJson = """
            {
              "current": {
                "temperature_2m": 26.4,
                "weather_code": 2
              },
              "daily": {
                "time": ["2026-11-18", "2026-11-19"],
                "temperature_2m_min": [18.0, 19.5],
                "temperature_2m_max": [28.0, 29.2],
                "weather_code": [0, 61]
              }
            }
        """.trimIndent()

        val repo = WeatherRepository()
        val forecast = repo.parseOpenMeteoJson(sampleJson, "São Paulo")
        assertEquals("São Paulo", forecast.cityName)
        assertEquals(26.4, forecast.currentTempC, 0.01)
        assertEquals("Parcialmente nublado", forecast.conditionLabel)
        assertEquals(2, forecast.dailyMinMax.size)
        assertEquals("Céu limpo", forecast.dailyMinMax[0].conditionLabel)
        assertEquals("Chuva leve", forecast.dailyMinMax[1].conditionLabel)
    }

    @Test
    fun `fetchWeather returns fallback cached forecast when network fails`() = runTest {
        val cached = WeatherForecast(
            cityName = "Curitiba",
            currentTempC = 19.0,
            conditionLabel = "Nublado",
            dailyMinMax = emptyList()
        )
        val repo = WeatherRepository(
            httpGet = { error("offline") },
            initialCache = cached
        )
        val result = repo.fetchWeather(-25.4284, -49.2733, "Curitiba")
        assertTrue(result.isSuccess)
        assertEquals("Curitiba", result.getOrNull()?.cityName)
        assertEquals(19.0, result.getOrNull()?.currentTempC ?: 0.0, 0.01)
    }
}
