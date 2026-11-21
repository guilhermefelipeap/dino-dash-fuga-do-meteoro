package com.w10m.phone.domain

import android.telecom.Call
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

class CallStateReducerTest {

    @Test
    fun isEmergencyNumber_recognizesStandardAndFormattedEmergencyNumbers() {
        assertTrue(CallStateReducer.isEmergencyNumber("190"))
        assertTrue(CallStateReducer.isEmergencyNumber("192"))
        assertTrue(CallStateReducer.isEmergencyNumber("193"))
        assertTrue(CallStateReducer.isEmergencyNumber("911"))
        assertTrue(CallStateReducer.isEmergencyNumber("112"))
        assertTrue(CallStateReducer.isEmergencyNumber("(190)"))
        assertTrue(CallStateReducer.isEmergencyNumber("9-1-1"))
        assertTrue(CallStateReducer.isEmergencyNumber(" 1 1 2 "))
    }

    @Test
    fun isEmergencyNumber_returnsFalseForNormalAndEmptyNumbers() {
        assertFalse(CallStateReducer.isEmergencyNumber("+5511999999999"))
        assertFalse(CallStateReducer.isEmergencyNumber(""))
        assertFalse(CallStateReducer.isEmergencyNumber("   "))
        assertFalse(CallStateReducer.isEmergencyNumber("1900"))
        assertFalse(CallStateReducer.isEmergencyNumber("0800123456"))
    }

    @Test
    fun normalizeNumber_stripsFormattingPreservingLeadingPlusAndDialableChars() {
        assertEquals("190", CallStateReducer.normalizeNumber("(190)"))
        assertEquals("911", CallStateReducer.normalizeNumber("9-1-1"))
        assertEquals("+5511999999999", CallStateReducer.normalizeNumber("+55 (11) 99999-9999"))
        assertEquals("*#06#", CallStateReducer.normalizeNumber("*#06#"))
        assertEquals("", CallStateReducer.normalizeNumber("   "))
    }

    @Test
    fun emergencyCalls_alwaysEnableDirectHangupDtmfAndLockscreenBypass() {
        val states = listOf(
            Call.STATE_DIALING,
            Call.STATE_ACTIVE,
            Call.STATE_RINGING,
            Call.STATE_HOLDING,
            Call.STATE_DISCONNECTED
        )

        states.forEach { telecomState ->
            val uiState = CallStateReducer.mapCallState(
                telecomState = telecomState,
                displayNumber = "190",
                isEmergency = true
            )
            assertTrue("Expected isEmergency=true for state $telecomState", uiState.isEmergency)
            assertTrue("Expected allowDirectHangup=true for state $telecomState", uiState.allowDirectHangup)
            assertTrue("Expected showDtmfToggle=true for state $telecomState", uiState.showDtmfToggle)
            assertTrue("Expected bypassLockscreen=true for state $telecomState", uiState.bypassLockscreen)
        }
    }

    @Test
    fun mapCallState_infersEmergencyFromDisplayNumberEvenIfFlagFalse() {
        val uiState = CallStateReducer.mapCallState(
            telecomState = Call.STATE_DIALING,
            displayNumber = "9-1-1",
            isEmergency = false
        )
        assertTrue(uiState.isEmergency)
        assertTrue(uiState.allowDirectHangup)
        assertTrue(uiState.showDtmfToggle)
        assertTrue(uiState.bypassLockscreen)
    }

    @Test
    fun mapCallState_mapsTelecomStatesToW10mCallPhases() {
        assertEquals(
            W10mCallPhase.RINGING,
            CallStateReducer.mapCallState(Call.STATE_RINGING, "+5511999999999", false).phase
        )
        assertEquals(
            W10mCallPhase.DIALING,
            CallStateReducer.mapCallState(Call.STATE_DIALING, "+5511999999999", false).phase
        )
        assertEquals(
            W10mCallPhase.DIALING,
            CallStateReducer.mapCallState(Call.STATE_CONNECTING, "+5511999999999", false).phase
        )
        assertEquals(
            W10mCallPhase.ACTIVE,
            CallStateReducer.mapCallState(Call.STATE_ACTIVE, "+5511999999999", false).phase
        )
        assertEquals(
            W10mCallPhase.HOLDING,
            CallStateReducer.mapCallState(Call.STATE_HOLDING, "+5511999999999", false).phase
        )
        assertEquals(
            W10mCallPhase.DISCONNECTED,
            CallStateReducer.mapCallState(Call.STATE_DISCONNECTED, "+5511999999999", false).phase
        )
    }

    @Test
    fun nonEmergencyRingingCall_doesNotShowDtmfToggleUntilAnswered() {
        val ringing = CallStateReducer.mapCallState(
            telecomState = Call.STATE_RINGING,
            displayNumber = "+5511999999999",
            isEmergency = false
        )
        assertFalse(ringing.isEmergency)
        assertFalse(ringing.showDtmfToggle)
        assertTrue(ringing.bypassLockscreen)
        assertTrue(ringing.allowDirectHangup)

        val active = CallStateReducer.mapCallState(
            telecomState = Call.STATE_ACTIVE,
            displayNumber = "+5511999999999",
            isEmergency = false
        )
        assertTrue(active.showDtmfToggle)
        assertTrue(active.allowDirectHangup)
    }
}
