package com.w10m.launcher.domain

import org.junit.Test
import kotlin.test.assertEquals
import kotlin.test.assertTrue

class UniversalSearchEngineTest {

    private val sampleApps = listOf(
        SearchItem(id = "app_supercam", title = "Super Camera Pro", category = SearchCategory.APPS, payload = "com.example.supercam"),
        SearchItem(id = "app_cam", title = "Camera", category = SearchCategory.APPS, payload = "com.w10m.camera"),
        SearchItem(id = "app_cam_roll", title = "Camera Roll", category = SearchCategory.APPS, payload = "com.w10m.photos")
    )

    private val sampleContacts = listOf(
        SearchItem(id = "c_1", title = "Alice Cameron", subtitle = "555-0101", category = SearchCategory.CONTACTS, payload = "555-0101"),
        SearchItem(id = "c_2", title = "Cameron Diaz", subtitle = "555-0102", category = SearchCategory.CONTACTS, payload = "555-0102")
    )

    private val sampleSettings = listOf(
        SearchItem(id = "s_1", title = "Privacy & Camera", subtitle = "App permissions", category = SearchCategory.SETTINGS, payload = "privacy_camera"),
        SearchItem(id = "s_2", title = "Camera settings", subtitle = "Shutter and storage", category = SearchCategory.SETTINGS, payload = "camera_settings")
    )

    @Test
    fun `rank returns empty list when query is blank`() {
        assertTrue(UniversalSearchEngine.rank("", sampleApps, sampleContacts, sampleSettings).isEmpty())
        assertTrue(UniversalSearchEngine.rank("   ", sampleApps, sampleContacts, sampleSettings).isEmpty())
    }

    @Test
    fun `rank places exact and prefix matches first across apps contacts and settings and appends web handoff`() {
        val sections = UniversalSearchEngine.rank(
            query = "camera",
            apps = sampleApps,
            contacts = sampleContacts,
            settings = sampleSettings
        )

        assertEquals(
            listOf(SearchCategory.APPS, SearchCategory.SETTINGS, SearchCategory.WEB),
            sections.map { it.category }
        )

        val appsSection = sections[0]
        assertEquals(
            listOf("app_cam", "app_cam_roll", "app_supercam"),
            appsSection.items.map { it.id }
        )

        val settingsSection = sections[1]
        assertEquals(
            listOf("s_2", "s_1"),
            settingsSection.items.map { it.id }
        )

        val webSection = sections[2]
        assertEquals(1, webSection.items.size)
        assertEquals(SearchCategory.WEB, webSection.items.first().category)
        assertTrue(webSection.items.first().payload.contains("camera"))
    }

    @Test
    fun `rank prioritizes prefix matches in contacts`() {
        val sections = UniversalSearchEngine.rank(
            query = "cameron",
            apps = sampleApps,
            contacts = sampleContacts,
            settings = sampleSettings
        )

        val contactsSection = sections.first { it.category == SearchCategory.CONTACTS }
        assertEquals(listOf("c_2", "c_1"), contactsSection.items.map { it.id })
        assertEquals(SearchCategory.WEB, sections.last().category)
    }

    @Test
    fun `rank still appends web handoff section when no local results match`() {
        val sections = UniversalSearchEngine.rank(
            query = "windows 10 mobile",
            apps = sampleApps,
            contacts = sampleContacts,
            settings = sampleSettings
        )

        assertEquals(1, sections.size)
        assertEquals(SearchCategory.WEB, sections.first().category)
        assertTrue(sections.first().items.first().title.contains("windows 10 mobile"))
    }

    @Test
    fun `rank respects searchTarget modes universal apps and web`() {
        val universal = UniversalSearchEngine.rank(
            query = "camera",
            apps = sampleApps,
            contacts = sampleContacts,
            settings = sampleSettings,
            searchTarget = "universal"
        )
        assertEquals(
            listOf(SearchCategory.APPS, SearchCategory.SETTINGS, SearchCategory.WEB),
            universal.map { it.category }
        )

        val appsOnly = UniversalSearchEngine.rank(
            query = "camera",
            apps = sampleApps,
            contacts = sampleContacts,
            settings = sampleSettings,
            searchTarget = "apps"
        )
        assertEquals(listOf(SearchCategory.APPS), appsOnly.map { it.category })
        assertEquals(
            listOf("app_cam", "app_cam_roll", "app_supercam"),
            appsOnly.first().items.map { it.id }
        )

        val webOnly = UniversalSearchEngine.rank(
            query = "camera",
            apps = sampleApps,
            contacts = sampleContacts,
            settings = sampleSettings,
            searchTarget = "web"
        )
        assertEquals(listOf(SearchCategory.WEB), webOnly.map { it.category })
        assertEquals(1, webOnly.first().items.size)
        assertTrue(webOnly.first().items.first().payload.contains("camera"))
    }
}
