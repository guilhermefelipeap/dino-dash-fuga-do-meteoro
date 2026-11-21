package com.w10m.core.theme

import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Shapes
import androidx.compose.material3.Typography
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.staticCompositionLocalOf
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp

data class W10mAccent(
    val name: String,
    val colorHex: Long
)

val W10mAccentPalette: List<W10mAccent> = listOf(
    W10mAccent("Cobalt", 0xFF0078D7L),
    W10mAccent("Emerald", 0xFF008A00L),
    W10mAccent("Crimson", 0xFFA20025L),
    W10mAccent("Amber", 0xFFF0A30AL),
    W10mAccent("Violet", 0xFF6A00FFL),
    W10mAccent("Cyan", 0xFF1BA1E2L),
    W10mAccent("Magenta", 0xFFD80073L),
    W10mAccent("Lime", 0xFFA4C400L)
)

val W10mShapes: Shapes = Shapes(
    extraSmall = RoundedCornerShape(0.dp),
    small = RoundedCornerShape(0.dp),
    medium = RoundedCornerShape(0.dp),
    large = RoundedCornerShape(0.dp),
    extraLarge = RoundedCornerShape(0.dp)
)

object W10mColors {
    val DarkBackground = Color(0xFF000000)
    val DarkSurface = Color(0xFF1F1F1F)
    val DarkBorder = Color(0xFF333333)
    val DarkPrimaryText = Color(0xFFFFFFFF)
    val DarkSecondaryText = Color(0xFFA6A6A6)

    val LightBackground = Color(0xFFFFFFFF)
    val LightSurface = Color(0xFFF2F2F2)
    val LightBorder = Color(0xFFCCCCCC)
    val LightPrimaryText = Color(0xFF000000)
    val LightSecondaryText = Color(0xFF666666)
}

val W10mTypography: Typography = Typography(
    displaySmall = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.Light,
        fontSize = 36.sp,
        lineHeight = 42.sp
    ),
    headlineMedium = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.Light,
        fontSize = 26.sp,
        lineHeight = 32.sp
    ),
    titleLarge = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.Normal,
        fontSize = 20.sp,
        lineHeight = 26.sp
    ),
    titleMedium = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.SemiBold,
        fontSize = 16.sp,
        lineHeight = 22.sp
    ),
    bodyLarge = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.Normal,
        fontSize = 15.sp,
        lineHeight = 20.sp
    ),
    bodyMedium = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.Normal,
        fontSize = 13.sp,
        lineHeight = 18.sp
    ),
    labelMedium = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.SemiBold,
        fontSize = 12.sp,
        lineHeight = 16.sp
    ),
    labelSmall = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.Normal,
        fontSize = 11.sp,
        lineHeight = 14.sp
    )
)

val LocalW10mThemeState = staticCompositionLocalOf { W10mThemeState() }

@Composable
fun W10mTheme(
    state: W10mThemeState = W10mThemeState(),
    content: @Composable () -> Unit
) {
    val accent = Color(state.accentColorHex)
    val colorScheme = if (state.darkMode) {
        darkColorScheme(
            primary = accent,
            onPrimary = Color.White,
            secondary = accent,
            onSecondary = Color.White,
            background = W10mColors.DarkBackground,
            onBackground = W10mColors.DarkPrimaryText,
            surface = W10mColors.DarkSurface,
            onSurface = W10mColors.DarkPrimaryText,
            surfaceVariant = W10mColors.DarkSurface,
            onSurfaceVariant = W10mColors.DarkSecondaryText,
            outline = W10mColors.DarkBorder,
            outlineVariant = W10mColors.DarkBorder
        )
    } else {
        lightColorScheme(
            primary = accent,
            onPrimary = Color.White,
            secondary = accent,
            onSecondary = Color.White,
            background = W10mColors.LightBackground,
            onBackground = W10mColors.LightPrimaryText,
            surface = W10mColors.LightSurface,
            onSurface = W10mColors.LightPrimaryText,
            surfaceVariant = W10mColors.LightSurface,
            onSurfaceVariant = W10mColors.LightSecondaryText,
            outline = W10mColors.LightBorder,
            outlineVariant = W10mColors.LightBorder
        )
    }

    CompositionLocalProvider(LocalW10mThemeState provides state) {
        MaterialTheme(
            colorScheme = colorScheme,
            typography = W10mTypography,
            shapes = W10mShapes,
            content = content
        )
    }
}
