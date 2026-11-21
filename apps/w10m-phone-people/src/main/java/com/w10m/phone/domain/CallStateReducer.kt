package com.w10m.phone.domain

import android.telecom.Call

enum class W10mCallPhase {
    RINGING,
    DIALING,
    ACTIVE,
    HOLDING,
    DISCONNECTED
}

data class W10mCallUiState(
    val phase: W10mCallPhase,
    val displayNumber: String,
    val isEmergency: Boolean,
    val allowDirectHangup: Boolean,
    val showDtmfToggle: Boolean,
    val bypassLockscreen: Boolean,
    val isMuted: Boolean = false,
    val isSpeaker: Boolean = false,
    val isBluetooth: Boolean = false,
    val simLabel: String = "SIM 1"
)

object CallStateReducer {

    private val EMERGENCY_NUMBERS: Set<String> = setOf(
        "190",
        "192",
        "193",
        "911",
        "112",
        "191",
        "194",
        "197",
        "198",
        "199",
        "999",
        "000"
    )

    fun normalizeNumber(raw: String): String {
        val trimmed = raw.trim()
        if (trimmed.isEmpty()) return ""

        val builder = StringBuilder(trimmed.length)
        var hasLeadingPlus = false
        for (ch in trimmed) {
            when {
                ch == '+' && builder.isEmpty() && !hasLeadingPlus -> {
                    builder.append(ch)
                    hasLeadingPlus = true
                }
                ch.isDigit() || ch == '*' || ch == '#' -> builder.append(ch)
            }
        }
        return builder.toString()
    }

    fun isEmergencyNumber(raw: String): Boolean {
        val normalized = normalizeNumber(raw).removePrefix("+")
        if (normalized.isEmpty()) return false
        return EMERGENCY_NUMBERS.contains(normalized)
    }

    fun mapCallState(
        telecomState: Int,
        displayNumber: String,
        isEmergency: Boolean
    ): W10mCallUiState {
        val effectiveEmergency = isEmergency || isEmergencyNumber(displayNumber)
        val phase = when (telecomState) {
            Call.STATE_RINGING -> W10mCallPhase.RINGING
            Call.STATE_DIALING,
            Call.STATE_CONNECTING,
            Call.STATE_NEW,
            Call.STATE_SELECT_PHONE_ACCOUNT,
            Call.STATE_PULLING_CALL -> W10mCallPhase.DIALING
            Call.STATE_ACTIVE -> W10mCallPhase.ACTIVE
            Call.STATE_HOLDING -> W10mCallPhase.HOLDING
            Call.STATE_DISCONNECTED,
            Call.STATE_DISCONNECTING -> W10mCallPhase.DISCONNECTED
            else -> W10mCallPhase.DISCONNECTED
        }

        val showDtmf = effectiveEmergency ||
            phase == W10mCallPhase.ACTIVE ||
            phase == W10mCallPhase.DIALING ||
            phase == W10mCallPhase.HOLDING

        return W10mCallUiState(
            phase = phase,
            displayNumber = displayNumber.ifBlank { if (effectiveEmergency) "Emergência" else "Desconhecido" },
            isEmergency = effectiveEmergency,
            allowDirectHangup = true,
            showDtmfToggle = showDtmf,
            bypassLockscreen = true
        )
    }
}
