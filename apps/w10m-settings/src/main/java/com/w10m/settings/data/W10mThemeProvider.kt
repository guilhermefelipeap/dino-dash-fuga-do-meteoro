package com.w10m.settings.data

import android.content.ContentProvider
import android.content.ContentValues
import android.content.Context
import android.content.SharedPreferences
import android.database.Cursor
import android.database.MatrixCursor
import android.net.Uri
import android.os.Binder
import android.os.Process
import com.w10m.core.theme.W10mThemeContract
import com.w10m.core.theme.W10mThemeState
import java.util.Locale

class W10mThemeProvider : ContentProvider() {

    override fun onCreate(): Boolean = true

    override fun query(
        uri: Uri,
        projection: Array<out String>?,
        selection: String?,
        selectionArgs: Array<out String>?,
        sortOrder: String?
    ): Cursor {
        val ctx = context
        val state = if (ctx != null) loadThemeState(ctx) else W10mThemeState()
        val cursor = MatrixCursor(arrayOf(COLUMN_KEY, COLUMN_VALUE))
        cursor.addRow(arrayOf(W10mThemeContract.KEY_DARK_MODE, state.darkMode.toString()))
        cursor.addRow(arrayOf(W10mThemeContract.KEY_ACCENT_COLOR, formatHexColor(state.accentColorHex)))
        cursor.addRow(arrayOf(W10mThemeContract.KEY_TILE_OPACITY, state.tileOpacity.toString()))
        cursor.addRow(arrayOf(W10mThemeContract.KEY_MORE_TILES, state.moreTiles.toString()))
        cursor.addRow(arrayOf(W10mThemeContract.KEY_SEARCH_TARGET, state.searchTarget))
        ctx?.contentResolver?.let { resolver ->
            cursor.setNotificationUri(resolver, W10mThemeContract.CONTENT_URI)
        }
        return cursor
    }

    override fun getType(uri: Uri): String = "vnd.android.cursor.dir/vnd.${W10mThemeContract.AUTHORITY}.theme"

    override fun insert(uri: Uri, values: ContentValues?): Uri? {
        enforceSameUidWriteAccess()
        if (values == null) return null
        update(uri, values, null, null)
        return W10mThemeContract.CONTENT_URI
    }

    override fun update(
        uri: Uri,
        values: ContentValues?,
        selection: String?,
        selectionArgs: Array<out String>?
    ): Int {
        enforceSameUidWriteAccess()
        val ctx = context ?: return 0
        if (values == null || values.size() == 0) return 0

        val current = loadThemeState(ctx)
        val mergedMap = mutableMapOf<String, String?>(
            W10mThemeContract.KEY_DARK_MODE to current.darkMode.toString(),
            W10mThemeContract.KEY_ACCENT_COLOR to formatHexColor(current.accentColorHex),
            W10mThemeContract.KEY_TILE_OPACITY to current.tileOpacity.toString(),
            W10mThemeContract.KEY_MORE_TILES to current.moreTiles.toString(),
            W10mThemeContract.KEY_SEARCH_TARGET to current.searchTarget
        )

        for (key in values.keySet()) {
            mergedMap[key] = values.get(key)?.toString()
        }

        val updated = W10mThemeContract.parseCursorOrDefault(mergedMap)
        saveThemeState(ctx, updated)
        return 1
    }

    override fun delete(uri: Uri, selection: String?, selectionArgs: Array<out String>?): Int {
        enforceSameUidWriteAccess()
        val ctx = context ?: return 0
        saveThemeState(ctx, W10mThemeState())
        return 1
    }

    companion object {
        private const val PREFS_NAME = "w10m_theme_prefs"
        private const val COLUMN_KEY = "key"
        private const val COLUMN_VALUE = "value"

        private fun prefs(context: Context): SharedPreferences =
            context.applicationContext.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE)

        fun loadThemeState(context: Context): W10mThemeState {
            val sp = prefs(context)
            val values = mapOf(
                W10mThemeContract.KEY_DARK_MODE to sp.getString(W10mThemeContract.KEY_DARK_MODE, null),
                W10mThemeContract.KEY_ACCENT_COLOR to sp.getString(W10mThemeContract.KEY_ACCENT_COLOR, null),
                W10mThemeContract.KEY_TILE_OPACITY to sp.getString(W10mThemeContract.KEY_TILE_OPACITY, null),
                W10mThemeContract.KEY_MORE_TILES to sp.getString(W10mThemeContract.KEY_MORE_TILES, null),
                W10mThemeContract.KEY_SEARCH_TARGET to sp.getString(W10mThemeContract.KEY_SEARCH_TARGET, null)
            )
            return W10mThemeContract.parseCursorOrDefault(values)
        }

        fun saveThemeState(context: Context, state: W10mThemeState) {
            val clampedOpacity = state.tileOpacity.coerceIn(
                W10mThemeContract.MIN_TILE_OPACITY,
                W10mThemeContract.MAX_TILE_OPACITY
            )
            val normalizedSearchTarget = state.searchTarget
                .trim()
                .takeIf { it.isNotEmpty() }
                ?: W10mThemeContract.DEFAULT_SEARCH_TARGET

            prefs(context).edit()
                .putString(W10mThemeContract.KEY_DARK_MODE, state.darkMode.toString())
                .putString(W10mThemeContract.KEY_ACCENT_COLOR, formatHexColor(state.accentColorHex))
                .putString(W10mThemeContract.KEY_TILE_OPACITY, clampedOpacity.toString())
                .putString(W10mThemeContract.KEY_MORE_TILES, state.moreTiles.toString())
                .putString(W10mThemeContract.KEY_SEARCH_TARGET, normalizedSearchTarget)
                .apply()

            context.applicationContext.contentResolver?.notifyChange(
                W10mThemeContract.CONTENT_URI,
                null
            )
        }

        fun enforceSameUidWriteAccess(
            callingUid: Int = Binder.getCallingUid(),
            ownUid: Int = Process.myUid()
        ) {
            if (callingUid != ownUid) {
                throw SecurityException(
                    "External UID $callingUid is not permitted to mutate ${W10mThemeContract.AUTHORITY}"
                )
            }
        }

        fun formatHexColor(argb: Long): String {
            return String.format(Locale.US, "#%08X", argb and 0xFFFFFFFFL)
        }
    }
}
