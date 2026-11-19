package com.wp.launcher.data

import com.wp.launcher.model.TileKind
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class BuiltInAppsTest {

    @Test
    fun `builtInAppEntries includes all five integrated Metro apps`() {
        val entries = builtInAppEntries("com.wp.launcher")
        val kinds = entries.mapNotNull { tileKindForBuiltInEntry(it) }.toSet()
        assertEquals(
            setOf(TileKind.PHONE, TileKind.PEOPLE, TileKind.CLOCK, TileKind.WEATHER, TileKind.SETTINGS),
            kinds
        )
        assertTrue(entries.all { it.isSystemIntegrated })
    }
}
