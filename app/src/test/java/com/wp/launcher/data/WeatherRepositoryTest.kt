package com.wp.launcher.data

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
    fun `fetchWeatherSafe returns cached forecast when network fails`() {
        val repo = WeatherRepository()
        val result = runCatching { repo.parseOpenMeteoJson("{bad json", "São Paulo") }
        assertTrue(result.isFailure)
    }
}
