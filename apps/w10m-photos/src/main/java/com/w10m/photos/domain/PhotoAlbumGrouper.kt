package com.w10m.photos.domain

import java.time.Instant
import java.time.ZoneId
import java.time.ZoneOffset
import java.time.format.DateTimeFormatter
import java.util.Locale

data class PhotoItem(
    val id: Long,
    val displayName: String,
    val bucketName: String,
    val dateTakenMs: Long,
    val contentUri: String
)

data class PhotoGroup(
    val title: String,
    val items: List<PhotoItem>
)

object PhotoAlbumGrouper {
    private val MONTH_FORMATTER: DateTimeFormatter =
        DateTimeFormatter.ofPattern("yyyy-MM", Locale.US)

    fun groupByMonth(items: List<PhotoItem>, zone: ZoneId = ZoneOffset.UTC): List<PhotoGroup> {
        if (items.isEmpty()) return emptyList()
        return items
            .groupBy { item ->
                Instant.ofEpochMilli(item.dateTakenMs)
                    .atZone(zone)
                    .format(MONTH_FORMATTER)
            }
            .entries
            .sortedByDescending { it.key }
            .map { (monthKey, groupItems) ->
                PhotoGroup(
                    title = monthKey,
                    items = groupItems.sortedByDescending { it.dateTakenMs }
                )
            }
    }

    fun groupByBucket(items: List<PhotoItem>): List<PhotoGroup> {
        if (items.isEmpty()) return emptyList()
        return items
            .groupBy { item -> item.bucketName.ifBlank { "Outros" } }
            .entries
            .sortedWith(
                compareBy<Map.Entry<String, List<PhotoItem>>> { it.key.lowercase(Locale.US) }
                    .thenBy { it.key }
            )
            .map { (bucket, groupItems) ->
                PhotoGroup(
                    title = bucket,
                    items = groupItems.sortedByDescending { it.dateTakenMs }
                )
            }
    }
}
