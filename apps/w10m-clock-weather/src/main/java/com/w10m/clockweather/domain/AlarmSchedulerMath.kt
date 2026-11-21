package com.w10m.clockweather.domain

import java.time.Instant
import java.time.ZoneId
import java.util.Locale

object AlarmSchedulerMath {

    fun nextTriggerMillis(
        nowMillis: Long,
        hour: Int,
        minute: Int,
        repeatDays: Set<Int>,
        zone: ZoneId = ZoneId.systemDefault()
    ): Long {
        val safeHour = hour.coerceIn(0, 23)
        val safeMinute = minute.coerceIn(0, 59)
        val nowZdt = Instant.ofEpochMilli(nowMillis).atZone(zone)
        val baseDate = nowZdt.toLocalDate()
        val validRepeatDays = repeatDays.filter { it in 1..7 }.toSet()

        if (validRepeatDays.isEmpty()) {
            val todayCandidate = baseDate
                .atTime(safeHour, safeMinute)
                .atZone(zone)
                .toInstant()
                .toEpochMilli()
            if (todayCandidate > nowMillis) {
                return todayCandidate
            }
            return baseDate
                .plusDays(1)
                .atTime(safeHour, safeMinute)
                .atZone(zone)
                .toInstant()
                .toEpochMilli()
        }

        for (dayOffset in 0L..7L) {
            val candidateDate = baseDate.plusDays(dayOffset)
            if (candidateDate.dayOfWeek.value in validRepeatDays) {
                val candidateMillis = candidateDate
                    .atTime(safeHour, safeMinute)
                    .atZone(zone)
                    .toInstant()
                    .toEpochMilli()
                if (candidateMillis > nowMillis) {
                    return candidateMillis
                }
            }
        }

        return baseDate
            .plusDays(7)
            .atTime(safeHour, safeMinute)
            .atZone(zone)
            .toInstant()
            .toEpochMilli()
    }

    fun formatStopwatch(elapsedMs: Long): String {
        val clamped = elapsedMs.coerceAtLeast(0L)
        val centis = (clamped / 10L) % 100L
        val totalSeconds = clamped / 1000L
        val seconds = totalSeconds % 60L
        val minutes = (totalSeconds / 60L) % 60L
        val hours = totalSeconds / 3600L

        return if (hours > 0L) {
            String.format(Locale.US, "%02d:%02d:%02d.%02d", hours, minutes, seconds, centis)
        } else {
            String.format(Locale.US, "%02d:%02d.%02d", minutes, seconds, centis)
        }
    }

    fun formatTimer(remainingMs: Long): String {
        val clamped = remainingMs.coerceAtLeast(0L)
        val totalSeconds = clamped / 1000L
        val seconds = totalSeconds % 60L
        val minutes = (totalSeconds / 60L) % 60L
        val hours = totalSeconds / 3600L

        return if (hours > 0L) {
            String.format(Locale.US, "%02d:%02d:%02d", hours, minutes, seconds)
        } else {
            String.format(Locale.US, "%02d:%02d", minutes, seconds)
        }
    }
}
