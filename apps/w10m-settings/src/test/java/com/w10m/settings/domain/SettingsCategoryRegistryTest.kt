package com.w10m.settings.domain

import android.provider.Settings
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertTrue
import org.junit.Test

class SettingsCategoryRegistryTest {

    @Test
    fun `exposes all 8 classic W10M top-level categories in order`() {
        val expectedTitles = listOf(
            "Sistema",
            "Dispositivos",
            "Rede e sem fio",
            "Personalização",
            "Contas",
            "Hora e idioma",
            "Privacidade",
            "Atualização e segurança"
        )

        val actualTitles = SettingsCategoryRegistry.categories.map { it.title }
        assertEquals(8, actualTitles.size)
        assertEquals(expectedTitles, actualTitles)
    }

    @Test
    fun `personalizacao category routes natively to in-app personalization screen`() {
        val personalization = SettingsCategoryRegistry.categories
            .firstOrNull { it.title == "Personalização" }

        assertNotNull("Personalização category must exist", personalization)
        assertTrue(personalization!!.items.isNotEmpty())
        assertTrue(
            "All Personalização items should open in-app personalization route",
            personalization.items.all { it.inAppRoute == "personalization" && it.systemAction == null }
        )
    }

    @Test
    fun `hardware and system items map to valid AOSP Settings ACTION intents`() {
        val allActions = SettingsCategoryRegistry.categories
            .flatMap { it.items }
            .mapNotNull { it.systemAction }
            .toSet()

        val requiredActions = setOf(
            Settings.ACTION_WIFI_SETTINGS,
            Settings.ACTION_BLUETOOTH_SETTINGS,
            Settings.ACTION_DISPLAY_SETTINGS,
            Settings.ACTION_BATTERY_SAVER_SETTINGS,
            Settings.ACTION_INTERNAL_STORAGE_SETTINGS,
            Settings.ACTION_APPLICATION_SETTINGS,
            Settings.ACTION_SECURITY_SETTINGS,
            Settings.ACTION_DEVICE_INFO_SETTINGS
        )

        for (action in requiredActions) {
            assertTrue("Expected Settings action $action to be registered", allActions.contains(action))
        }
    }

    @Test
    fun `filter matches wifi and cor queries and returns all 8 for blank query`() {
        val all = SettingsCategoryRegistry.filter("")
        assertEquals(8, all.size)

        val blank = SettingsCategoryRegistry.filter("   ")
        assertEquals(8, blank.size)

        val wifiResults = SettingsCategoryRegistry.filter("wifi")
        assertTrue("Expected at least one match for 'wifi'", wifiResults.isNotEmpty())
        assertTrue(
            "Expected Wi-Fi action in 'wifi' search results",
            wifiResults.flatMap { it.items }.any { it.systemAction == Settings.ACTION_WIFI_SETTINGS }
        )

        val colorResults = SettingsCategoryRegistry.filter("cor")
        assertTrue("Expected at least one match for 'cor'", colorResults.isNotEmpty())
        assertTrue(
            "Expected Personalização in 'cor' search results",
            colorResults.any { it.title == "Personalização" }
        )
        assertTrue(
            "Expected personalization inAppRoute in 'cor' search results",
            colorResults.flatMap { it.items }.any { it.inAppRoute == "personalization" }
        )
    }
}
