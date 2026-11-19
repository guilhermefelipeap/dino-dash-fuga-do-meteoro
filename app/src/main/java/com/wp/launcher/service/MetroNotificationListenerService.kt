package com.wp.launcher.service

import android.app.Notification
import android.service.notification.NotificationListenerService
import android.service.notification.StatusBarNotification
import com.wp.launcher.data.NotificationStore
import com.wp.launcher.data.RawNotificationEntry

class MetroNotificationListenerService : NotificationListenerService() {

    override fun onListenerConnected() {
        super.onListenerConnected()
        publishCurrentNotifications()
    }

    override fun onNotificationPosted(sbn: StatusBarNotification?) {
        publishCurrentNotifications()
    }

    override fun onNotificationRemoved(sbn: StatusBarNotification?) {
        publishCurrentNotifications()
    }

    private fun publishCurrentNotifications() {
        val active = runCatching { activeNotifications }.getOrNull() ?: return
        val entries = active.map { sbn ->
            val extras = sbn.notification.extras
            val flags = sbn.notification.flags
            RawNotificationEntry(
                key = sbn.key,
                packageName = sbn.packageName,
                title = extras.getCharSequence(Notification.EXTRA_TITLE)?.toString(),
                text = extras.getCharSequence(Notification.EXTRA_TEXT)?.toString(),
                isOngoing = (flags and Notification.FLAG_ONGOING_EVENT) != 0,
                isGroupSummary = (flags and Notification.FLAG_GROUP_SUMMARY) != 0
            )
        }
        NotificationStore.updateFromEntries(entries)
    }
}
