package com.w10m.photos.domain

import org.junit.Assert.assertEquals
import org.junit.Test
import java.time.Instant
import java.time.ZoneId
import java.time.ZoneOffset

class PhotoAlbumGrouperTest {

    private fun ms(isoUtc: String): Long = Instant.parse(isoUtc).toEpochMilli()

    @Test
    fun groupByMonth_groupsByYearMonthDescendingAndSortsItemsDescending() {
        val items = listOf(
            PhotoItem(1L, "jan_early.jpg", "Camera", ms("2025-01-05T10:00:00Z"), "content://media/1"),
            PhotoItem(2L, "mar_late.jpg", "Camera", ms("2025-03-20T18:30:00Z"), "content://media/2"),
            PhotoItem(3L, "jan_late.jpg", "Screenshots", ms("2025-01-25T09:15:00Z"), "content://media/3"),
            PhotoItem(4L, "dec_prev.jpg", "Downloads", ms("2024-12-31T23:59:00Z"), "content://media/4"),
            PhotoItem(5L, "mar_early.jpg", "Camera", ms("2025-03-01T08:00:00Z"), "content://media/5")
        )

        val groups = PhotoAlbumGrouper.groupByMonth(items, ZoneOffset.UTC)

        assertEquals(listOf("2025-03", "2025-01", "2024-12"), groups.map { it.title })
        assertEquals(listOf(2L, 5L), groups[0].items.map { it.id })
        assertEquals(listOf(3L, 1L), groups[1].items.map { it.id })
        assertEquals(listOf(4L), groups[2].items.map { it.id })
    }

    @Test
    fun groupByMonth_respectsProvidedZoneId() {
        val item = PhotoItem(
            id = 10L,
            displayName = "ny_eve.jpg",
            bucketName = "Camera",
            dateTakenMs = ms("2025-01-01T01:00:00Z"),
            contentUri = "content://media/10"
        )

        val utcGroups = PhotoAlbumGrouper.groupByMonth(listOf(item), ZoneOffset.UTC)
        val spGroups = PhotoAlbumGrouper.groupByMonth(listOf(item), ZoneId.of("America/Sao_Paulo"))

        assertEquals(listOf("2025-01"), utcGroups.map { it.title })
        assertEquals(listOf("2024-12"), spGroups.map { it.title })
    }

    @Test
    fun groupByBucket_groupsAlphabeticallyAndSortsItemsDescendingByDate() {
        val items = listOf(
            PhotoItem(1L, "s1.png", "Screenshots", ms("2025-02-01T10:00:00Z"), "content://media/1"),
            PhotoItem(2L, "c1.jpg", "camera", ms("2025-02-02T10:00:00Z"), "content://media/2"),
            PhotoItem(3L, "d1.jpg", "Downloads", ms("2025-02-03T10:00:00Z"), "content://media/3"),
            PhotoItem(4L, "s2.png", "Screenshots", ms("2025-02-05T10:00:00Z"), "content://media/4")
        )

        val groups = PhotoAlbumGrouper.groupByBucket(items)

        assertEquals(listOf("camera", "Downloads", "Screenshots"), groups.map { it.title })
        assertEquals(listOf(4L, 1L), groups[2].items.map { it.id })
    }

    @Test
    fun groupMethods_returnEmptyForEmptyInput() {
        assertEquals(emptyList<PhotoGroup>(), PhotoAlbumGrouper.groupByMonth(emptyList()))
        assertEquals(emptyList<PhotoGroup>(), PhotoAlbumGrouper.groupByBucket(emptyList()))
    }
}
