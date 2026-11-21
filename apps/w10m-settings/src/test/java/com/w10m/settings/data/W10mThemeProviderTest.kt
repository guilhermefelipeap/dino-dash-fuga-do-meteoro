package com.w10m.settings.data

import com.w10m.core.theme.W10mAccentPalette
import com.w10m.core.theme.W10mThemeContract
import org.junit.Assert.assertEquals
import org.junit.Assert.assertThrows
import org.junit.Test

class W10mThemeProviderTest {

    @Test
    fun `enforceSameUidWriteAccess permits matching uid and rejects external uid`() {
        // Same UID succeeds without throwing
        W10mThemeProvider.enforceSameUidWriteAccess(callingUid = 10123, ownUid = 10123)

        // Different UID throws SecurityException
        assertThrows(SecurityException::class.java) {
            W10mThemeProvider.enforceSameUidWriteAccess(callingUid = 10999, ownUid = 10123)
        }
    }

    @Test
    fun `formatHexColor round-trips cleanly through W10mThemeContract for all palette accents`() {
        for (accent in W10mAccentPalette) {
            val formatted = W10mThemeProvider.formatHexColor(accent.colorHex)
            val parsed = W10mThemeContract.parseCursorOrDefault(
                mapOf(W10mThemeContract.KEY_ACCENT_COLOR to formatted)
            )
            assertEquals("Round-trip failed for ${accent.name}", accent.colorHex, parsed.accentColorHex)
        }
    }
}
