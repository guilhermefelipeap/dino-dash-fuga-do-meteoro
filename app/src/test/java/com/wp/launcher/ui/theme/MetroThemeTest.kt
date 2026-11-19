package com.wp.launcher.ui.theme

import org.junit.Assert.assertEquals
import org.junit.Test

class MetroThemeTest {

    @Test
    fun `dark solid palette uses pure black background and opaque accent tile`() {
        val appearance = MetroAppearance(
            themeMode = ThemeMode.DARK,
            accentColor = AccentColor.COBALT,
            backgroundStyle = BackgroundStyle.SOLID,
            wallpaperUri = null,
            tileOpacity = 0.7f
        )
        val palette = metroSurfaceColors(appearance)
        assertEquals(0xFF000000L, palette.backgroundHex)
        assertEquals(0xFFFFFFFFL, palette.onBackgroundHex)
        assertEquals(1.0f, palette.effectiveTileAlpha, 0.001f)
    }

    @Test
    fun `wallpaper mode clamps tile opacity between 0_25 and 1_0`() {
        val appearance = MetroAppearance(
            themeMode = ThemeMode.LIGHT,
            accentColor = AccentColor.EMERALD,
            backgroundStyle = BackgroundStyle.WALLPAPER,
            wallpaperUri = "content://img/1",
            tileOpacity = 0.05f
        )
        val palette = metroSurfaceColors(appearance)
        assertEquals(0xFFFFFFFFL, palette.backgroundHex)
        assertEquals(0xFF000000L, palette.onBackgroundHex)
        assertEquals(0.25f, palette.effectiveTileAlpha, 0.001f)
    }
}
