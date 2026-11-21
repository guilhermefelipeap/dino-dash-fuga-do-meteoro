package com.w10m.core.theme

import android.content.Context
import android.net.Uri

data class W10mThemeState(
    val darkMode: Boolean = true,
    val accentColorHex: Long = 0xFF0078D7L,
    val tileOpacity: Float = 0.85f,
    val moreTiles: Boolean = false,
    val searchTarget: String = "universal"
)

object W10mThemeContract {
    const val AUTHORITY: String = "com.w10m.settings.theme"

    const val KEY_DARK_MODE: String = "dark_mode"
    const val KEY_ACCENT_COLOR: String = "accent_color"
    const val KEY_TILE_OPACITY: String = "tile_opacity"
    const val KEY_MORE_TILES: String = "more_tiles"
    const val KEY_SEARCH_TARGET: String = "search_target"

    const val DEFAULT_ACCENT_HEX: Long = 0xFF0078D7L
    const val DEFAULT_TILE_OPACITY: Float = 0.85f
    const val MIN_TILE_OPACITY: Float = 0.2f
    const val MAX_TILE_OPACITY: Float = 1.0f
    const val DEFAULT_SEARCH_TARGET: String = "universal"

    val CONTENT_URI: Uri
        get() = Uri.parse("content://$AUTHORITY/theme")

    fun parseCursorOrDefault(values: Map<String, String?>): W10mThemeState {
        val darkMode = parseBooleanOrDefault(values[KEY_DARK_MODE], default = true)
        val accentColorHex = parseHexColorOrDefault(values[KEY_ACCENT_COLOR], default = DEFAULT_ACCENT_HEX)
        val tileOpacity = parseOpacityOrDefault(values[KEY_TILE_OPACITY], default = DEFAULT_TILE_OPACITY)
        val moreTiles = parseBooleanOrDefault(values[KEY_MORE_TILES], default = false)
        val searchTarget = values[KEY_SEARCH_TARGET]
            ?.trim()
            ?.takeIf { it.isNotEmpty() }
            ?: DEFAULT_SEARCH_TARGET

        return W10mThemeState(
            darkMode = darkMode,
            accentColorHex = accentColorHex,
            tileOpacity = tileOpacity,
            moreTiles = moreTiles,
            searchTarget = searchTarget
        )
    }

    private fun parseBooleanOrDefault(raw: String?, default: Boolean): Boolean {
        return when (raw?.trim()?.lowercase()) {
            "true", "1" -> true
            "false", "0" -> false
            else -> default
        }
    }

    private fun parseHexColorOrDefault(raw: String?, default: Long): Long {
        val cleaned = raw?.trim()
            ?.removePrefix("#")
            ?.removePrefix("0x")
            ?.removePrefix("0X")
            ?: return default

        if (cleaned.length != 6 && cleaned.length != 8) {
            return default
        }

        val parsed = cleaned.toLongOrNull(16) ?: return default
        return if (cleaned.length == 6) {
            0xFF000000L or parsed
        } else {
            parsed
        }
    }

    private fun parseOpacityOrDefault(raw: String?, default: Float): Float {
        val parsed = raw?.trim()?.toFloatOrNull() ?: return default
        if (!parsed.isFinite()) return default
        return parsed.coerceIn(MIN_TILE_OPACITY, MAX_TILE_OPACITY)
    }
}

class W10mThemeClient(private val context: Context) {

    fun loadThemeState(): W10mThemeState {
        return runCatching {
            val resolver = context.contentResolver ?: return@runCatching W10mThemeState()
            val values = mutableMapOf<String, String?>()
            resolver.query(W10mThemeContract.CONTENT_URI, null, null, null, null)?.use { cursor ->
                val keyIdx = cursor.getColumnIndex("key")
                val valueIdx = cursor.getColumnIndex("value")
                if (keyIdx >= 0 && valueIdx >= 0) {
                    while (cursor.moveToNext()) {
                        val key = cursor.getString(keyIdx)
                        if (!key.isNullOrBlank()) {
                            values[key] = cursor.getString(valueIdx)
                        }
                    }
                } else if (cursor.moveToFirst()) {
                    for (index in 0 until cursor.columnCount) {
                        val columnName = cursor.getColumnName(index)
                        if (!columnName.isNullOrBlank()) {
                            values[columnName] = cursor.getString(index)
                        }
                    }
                }
            }
            W10mThemeContract.parseCursorOrDefault(values)
        }.getOrElse {
            W10mThemeState()
        }
    }
}
