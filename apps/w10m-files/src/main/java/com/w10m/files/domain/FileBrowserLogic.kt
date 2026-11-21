package com.w10m.files.domain

import java.util.Locale

data class FileNode(
    val name: String,
    val path: String,
    val isDirectory: Boolean,
    val sizeBytes: Long,
    val lastModifiedMs: Long
)

object FileBrowserLogic {
    private const val KB = 1024L
    private const val MB = KB * 1024L
    private const val GB = MB * 1024L

    fun sortEntries(entries: List<FileNode>): List<FileNode> {
        return entries.sortedWith(
            compareBy<FileNode> { !it.isDirectory }
                .thenBy { it.name.lowercase(Locale.US) }
                .thenBy { it.name }
        )
    }

    fun formatSize(bytes: Long): String {
        val safe = bytes.coerceAtLeast(0L)
        return when {
            safe < KB -> "$safe B"
            safe < MB -> String.format(Locale.US, "%.1f KB", safe.toDouble() / KB)
            safe < GB -> String.format(Locale.US, "%.1f MB", safe.toDouble() / MB)
            else -> String.format(Locale.US, "%.1f GB", safe.toDouble() / GB)
        }
    }
}
