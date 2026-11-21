package com.w10m.core.theme

import android.content.ContextWrapper
import androidx.compose.foundation.shape.CornerBasedShape
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.unit.Density
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

class W10mThemeContractTest {

    @Test
    fun parseCursorOrDefault_emptyMap_returnsDefaults() {
        val state = W10mThemeContract.parseCursorOrDefault(emptyMap())

        assertTrue(state.darkMode)
        assertEquals(0xFF0078D7L, state.accentColorHex)
        assertEquals(0.85f, state.tileOpacity, 0.0001f)
        assertFalse(state.moreTiles)
        assertEquals("universal", state.searchTarget)
    }

    @Test
    fun parseCursorOrDefault_corruptHexAndOutOfRangeOpacity_fallsBackAndClamps() {
        val state = W10mThemeContract.parseCursorOrDefault(
            mapOf(
                "dark_mode" to "false",
                "accent_color" to "NOT_A_HEX",
                "tile_opacity" to "9.5",
                "more_tiles" to "true",
                "search_target" to "edge"
            )
        )

        assertFalse(state.darkMode)
        assertEquals(0xFF0078D7L, state.accentColorHex)
        assertEquals(1.0f, state.tileOpacity, 0.0001f)
        assertTrue(state.moreTiles)
        assertEquals("edge", state.searchTarget)
    }

    @Test
    fun parseCursorOrDefault_lowOpacity_clampsToMinimum() {
        val state = W10mThemeContract.parseCursorOrDefault(
            mapOf(
                "tile_opacity" to "0.05",
                "accent_color" to "#008A00"
            )
        )

        assertEquals(0.2f, state.tileOpacity, 0.0001f)
        assertEquals(0xFF008A00L, state.accentColorHex)
    }

    @Test
    fun parseCursorOrDefault_hexFormats_parsedCorrectly() {
        val with0x = W10mThemeContract.parseCursorOrDefault(
            mapOf("accent_color" to "0xFFA20025")
        )
        assertEquals(0xFFA20025L, with0x.accentColorHex)

        val withHash8 = W10mThemeContract.parseCursorOrDefault(
            mapOf("accent_color" to "#FFF0A30A")
        )
        assertEquals(0xFFF0A30AL, withHash8.accentColorHex)
    }

    @Test
    fun w10mShapes_allSlotsHaveZeroDpCorners() {
        val density = Density(density = 2f, fontScale = 1f)
        val size = Size(100f, 100f)

        val slots: List<CornerBasedShape> = listOf(
            W10mShapes.extraSmall,
            W10mShapes.small,
            W10mShapes.medium,
            W10mShapes.large,
            W10mShapes.extraLarge
        )

        slots.forEach { shape ->
            assertEquals(0f, shape.topStart.toPx(size, density), 0.0001f)
            assertEquals(0f, shape.topEnd.toPx(size, density), 0.0001f)
            assertEquals(0f, shape.bottomEnd.toPx(size, density), 0.0001f)
            assertEquals(0f, shape.bottomStart.toPx(size, density), 0.0001f)
        }
    }

    @Test
    fun accentPalette_containsAllEightCanonicalW10mAccents() {
        assertEquals(8, W10mAccentPalette.size)
        assertEquals(W10mAccent("Cobalt", 0xFF0078D7L), W10mAccentPalette.first())
    }

    @Test
    fun themeClient_missingProviderOrNullResolver_fallsBackToDarkCobaltWithoutCrashing() {
        val client = W10mThemeClient(ContextWrapper(null))
        val state = client.loadThemeState()

        assertTrue(state.darkMode)
        assertEquals(0xFF0078D7L, state.accentColorHex)
        assertEquals(0.85f, state.tileOpacity, 0.0001f)
        assertFalse(state.moreTiles)
        assertEquals("universal", state.searchTarget)
    }

    @Test
    fun parseCursorOrDefault_nullValuesInMap_fallsBackToDefaults() {
        val state = W10mThemeContract.parseCursorOrDefault(
            mapOf(
                "dark_mode" to null,
                "accent_color" to null,
                "tile_opacity" to null,
                "more_tiles" to null,
                "search_target" to "   "
            )
        )

        assertTrue(state.darkMode)
        assertEquals(0xFF0078D7L, state.accentColorHex)
        assertEquals(0.85f, state.tileOpacity, 0.0001f)
        assertFalse(state.moreTiles)
        assertEquals("universal", state.searchTarget)
    }
}
