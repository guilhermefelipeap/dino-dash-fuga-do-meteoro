package com.wp.launcher.domain

import com.wp.launcher.model.AppEntry
import org.junit.Assert.assertEquals
import org.junit.Test

class AppIndexerTest {

    private fun app(label: String) = AppEntry(
        label = label,
        packageName = "pkg.${label.lowercase()}",
        activityName = "MainActivity"
    )

    @Test
    fun `normalizes accented characters into A-Z headers and symbols into hash`() {
        val sections = AppIndexer.index(
            listOf(app("Árvore"), app("123 App"), app("Agenda"), app("Época"))
        )

        assertEquals(listOf("#", "A", "E"), sections.map { it.header })
        assertEquals(listOf("Agenda", "Árvore"), sections[1].items.map { it.label })
        assertEquals(listOf("Época"), sections[2].items.map { it.label })
    }

    @Test
    fun `search query matches accent-insensitively`() {
        val sections = AppIndexer.index(
            listOf(app("Água"), app("Banco"), app("Agenda")),
            query = "agua"
        )

        assertEquals(1, sections.size)
        assertEquals("A", sections[0].header)
        assertEquals(listOf("Água"), sections[0].items.map { it.label })
    }
}
