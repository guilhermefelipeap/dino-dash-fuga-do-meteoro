package com.wp.launcher.data

import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow

data class TileNotificationState(
    val packageName: String,
    val count: Int,
    val latestTitle: String?,
    val latestText: String?
)

data class RawNotificationEntry(
    val key: String,
    val packageName: String,
    val title: String?,
    val text: String?,
    val isOngoing: Boolean,
    val isGroupSummary: Boolean
)

object NotificationStore {
    private val _states = MutableStateFlow<Map<String, TileNotificationState>>(emptyMap())
    val states: StateFlow<Map<String, TileNotificationState>> = _states.asStateFlow()

    fun updateFromEntries(entries: List<RawNotificationEntry>) {
        val grouped = entries
            .filter { !it.isOngoing && !it.isGroupSummary }
            .groupBy { it.packageName }
            .mapValues { (pkg, items) ->
                val latest = items.lastOrNull { !it.title.isNullOrBlank() || !it.text.isNullOrBlank() }
                    ?: items.last()
                TileNotificationState(
                    packageName = pkg,
                    count = items.size,
                    latestTitle = latest.title?.take(48),
                    latestText = latest.text?.take(96)
                )
            }
        _states.value = grouped
    }
}
