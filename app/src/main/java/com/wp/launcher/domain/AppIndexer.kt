package com.wp.launcher.domain

import com.wp.launcher.model.AppEntry
import java.text.Normalizer

data class IndexedAppSection(
    val header: String,
    val items: List<AppEntry>
)

object AppIndexer {
    val alphabetKeys: List<String> = listOf("#") + ('A'..'Z').map { it.toString() }

    private val combiningMarksRegex = Regex("\\p{InCombiningDiacriticalMarks}+")

    fun normalizeForSearch(text: String): String {
        val decomposed = Normalizer.normalize(text.trim(), Normalizer.Form.NFD)
        return combiningMarksRegex.replace(decomposed, "").lowercase()
    }

    fun headerFor(label: String): String {
        val normalized = normalizeForSearch(label)
        val first = normalized.firstOrNull() ?: return "#"
        return if (first in 'a'..'z') first.uppercaseChar().toString() else "#"
    }

    fun index(apps: List<AppEntry>, query: String = ""): List<IndexedAppSection> {
        val normalizedQuery = normalizeForSearch(query)
        val filtered = if (normalizedQuery.isEmpty()) {
            apps
        } else {
            apps.filter { normalizeForSearch(it.label).contains(normalizedQuery) }
        }

        val grouped = filtered
            .sortedBy { normalizeForSearch(it.label) }
            .groupBy { headerFor(it.label) }

        return alphabetKeys.mapNotNull { key ->
            val items = grouped[key] ?: return@mapNotNull null
            IndexedAppSection(header = key, items = items)
        }
    }
}
