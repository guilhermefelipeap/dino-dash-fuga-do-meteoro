package com.wp.launcher.data

import android.app.AlarmManager
import android.content.Context
import android.content.Intent
import android.provider.AlarmClock
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

class ClockStatusProvider(private val context: Context) {

    fun getNextAlarmFormatted(): String? {
        val alarmManager = context.getSystemService(Context.ALARM_SERVICE) as? AlarmManager ?: return null
        val next = runCatching { alarmManager.nextAlarmClock }.getOrNull() ?: return null
        val formatter = SimpleDateFormat("EEE, HH:mm", Locale.getDefault())
        return formatter.format(Date(next.triggerTime))
    }

    fun openSetAlarm() {
        val intent = Intent(AlarmClock.ACTION_SET_ALARM).apply {
            addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
        }
        runCatching { context.startActivity(intent) }
    }

    fun openAllAlarms() {
        val intent = Intent(AlarmClock.ACTION_SHOW_ALARMS).apply {
            addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
        }
        runCatching { context.startActivity(intent) }
    }
}
