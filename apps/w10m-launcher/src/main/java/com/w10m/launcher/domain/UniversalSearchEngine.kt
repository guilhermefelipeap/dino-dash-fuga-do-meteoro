package com.w10m.launcher.domain

import java.net.URLEncoder
import java.nio.charset.StandardCharsets

enum class SearchCategory {
    APPS,
    CONTACTS,
    SETTINGS,
    WEB
}

data class SearchItem(
    val id: String,
    val title: String,
    val subtitle: String = "",
    val category: SearchCategory,
    val payload: String = ""
)

data class SearchSection(
    val category: SearchCategory,
    val items: List<SearchItem>
)

object UniversalSearchEngine {

    private val wordDelimiters = charArrayOf(' ', '-', '_', '&', '/', '.')

    const val TARGET_UNIVERSAL: String = "universal"
    const val TARGET_APPS: String = "apps"
    const val TARGET_WEB: String = "web"

    fun rank(
        query: String,
        apps: List<SearchItem>,
        contacts: List<SearchItem>,
        settings: List<SearchItem>,
        searchTarget: String = TARGET_UNIVERSAL
    ): List<SearchSection> {
        val trimmed = query.trim()
        if (trimmed.isEmpty()) return emptyList()

        val needle = trimmed.lowercase()
        val normalizedTarget = normalizeSearchTarget(searchTarget)
        val sections = mutableListOf<SearchSection>()

        if (normalizedTarget == TARGET_UNIVERSAL || normalizedTarget == TARGET_APPS) {
            val rankedApps = rankCategory(apps, needle)
            if (rankedApps.isNotEmpty()) {
                sections.add(SearchSection(SearchCategory.APPS, rankedApps))
            }
        }

        if (normalizedTarget == TARGET_UNIVERSAL) {
            val rankedContacts = rankCategory(contacts, needle)
            if (rankedContacts.isNotEmpty()) {
                sections.add(SearchSection(SearchCategory.CONTACTS, rankedContacts))
            }

            val rankedSettings = rankCategory(settings, needle)
            if (rankedSettings.isNotEmpty()) {
                sections.add(SearchSection(SearchCategory.SETTINGS, rankedSettings))
            }
        }

        if (normalizedTarget == TARGET_UNIVERSAL || normalizedTarget == TARGET_WEB) {
            val webHandoff = buildWebSearchItem(trimmed)
            if (webHandoff != null) {
                sections.add(SearchSection(SearchCategory.WEB, listOf(webHandoff)))
            }
        }

        return sections
    }

    fun normalizeSearchTarget(rawTarget: String): String {
        return when (rawTarget.trim().lowercase()) {
            TARGET_APPS -> TARGET_APPS
            TARGET_WEB -> TARGET_WEB
            else -> TARGET_UNIVERSAL
        }
    }

    fun buildWebSearchItem(query: String): SearchItem? {
        val trimmed = query.trim()
        if (trimmed.isEmpty()) return null
        val needle = trimmed.lowercase()
        val encodedQuery = URLEncoder.encode(trimmed, StandardCharsets.UTF_8.name())
        return SearchItem(
            id = "web_search_$needle",
            title = "Search the web for \"$trimmed\"",
            subtitle = "Open in installed browser",
            category = SearchCategory.WEB,
            payload = "https://www.bing.com/search?q=$encodedQuery"
        )
    }

    private fun rankCategory(items: List<SearchItem>, needle: String): List<SearchItem> {
        return items
            .mapNotNull { item ->
                val score = matchScore(item, needle) ?: return@mapNotNull null
                ScoredItem(item = item, score = score)
            }
            .sortedWith(
                compareBy<ScoredItem>(
                    { it.score },
                    { it.item.title.length },
                    { it.item.title.lowercase() }
                )
            )
            .map { it.item }
    }

    private fun matchScore(item: SearchItem, needle: String): Int? {
        val titleLower = item.title.lowercase()
        if (titleLower == needle) return 0
        if (titleLower.startsWith(needle)) return 1
        if (titleLower.split(*wordDelimiters).any { it.startsWith(needle) }) return 2
        if (titleLower.contains(needle)) return 3

        val subtitleLower = item.subtitle.lowercase()
        if (subtitleLower.isNotEmpty()) {
            if (subtitleLower.startsWith(needle)) return 4
            if (subtitleLower.contains(needle)) return 5
        }
        return null
    }

    private data class ScoredItem(
        val item: SearchItem,
        val score: Int
    )
}
