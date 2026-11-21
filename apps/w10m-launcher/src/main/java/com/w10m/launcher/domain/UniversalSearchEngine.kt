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

    fun rank(
        query: String,
        apps: List<SearchItem>,
        contacts: List<SearchItem>,
        settings: List<SearchItem>
    ): List<SearchSection> {
        val trimmed = query.trim()
        if (trimmed.isEmpty()) return emptyList()

        val needle = trimmed.lowercase()
        val sections = mutableListOf<SearchSection>()

        val rankedApps = rankCategory(apps, needle)
        if (rankedApps.isNotEmpty()) {
            sections.add(SearchSection(SearchCategory.APPS, rankedApps))
        }

        val rankedContacts = rankCategory(contacts, needle)
        if (rankedContacts.isNotEmpty()) {
            sections.add(SearchSection(SearchCategory.CONTACTS, rankedContacts))
        }

        val rankedSettings = rankCategory(settings, needle)
        if (rankedSettings.isNotEmpty()) {
            sections.add(SearchSection(SearchCategory.SETTINGS, rankedSettings))
        }

        val encodedQuery = URLEncoder.encode(trimmed, StandardCharsets.UTF_8.name())
        val webHandoff = SearchItem(
            id = "web_search_$needle",
            title = "Search the web for \"$trimmed\"",
            subtitle = "Open in installed browser",
            category = SearchCategory.WEB,
            payload = "https://www.bing.com/search?q=$encodedQuery"
        )
        sections.add(SearchSection(SearchCategory.WEB, listOf(webHandoff)))

        return sections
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
