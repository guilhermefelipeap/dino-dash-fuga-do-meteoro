package com.w10m.clockweather.domain

import com.w10m.clockweather.data.OpenMeteoClient
import com.w10m.clockweather.receiver.AlarmRingReceiver
import org.json.JSONArray
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test
import java.time.DayOfWeek
import java.time.ZoneId
import java.time.ZonedDateTime

class AlarmSchedulerMathTest {

    private val utc: ZoneId = ZoneId.of("UTC")

    @Test
    fun oneShotAlarmEarlierTodaySchedulesForTomorrow() {
        // Wednesday 2026-11-18 10:30:00 UTC
        val now = ZonedDateTime.of(2026, 11, 18, 10, 30, 0, 0, utc).toInstant().toEpochMilli()
        val expected = ZonedDateTime.of(2026, 11, 19, 7, 15, 0, 0, utc).toInstant().toEpochMilli()

        val actual = AlarmSchedulerMath.nextTriggerMillis(
            nowMillis = now,
            hour = 7,
            minute = 15,
            repeatDays = emptySet(),
            zone = utc
        )

        assertEquals(expected, actual)
    }

    @Test
    fun oneShotAlarmLaterTodaySchedulesForToday() {
        // Wednesday 2026-11-18 06:00:00 UTC
        val now = ZonedDateTime.of(2026, 11, 18, 6, 0, 0, 0, utc).toInstant().toEpochMilli()
        val expected = ZonedDateTime.of(2026, 11, 18, 7, 15, 0, 0, utc).toInstant().toEpochMilli()

        val actual = AlarmSchedulerMath.nextTriggerMillis(
            nowMillis = now,
            hour = 7,
            minute = 15,
            repeatDays = emptySet(),
            zone = utc
        )

        assertEquals(expected, actual)
    }

    @Test
    fun repeatingAlarmPicksNextMatchingWeekday() {
        // Wednesday 2026-11-18 10:30:00 UTC (DayOfWeek.WEDNESDAY.value == 3)
        val now = ZonedDateTime.of(2026, 11, 18, 10, 30, 0, 0, utc).toInstant().toEpochMilli()
        // Repeat on Monday (1) and Friday (5) -> next match is Friday 2026-11-20 08:00:00 UTC
        val expected = ZonedDateTime.of(2026, 11, 20, 8, 0, 0, 0, utc).toInstant().toEpochMilli()

        val actual = AlarmSchedulerMath.nextTriggerMillis(
            nowMillis = now,
            hour = 8,
            minute = 0,
            repeatDays = setOf(DayOfWeek.MONDAY.value, DayOfWeek.FRIDAY.value),
            zone = utc
        )

        assertEquals(expected, actual)
    }

    @Test
    fun repeatingAlarmOnlyTodayAndAlreadyPassedWrapsToNextWeek() {
        // Wednesday 2026-11-18 10:30:00 UTC
        val now = ZonedDateTime.of(2026, 11, 18, 10, 30, 0, 0, utc).toInstant().toEpochMilli()
        // Next Wednesday 2026-11-25 09:00:00 UTC
        val expected = ZonedDateTime.of(2026, 11, 25, 9, 0, 0, 0, utc).toInstant().toEpochMilli()

        val actual = AlarmSchedulerMath.nextTriggerMillis(
            nowMillis = now,
            hour = 9,
            minute = 0,
            repeatDays = setOf(DayOfWeek.WEDNESDAY.value),
            zone = utc
        )

        assertEquals(expected, actual)
    }

    @Test
    fun formatStopwatchAndTimerMatchExpectedStrings() {
        assertEquals("01:05.43", AlarmSchedulerMath.formatStopwatch(65430L))
        assertEquals("00:00.00", AlarmSchedulerMath.formatStopwatch(0L))
        assertEquals("01:01:01.05", AlarmSchedulerMath.formatStopwatch(3661050L))

        assertEquals("02:05", AlarmSchedulerMath.formatTimer(125000L))
        assertEquals("00:00", AlarmSchedulerMath.formatTimer(0L))
        assertEquals("01:01:05", AlarmSchedulerMath.formatTimer(3665000L))
    }

    @Test
    fun parseOpenMeteoJsonParsesCurrentAndFiveDayForecasts() {
        val sampleJson = """
            {
              "current": {
                "time": "2026-11-21T15:00",
                "temperature_2m": 24.6,
                "weather_code": 61
              },
              "daily": {
                "time": ["2026-11-21", "2026-11-22", "2026-11-23", "2026-11-24", "2026-11-25"],
                "weather_code": [61, 0, 2, 3, 95],
                "temperature_2m_max": [26.5, 29.0, 27.4, 24.1, 22.8],
                "temperature_2m_min": [18.2, 17.5, 19.0, 16.8, 15.4]
              }
            }
        """.trimIndent()

        val snapshot = OpenMeteoClient.parseOpenMeteoJson(sampleJson, "São Paulo")

        assertEquals("São Paulo", snapshot.cityName)
        assertEquals(24.6, snapshot.tempC, 0.001)
        assertTrue(snapshot.conditionLabel.isNotBlank())
        assertEquals(5, snapshot.dailyForecasts.size)

        assertEquals("2026-11-21", snapshot.dailyForecasts[0].dateIso)
        assertEquals(26.5, snapshot.dailyForecasts[0].tempMaxC, 0.001)
        assertEquals(18.2, snapshot.dailyForecasts[0].tempMinC, 0.001)

        assertEquals("2026-11-25", snapshot.dailyForecasts[4].dateIso)
        assertEquals(22.8, snapshot.dailyForecasts[4].tempMaxC, 0.001)
        assertEquals(15.4, snapshot.dailyForecasts[4].tempMinC, 0.001)
    }

    @Test
    fun disableAlarmInJsonDisablesOnlyMatchingAlarmId() {
        val raw = """
            [
              {"id": 1001, "hour": 7, "minute": 0, "label": "OneShot", "repeatDays": [], "enabled": true},
              {"id": 1002, "hour": 8, "minute": 30, "label": "Daily", "repeatDays": [1,2,3,4,5], "enabled": true}
            ]
        """.trimIndent()

        val updated = AlarmRingReceiver.disableAlarmInJson(raw, 1001)
        val arr = JSONArray(updated)

        assertEquals(2, arr.length())
        assertFalse(arr.getJSONObject(0).getBoolean("enabled"))
        assertTrue(arr.getJSONObject(1).getBoolean("enabled"))
    }
}
