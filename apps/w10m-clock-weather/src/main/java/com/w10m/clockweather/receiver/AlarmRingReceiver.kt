package com.w10m.clockweather.receiver

import android.Manifest
import android.app.AlarmManager
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.media.AudioAttributes
import android.media.RingtoneManager
import android.os.Build
import androidx.core.app.NotificationCompat
import androidx.core.content.ContextCompat
import com.w10m.clockweather.domain.AlarmSchedulerMath
import com.w10m.clockweather.ui.ClockWeatherActivity
import org.json.JSONArray
import java.util.Locale

class AlarmRingReceiver : BroadcastReceiver() {

    override fun onReceive(context: Context, intent: Intent?) {
        val action = intent?.action
        val alarmId = intent?.getIntExtra(EXTRA_ALARM_ID, DEFAULT_ALARM_ID) ?: DEFAULT_ALARM_ID
        val notificationManager =
            context.getSystemService(Context.NOTIFICATION_SERVICE) as? NotificationManager ?: return

        if (action == ACTION_DISMISS_ALARM) {
            notificationManager.cancel(alarmId)
            return
        }

        val label = intent?.getStringExtra(EXTRA_ALARM_LABEL)?.takeIf { it.isNotBlank() } ?: "Alarme"
        val hour = intent?.getIntExtra(EXTRA_ALARM_HOUR, -1) ?: -1
        val minute = intent?.getIntExtra(EXTRA_ALARM_MINUTE, -1) ?: -1
        val repeatDays = intent?.getIntArrayExtra(EXTRA_ALARM_REPEAT_DAYS)?.toSet() ?: emptySet()

        ensureChannel(notificationManager)

        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.TIRAMISU ||
            ContextCompat.checkSelfPermission(context, Manifest.permission.POST_NOTIFICATIONS) ==
            PackageManager.PERMISSION_GRANTED
        ) {
            val openIntent = Intent(context, ClockWeatherActivity::class.java).apply {
                flags = Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TOP
            }
            val openPending = PendingIntent.getActivity(
                context,
                alarmId,
                openIntent,
                PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
            )

            val dismissIntent = Intent(context, AlarmRingReceiver::class.java).apply {
                this.action = ACTION_DISMISS_ALARM
                putExtra(EXTRA_ALARM_ID, alarmId)
            }
            val dismissPending = PendingIntent.getBroadcast(
                context,
                alarmId + DISMISS_REQUEST_OFFSET,
                dismissIntent,
                PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
            )

            val timeText = if (hour in 0..23 && minute in 0..59) {
                String.format(Locale.US, "%02d:%02d", hour, minute)
            } else {
                "Alarme disparado"
            }

            val notification = NotificationCompat.Builder(context, CHANNEL_ID)
                .setSmallIcon(android.R.drawable.ic_lock_idle_alarm)
                .setContentTitle(label)
                .setContentText(timeText)
                .setPriority(NotificationCompat.PRIORITY_HIGH)
                .setCategory(NotificationCompat.CATEGORY_ALARM)
                .setAutoCancel(true)
                .setContentIntent(openPending)
                .addAction(0, "Dispensar", dismissPending)
                .build()

            notificationManager.notify(alarmId, notification)
        }

