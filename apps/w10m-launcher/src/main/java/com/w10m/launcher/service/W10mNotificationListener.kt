package com.w10m.launcher.service

import android.app.Notification
import android.service.notification.NotificationListenerService
import android.service.notification.StatusBarNotification
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update

data class LiveTileData(
    val packageName: String,
    val count: Int,
    val latestTitle: String = "",
    val latestText: String = "",
    val updatedAtMillis: Long = System.currentTimeMillis()
)

class W10mNotificationListener : NotificationListenerService() {

    override fun onListenerConnected() {
        super.onListenerConnected()
        refreshFromActiveNotifications()
    }

    override fun onNotificationPosted(sbn: StatusBarNotification?) {
        if (sbn == null) return
        if (!refreshFromActiveNotifications()) {
            val extras = sbn.notification?.extras
            val title = extras?.getCharSequence(Notification.EXTRA_TITLE)?.toString().orEmpty()
            val text = extras?.getCharSequence(Notification.EXTRA_TEXT)?.toString().orEmpty()
            recordNotification(
                packageName = sbn.packageName,
                title = title,
                text = text,
                timestamp = sbn.postTime
            )
        }
    }

    override fun onNotificationRemoved(sbn: StatusBarNotification?) {
        if (sbn == null) return
        if (!refreshFromActiveNotifications()) {
            decrementNotification(sbn.packageName)
        }
    }

    private fun refreshFromActiveNotifications(): Boolean {
        return runCatching {
            val active = activeNotifications ?: return@runCatching false
            val grouped = active.groupBy { it.packageName }
            val snapshot = grouped.mapValues { (pkg, list) ->
                val latest = list.maxByOrNull { it.postTime }
                val extras = latest?.notification?.extras
                val title = extras?.getCharSequence(Notification.EXTRA_TITLE)?.toString().orEmpty()
                val text = extras?.getCharSequence(Notification.EXTRA_TEXT)?.toString().orEmpty()
                LiveTileData(
                    packageName = pkg,
                    count = list.size,
                    latestTitle = title,
                    latestText = text,
                    updatedAtMillis = latest?.postTime ?: System.currentTimeMillis()
                )
            }
            _liveTiles.value = snapshot
            true
        }.getOrDefault(false)
    }

    companion object {
        private val _liveTiles = MutableStateFlow<Map<String, LiveTileData>>(emptyMap())
        val liveTiles: StateFlow<Map<String, LiveTileData>> = _liveTiles.asStateFlow()

        fun recordNotification(
            packageName: String,
            title: String,
            text: String,
            timestamp: Long = System.currentTimeMillis()
        ) {
            if (packageName.isBlank()) return
            _liveTiles.update { current ->
                val existing = current[packageName]
                current + (
                    packageName to LiveTileData(
                        packageName = packageName,
                        count = (existing?.count ?: 0) + 1,
                        latestTitle = title,
                        latestText = text,
                        updatedAtMillis = timestamp
                    )
                )
            }
        }

        fun decrementNotification(packageName: String) {
            if (packageName.isBlank()) return
            _liveTiles.update { current ->
                val existing = current[packageName] ?: return@update current
                if (existing.count <= 1) {
                    current - packageName
                } else {
                    current + (packageName to existing.copy(count = existing.count - 1))
                }
            }
        }

        fun clearAll() {
            _liveTiles.value = emptyMap()
        }
    }
}
