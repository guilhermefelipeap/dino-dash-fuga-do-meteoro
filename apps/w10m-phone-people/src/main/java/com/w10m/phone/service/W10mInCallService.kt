package com.w10m.phone.service

import android.content.Intent
import android.os.Build
import android.os.Handler
import android.os.Looper
import android.telecom.Call
import android.telecom.CallAudioState
import android.telecom.InCallService
import android.telecom.VideoProfile
import com.w10m.phone.domain.CallStateReducer
import com.w10m.phone.domain.W10mCallPhase
import com.w10m.phone.domain.W10mCallUiState
import com.w10m.phone.ui.InCallActivity
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import java.lang.ref.WeakReference

class W10mInCallService : InCallService() {

    private var trackedCall: Call? = null

    private val callCallback = object : Call.Callback() {
        override fun onStateChanged(call: Call, state: Int) {
            publishState(call, state)
        }

        override fun onDetailsChanged(call: Call, details: Call.Details) {
            publishState(call, resolveTelecomState(call))
        }
    }

    override fun onCreate() {
        super.onCreate()
        serviceRef = WeakReference(this)
    }

    override fun onDestroy() {
        cancelPendingDtmfStop()
        trackedCall?.let { runCatching { it.unregisterCallback(callCallback) } }
        trackedCall = null
        activeCallRef = WeakReference(null)
        serviceRef = WeakReference(null)
        _uiState.value = null
        super.onDestroy()
    }

    override fun onCallAdded(call: Call) {
        super.onCallAdded(call)
        attachCall(call)
        publishState(call, resolveTelecomState(call))
        launchInCallUi()
    }

    override fun onCallRemoved(call: Call) {
        super.onCallRemoved(call)
        runCatching { call.unregisterCallback(callCallback) }
        if (trackedCall == call) {
            trackedCall = null
            activeCallRef = WeakReference(null)
        }

        val remaining = calls.firstOrNull { it != call }
        if (remaining != null) {
            attachCall(remaining)
            publishState(remaining, resolveTelecomState(remaining))
        } else {
            val previous = _uiState.value
            _uiState.value = previous?.copy(phase = W10mCallPhase.DISCONNECTED)
        }
    }

    @Deprecated("Deprecated in Android 14 in favor of onCallEndpointChanged; retained for minSdk 26 compatibility")
    override fun onCallAudioStateChanged(audioState: CallAudioState?) {
        @Suppress("DEPRECATION")
        super.onCallAudioStateChanged(audioState)
        val current = _uiState.value ?: return
        if (audioState == null) return
        _uiState.value = current.copy(
            isMuted = audioState.isMuted,
            isSpeaker = audioState.route == CallAudioState.ROUTE_SPEAKER,
            isBluetooth = audioState.route == CallAudioState.ROUTE_BLUETOOTH
        )
    }

    private fun attachCall(call: Call) {
        if (trackedCall != null && trackedCall != call) {
            runCatching { trackedCall?.unregisterCallback(callCallback) }
        }
        trackedCall = call
        activeCallRef = WeakReference(call)
        runCatching { call.registerCallback(callCallback) }
    }

    private fun launchInCallUi() {
        runCatching {
            val intent = Intent(this, InCallActivity::class.java).apply {
                addFlags(
                    Intent.FLAG_ACTIVITY_NEW_TASK or
                        Intent.FLAG_ACTIVITY_SINGLE_TOP or
                        Intent.FLAG_ACTIVITY_REORDER_TO_FRONT
                )
            }
            startActivity(intent)
        }
    }

    private fun publishState(call: Call, telecomState: Int) {
        val number = runCatching {
            call.details?.handle?.schemeSpecificPart
                ?.takeIf { it.isNotBlank() }
                ?: call.details?.callerDisplayName
                ?: ""
        }.getOrDefault("")

        val isEmergency = runCatching {
            val hasEmergencyFlag = call.details?.hasProperty(Call.Details.PROPERTY_EMERGENCY_CALLBACK_MODE) == true
            hasEmergencyFlag || CallStateReducer.isEmergencyNumber(number)
        }.getOrElse {
            CallStateReducer.isEmergencyNumber(number)
        }

        val simLabel = resolveSimLabel(call)
        @Suppress("DEPRECATION")
        val audio = runCatching { callAudioState }.getOrNull()

        val mapped = CallStateReducer.mapCallState(
            telecomState = telecomState,
            displayNumber = number,
            isEmergency = isEmergency
        )

        _uiState.value = mapped.copy(
            isMuted = audio?.isMuted ?: false,
            isSpeaker = audio?.route == CallAudioState.ROUTE_SPEAKER,
            isBluetooth = audio?.route == CallAudioState.ROUTE_BLUETOOTH,
            simLabel = simLabel
        )
    }