        if (hour in 0..23 && minute in 0..59) {
            if (repeatDays.isNotEmpty()) {
                scheduleNextAlarm(
                    context = context,
                    alarmId = alarmId,
                    label = label,
                    hour = hour,
                    minute = minute,
                    repeatDays = repeatDays,
                    minLeadMs = 60_000L
                )
            } else {
                markOneShotAlarmDisabled(context, alarmId)
            }
        }
    }

    private fun ensureChannel(notificationManager: NotificationManager) {
        if (notificationManager.getNotificationChannel(CHANNEL_ID) != null) return
        val soundUri = RingtoneManager.getDefaultUri(RingtoneManager.TYPE_ALARM)
            ?: RingtoneManager.getDefaultUri(RingtoneManager.TYPE_NOTIFICATION)
        val audioAttrs = AudioAttributes.Builder()
            .setUsage(AudioAttributes.USAGE_ALARM)
            .setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION)
            .build()
        val channel = NotificationChannel(
            CHANNEL_ID,
            "Alarmes W10M",
            NotificationManager.IMPORTANCE_HIGH
        ).apply {
            description = "Notificações de alarmes e temporizador"
            enableVibration(true)
            setSound(soundUri, audioAttrs)
        }
        notificationManager.createNotificationChannel(channel)
    }

    companion object {
        const val ACTION_ALARM_RING = "com.w10m.clockweather.ACTION_ALARM_RING"
        const val ACTION_DISMISS_ALARM = "com.w10m.clockweather.ACTION_DISMISS_ALARM"
        const val EXTRA_ALARM_ID = "alarm_id"
        const val EXTRA_ALARM_LABEL = "alarm_label"
        const val EXTRA_ALARM_HOUR = "alarm_hour"
        const val EXTRA_ALARM_MINUTE = "alarm_minute"
        const val EXTRA_ALARM_REPEAT_DAYS = "alarm_repeat_days"
        const val CHANNEL_ID = "w10m_alarms"
        const val PREFS_NAME = "w10m_clock_weather_prefs"
        const val KEY_ALARMS_JSON = "alarms_json"
        private const val DEFAULT_ALARM_ID = 1001
        private const val DISMISS_REQUEST_OFFSET = 50_000

        fun disableAlarmInJson(rawJson: String, alarmId: Int): String {
            return runCatching {
                val arr = JSONArray(rawJson)
                for (i in 0 until arr.length()) {
                    val obj = arr.optJSONObject(i) ?: continue
                    if (obj.optInt("id", Int.MIN_VALUE) == alarmId) {
                        obj.put("enabled", false)
                    }
                }
                arr.toString()
            }.getOrElse { rawJson }
        }

        private fun markOneShotAlarmDisabled(context: Context, alarmId: Int) {
            val prefs = context.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE)
            val raw = prefs.getString(KEY_ALARMS_JSON, null) ?: return
            val updated = disableAlarmInJson(raw, alarmId)
            if (updated != raw) {
                prefs.edit().putString(KEY_ALARMS_JSON, updated).apply()
            }
        }

        fun buildAlarmPendingIntent(
            context: Context,
            alarmId: Int,
            label: String,
            hour: Int,
            minute: Int,
            repeatDays: Set<Int>
        ): PendingIntent {
            val intent = Intent(context, AlarmRingReceiver::class.java).apply {
                action = ACTION_ALARM_RING
                putExtra(EXTRA_ALARM_ID, alarmId)
                putExtra(EXTRA_ALARM_LABEL, label)
                putExtra(EXTRA_ALARM_HOUR, hour)
                putExtra(EXTRA_ALARM_MINUTE, minute)
                putExtra(EXTRA_ALARM_REPEAT_DAYS, repeatDays.toIntArray())
            }
            return PendingIntent.getBroadcast(
                context,
                alarmId,
                intent,
                PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
            )
        }

        fun scheduleNextAlarm(
            context: Context,
            alarmId: Int,
            label: String,
            hour: Int,
            minute: Int,
            repeatDays: Set<Int>,
            minLeadMs: Long = 0L
        ): Long {
            val alarmManager = context.getSystemService(Context.ALARM_SERVICE) as? AlarmManager ?: return 0L
            val triggerAt = AlarmSchedulerMath.nextTriggerMillis(
                nowMillis = System.currentTimeMillis() + minLeadMs,
                hour = hour,
                minute = minute,
                repeatDays = repeatDays
            )
            val pending = buildAlarmPendingIntent(context, alarmId, label, hour, minute, repeatDays)
            val canExact = Build.VERSION.SDK_INT < Build.VERSION_CODES.S || alarmManager.canScheduleExactAlarms()
            if (canExact) {
                alarmManager.setExactAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, triggerAt, pending)
            } else {
                alarmManager.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, triggerAt, pending)
            }
            return triggerAt
        }

        fun cancelAlarm(context: Context, alarmId: Int) {
            val alarmManager = context.getSystemService(Context.ALARM_SERVICE) as? AlarmManager ?: return
            val pending = buildAlarmPendingIntent(context, alarmId, "", 0, 0, emptySet())
            alarmManager.cancel(pending)
            pending.cancel()
        }
    }
}
