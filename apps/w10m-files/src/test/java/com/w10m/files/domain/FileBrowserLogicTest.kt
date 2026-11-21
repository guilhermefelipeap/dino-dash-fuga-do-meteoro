package com.w10m.files.domain

import org.junit.Assert.assertEquals
import org.junit.Test

class FileBrowserLogicTest {

    @Test
    fun sortEntries_placesFoldersBeforeFilesAndSortsAlphabeticallyCaseInsensitive() {
        val entries = listOf(
            FileNode(name = "zebra.txt", path = "/storage/zebra.txt", isDirectory = false, sizeBytes = 100L, lastModifiedMs = 1L),
            FileNode(name = "music", path = "/storage/music", isDirectory = true, sizeBytes = 0L, lastModifiedMs = 2L),
            FileNode(name = "Alpha.pdf", path = "/storage/Alpha.pdf", isDirectory = false, sizeBytes = 200L, lastModifiedMs = 3L),
            FileNode(name = "Downloads", path = "/storage/Downloads", isDirectory = true, sizeBytes = 0L, lastModifiedMs = 4L),
            FileNode(name = "beta.png", path = "/storage/beta.png", isDirectory = false, sizeBytes = 300L, lastModifiedMs = 5L),
            FileNode(name = "android", path = "/storage/android", isDirectory = true, sizeBytes = 0L, lastModifiedMs = 6L)
        )

        val sorted = FileBrowserLogic.sortEntries(entries)

        assertEquals(
            listOf("android", "Downloads", "music", "Alpha.pdf", "beta.png", "zebra.txt"),
            sorted.map { it.name }
        )
    }

    @Test
    fun sortEntries_emptyListReturnsEmpty() {
        assertEquals(emptyList<FileNode>(), FileBrowserLogic.sortEntries(emptyList()))
    }

    @Test
    fun formatSize_handlesBytesKilobytesMegabytesGigabytes() {
        assertEquals("0 B", FileBrowserLogic.formatSize(0L))
        assertEquals("0 B", FileBrowserLogic.formatSize(-42L))
        assertEquals("512 B", FileBrowserLogic.formatSize(512L))
        assertEquals("1.5 KB", FileBrowserLogic.formatSize(1536L))
        assertEquals("2.0 MB", FileBrowserLogic.formatSize(2L * 1024L * 1024L))
        assertEquals("1.0 GB", FileBrowserLogic.formatSize(1L * 1024L * 1024L * 1024L))
    }
}