    private fun resolveTelecomState(call: Call): Int {
        return runCatching {
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
                call.details.state
            } else {
                @Suppress("DEPRECATION")
                call.state
            }
        }.getOrDefault(Call.STATE_DISCONNECTED)
    }

    private fun resolveSimLabel(call: Call): String {
        val accountId = runCatching { call.details?.accountHandle?.id.orEmpty() }.getOrDefault("")
        return when {
            accountId.contains("2") -> "SIM 2"
            else -> "SIM 1"
        }
    }

    companion object {
        private const val DTMF_TONE_DURATION_MS = 180L

        private val _uiState = MutableStateFlow<W10mCallUiState?>(null)
        val uiState: StateFlow<W10mCallUiState?> = _uiState.asStateFlow()

        private val mainHandler = Handler(Looper.getMainLooper())

        @Volatile
        private var pendingDtmfStop: Runnable? = null

        @Volatile
        private var serviceRef: WeakReference<W10mInCallService> = WeakReference(null)

        @Volatile
        private var activeCallRef: WeakReference<Call> = WeakReference(null)

        fun answer() {
            runCatching {
                activeCallRef.get()?.answer(VideoProfile.STATE_AUDIO_ONLY)
            }
        }

        fun reject() {
            runCatching {
                activeCallRef.get()?.reject(false, null)
            }
        }

        fun disconnect() {
            runCatching {
                activeCallRef.get()?.disconnect()
            }
        }

        fun toggleHold() {
            runCatching {
                val call = activeCallRef.get() ?: return
                val currentPhase = _uiState.value?.phase
                if (currentPhase == W10mCallPhase.HOLDING) {
                    call.unhold()
                } else {
                    call.hold()
                }
            }
        }

        fun toggleMute() {
            runCatching {
                val service = serviceRef.get() ?: return
                val nextMuted = !(_uiState.value?.isMuted ?: false)
                service.setMuted(nextMuted)
                _uiState.value = _uiState.value?.copy(isMuted = nextMuted)
            }
        }

        @Suppress("DEPRECATION")
        fun toggleSpeaker() {
            runCatching {
                val service = serviceRef.get() ?: return
                val currentlySpeaker = _uiState.value?.isSpeaker ?: false
                val nextRoute = if (currentlySpeaker) {
                    CallAudioState.ROUTE_WIRED_OR_EARPIECE
                } else {
                    CallAudioState.ROUTE_SPEAKER
                }
                service.setAudioRoute(nextRoute)
                _uiState.value = _uiState.value?.copy(
                    isSpeaker = !currentlySpeaker,
                    isBluetooth = false
                )
            }
        }

        @Suppress("DEPRECATION")
        fun toggleBluetooth() {
            runCatching {
                val service = serviceRef.get() ?: return
                val currentlyBt = _uiState.value?.isBluetooth ?: false
                val nextRoute = if (currentlyBt) {
                    CallAudioState.ROUTE_WIRED_OR_EARPIECE
                } else {
                    CallAudioState.ROUTE_BLUETOOTH
                }
                service.setAudioRoute(nextRoute)
                _uiState.value = _uiState.value?.copy(
                    isBluetooth = !currentlyBt,
                    isSpeaker = false
                )
            }
        }

        fun playDtmfTone(digit: Char) {
            runCatching {
                val call = activeCallRef.get() ?: return
                cancelPendingDtmfStop()
                call.stopDtmfTone()
                call.playDtmfTone(digit)
                val stopTask = Runnable {
                    runCatching { activeCallRef.get()?.stopDtmfTone() }
                    pendingDtmfStop = null
                }
                pendingDtmfStop = stopTask
                mainHandler.postDelayed(stopTask, DTMF_TONE_DURATION_MS)
            }
        }

        private fun cancelPendingDtmfStop() {
            pendingDtmfStop?.let { mainHandler.removeCallbacks(it) }
            pendingDtmfStop = null
        }
    }
}
