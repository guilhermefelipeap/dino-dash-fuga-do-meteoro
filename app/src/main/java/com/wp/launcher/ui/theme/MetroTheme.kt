package com.wp.launcher.ui.theme

import android.app.Activity
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Typography
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.SideEffect
import androidx.compose.runtime.staticCompositionLocalOf
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalView
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.sp
import androidx.core.view.WindowCompat
import androidx.core.view.WindowInsetsCompat
import androidx.core.view.WindowInsetsControllerCompat
import kotlinx.serialization.Serializable

@Serializable
enum class ThemeMode {
    DARK,
    LIGHT
}

@Serializable
enum class AccentColor(val label: String, val colorHex: Long) {
    COBALT("Cobalt", 0xFF0050EF),
    EMERALD("Emerald", 0xFF008A00),
    CRIMSON("Crimson", 0xFFA20025),
    AMBER("Amber", 0xFFF0A30A),
    VIOLET("Violet", 0xFFAA00FF),
    CYAN("Cyan", 0xFF1BA1E2),
    MAGENTA("Magenta", 0xFFD80073),
    LIME("Lime", 0xFFA4C400)
}

@Serializable
enum class BackgroundStyle {
    SOLID,
    WALLPAPER
}

@Serializable
data class MetroAppearance(
    val themeMode: ThemeMode = ThemeMode.DARK,
    val accentColor: AccentColor = AccentColor.COBALT,
    val backgroundStyle: BackgroundStyle = BackgroundStyle.SOLID,
    val wallpaperUri: String? = null,
    val tileOpacity: Float = 0.8f,
    val immersiveMode: Boolean = true
)

data class MetroPalette(
    val backgroundHex: Long,
    val onBackgroundHex: Long,
    val secondaryTextHex: Long,
    val cardBackgroundHex: Long,
    val accentHex: Long,
    val effectiveTileAlpha: Float
) {
    val background: Color get() = Color(backgroundHex)
    val onBackground: Color get() = Color(onBackgroundHex)
    val secondaryText: Color get() = Color(secondaryTextHex)
    val cardBackground: Color get() = Color(cardBackgroundHex)
    val accent: Color get() = Color(accentHex)
    val tileContainer: Color get() = accent.copy(alpha = effectiveTileAlpha)
}

fun metroSurfaceColors(appearance: MetroAppearance): MetroPalette {
    val isDark = appearance.themeMode == ThemeMode.DARK
    val effectiveAlpha = when (appearance.backgroundStyle) {
        BackgroundStyle.SOLID -> 1.0f
        BackgroundStyle.WALLPAPER -> appearance.tileOpacity.coerceIn(0.25f, 1.0f)
    }
    return MetroPalette(
        backgroundHex = if (isDark) 0xFF000000L else 0xFFFFFFFFL,
        onBackgroundHex = if (isDark) 0xFFFFFFFFL else 0xFF000000L,
        secondaryTextHex = if (isDark) 0xFFAAAAAAL else 0xFF555555L,
        cardBackgroundHex = if (isDark) 0xFF_1A_1A_1AL else 0xFF_EE_EE_EEL,
        accentHex = appearance.accentColor.colorHex,
        effectiveTileAlpha = effectiveAlpha
    )
}

val LocalMetroPalette = staticCompositionLocalOf {
    metroSurfaceColors(MetroAppearance())
}

private val MetroTypography = Typography(
    displayLarge = TextStyle(
        fontSize = 48.sp,
        fontWeight = FontWeight.Light,
        letterSpacing = (-1).sp
    ),
    headlineLarge = TextStyle(
        fontSize = 32.sp,
        fontWeight = FontWeight.Light
    ),
    titleLarge = TextStyle(
        fontSize = 22.sp,
        fontWeight = FontWeight.Normal
    ),
    bodyLarge = TextStyle(
        fontSize = 16.sp,
        fontWeight = FontWeight.Normal
    ),
    labelMedium = TextStyle(
        fontSize = 13.sp,
        fontWeight = FontWeight.Medium
    )
)

@Composable
fun MetroTheme(
    appearance: MetroAppearance = MetroAppearance(),
    content: @Composable () -> Unit
) {
    val palette = metroSurfaceColors(appearance)
    val colorScheme = if (appearance.themeMode == ThemeMode.DARK) {
        darkColorScheme(
            primary = palette.accent,
            background = palette.background,
            surface = palette.cardBackground,
            onBackground = palette.onBackground,
            onSurface = palette.onBackground
        )
    } else {
        lightColorScheme(
            primary = palette.accent,
            background = palette.background,
            surface = palette.cardBackground,
            onBackground = palette.onBackground,
            onSurface = palette.onBackground
        )
    }

    val view = LocalView.current
    if (!view.isInEditMode) {
        SideEffect {
            val window = (view.context as? Activity)?.window ?: return@SideEffect
            val controller = WindowCompat.getInsetsController(window, view)
            val isLight = appearance.themeMode == ThemeMode.LIGHT
            controller.isAppearanceLightStatusBars = isLight
            controller.isAppearanceLightNavigationBars = isLight
            if (appearance.immersiveMode) {
                controller.systemBarsBehavior =
                    WindowInsetsControllerCompat.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE
                controller.hide(WindowInsetsCompat.Type.systemBars())
            } else {
                controller.show(WindowInsetsCompat.Type.systemBars())
            }
        }
    }

    CompositionLocalProvider(LocalMetroPalette provides palette) {
        MaterialTheme(
            colorScheme = colorScheme,
            typography = MetroTypography,
            content = content
        )
    }
}
