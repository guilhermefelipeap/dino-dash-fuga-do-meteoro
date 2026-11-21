package com.w10m.phone.ui

import android.os.Build
import android.os.Bundle
import android.view.WindowManager
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.systemBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.VolumeUp
import androidx.compose.material.icons.filled.BluetoothAudio
import androidx.compose.material.icons.filled.Call
import androidx.compose.material.icons.filled.CallEnd
import androidx.compose.material.icons.filled.Dialpad
import androidx.compose.material.icons.filled.MicOff
import androidx.compose.material.icons.filled.Pause
import androidx.compose.material.icons.filled.SimCard
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.w10m.core.theme.W10mColors
import com.w10m.core.theme.W10mTheme
import com.w10m.core.theme.W10mThemeClient
import com.w10m.core.theme.W10mThemeState
import com.w10m.phone.domain.W10mCallPhase
import com.w10m.phone.domain.W10mCallUiState
import com.w10m.phone.service.W10mInCallService
import kotlinx.coroutines.delay

private val W10mDangerRed = Color(0xFFA20025)
private val W10mAnswerGreen = Color(0xFF008A00)

class InCallActivity : ComponentActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        configureLockscreenBypass()

        val themeState = runCatching {
            W10mThemeClient(this).loadThemeState()
        }.getOrElse {
            W10mThemeState()
        }

        setContent {
            W10mTheme(state = themeState) {
                val callState by W10mInCallService.uiState.collectAsState()

                LaunchedEffect(callState?.phase) {
                    if (callState == null || callState?.phase == W10mCallPhase.DISCONNECTED) {
                        delay(1200L)
                        finish()
                    }
                }

                InCallScreen(
                    state = callState,
                    onAnswer = { W10mInCallService.answer() },
                    onReject = { W10mInCallService.reject() },
                    onHangup = { W10mInCallService.disconnect() },
                    onToggleMute = { W10mInCallService.toggleMute() },
                    onToggleSpeaker = { W10mInCallService.toggleSpeaker() },
                    onToggleBluetooth = { W10mInCallService.toggleBluetooth() },
                    onToggleHold = { W10mInCallService.toggleHold() },
                    onDtmfDigit = { W10mInCallService.playDtmfTone(it) },
                    onClose = { finish() }
                )
            }
        }
    }

    private fun configureLockscreenBypass() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O_MR1) {
            setShowWhenLocked(true)
            setTurnScreenOn(true)
        } else {
            @Suppress("DEPRECATION")
            window.addFlags(
                WindowManager.LayoutParams.FLAG_SHOW_WHEN_LOCKED or
                    WindowManager.LayoutParams.FLAG_TURN_SCREEN_ON
            )
        }
        window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
    }
}

@Composable
private fun InCallScreen(
    state: W10mCallUiState?,
    onAnswer: () -> Unit,
    onReject: () -> Unit,
    onHangup: () -> Unit,
    onToggleMute: () -> Unit,
    onToggleSpeaker: () -> Unit,
    onToggleBluetooth: () -> Unit,
    onToggleHold: () -> Unit,
    onDtmfDigit: (Char) -> Unit,
    onClose: () -> Unit
) {
    var showKeypad by remember { mutableStateOf(false) }
    var dtmfDigits by remember { mutableStateOf("") }
    var elapsedSeconds by remember { mutableIntStateOf(0) }

    LaunchedEffect(state?.phase) {
        if (state?.phase == W10mCallPhase.ACTIVE) {
            while (true) {
                delay(1000L)
                elapsedSeconds += 1
            }
        } else if (state?.phase == W10mCallPhase.DIALING || state?.phase == W10mCallPhase.RINGING) {
            elapsedSeconds = 0
        }
    }

    val effectiveState = state ?: W10mCallUiState(
        phase = W10mCallPhase.DISCONNECTED,
        displayNumber = "Chamada encerrada",
        isEmergency = false,
        allowDirectHangup = true,
        showDtmfToggle = false,
        bypassLockscreen = true
    )

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(W10mColors.DarkBackground)
            .systemBarsPadding()
            .padding(horizontal = 20.dp, vertical = 16.dp),
        verticalArrangement = Arrangement.SpaceBetween
    ) {
        // Top Header: Emergency banner + Caller info + Dual-SIM label
        Column(modifier = Modifier.fillMaxWidth()) {
            if (effectiveState.isEmergency) {
                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .background(W10mDangerRed)
                        .padding(horizontal = 12.dp, vertical = 8.dp)
                ) {
                    Text(
                        text = "CHAMADA DE EMERGÊNCIA",
                        color = Color.White,
                        style = MaterialTheme.typography.labelMedium,
                        fontWeight = FontWeight.Bold
                    )
                }
                Spacer(modifier = Modifier.height(12.dp))
            }

            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.SpaceBetween,
                verticalAlignment = Alignment.CenterVertically
            ) {
                Text(
                    text = phaseLabel(effectiveState.phase, elapsedSeconds),
                    color = W10mColors.DarkSecondaryText,
                    style = MaterialTheme.typography.titleMedium
                )
                Box(
                    modifier = Modifier
                        .background(W10mColors.DarkSurface)
                        .border(1.dp, W10mColors.DarkBorder)
                        .padding(horizontal = 10.dp, vertical = 4.dp)
                ) {
                    Text(
                        text = effectiveState.simLabel,
                        color = W10mColors.DarkPrimaryText,
                        style = MaterialTheme.typography.labelMedium
                    )
                }
            }

            Spacer(modifier = Modifier.height(12.dp))

            Text(
                text = effectiveState.displayNumber,
                color = W10mColors.DarkPrimaryText,
                fontSize = 34.sp,
                fontWeight = FontWeight.Light,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )

            if (dtmfDigits.isNotEmpty()) {
                Spacer(modifier = Modifier.height(6.dp))
                Text(
                    text = dtmfDigits,
                    color = MaterialTheme.colorScheme.primary,
                    style = MaterialTheme.typography.titleLarge,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis
                )
            }
        }

        // Middle Area: DTMF Keypad or W10M In-Call Control Tiles
        if (showKeypad && effectiveState.showDtmfToggle) {
            InCallDtmfKeypad(
                onDigit = { digit ->
                    dtmfDigits += digit
                    onDtmfDigit(digit)
                },
                onHide = { showKeypad = false }
            )
        } else if (effectiveState.phase == W10mCallPhase.RINGING) {
            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .weight(1f),
                verticalArrangement = Arrangement.Center,
                horizontalAlignment = Alignment.CenterHorizontally
            ) {
                Text(
                    text = "chamada recebida",
                    color = W10mColors.DarkSecondaryText,
                    style = MaterialTheme.typography.headlineMedium
                )
                if (effectiveState.showDtmfToggle) {
                    Spacer(modifier = Modifier.height(16.dp))
                    Box(
                        modifier = Modifier
                            .background(W10mColors.DarkSurface)
                            .border(1.dp, W10mColors.DarkBorder)
                            .clickable { showKeypad = true }
                            .padding(horizontal = 20.dp, vertical = 10.dp)
                    ) {
                        Text(
                            text = "teclado",
                            color = W10mColors.DarkPrimaryText,
                            style = MaterialTheme.typography.labelMedium
                        )
                    }
                }
            }
        } else if (effectiveState.phase != W10mCallPhase.DISCONNECTED) {
            Column(
                modifier = Modifier.fillMaxWidth(),
                verticalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.spacedBy(8.dp)
                ) {
                    InCallTile(
                        label = "mudo",
                        icon = Icons.Filled.MicOff,
                        active = effectiveState.isMuted,
                        modifier = Modifier.weight(1f),
                        onClick = onToggleMute
                    )
                    InCallTile(
                        label = "teclado",
                        icon = Icons.Filled.Dialpad,
                        active = showKeypad,
                        enabled = effectiveState.showDtmfToggle,
                        modifier = Modifier.weight(1f),
                        onClick = { showKeypad = !showKeypad }
                    )
                    InCallTile(
                        label = "viva-voz",
                        icon = Icons.AutoMirrored.Filled.VolumeUp,
                        active = effectiveState.isSpeaker,
                        modifier = Modifier.weight(1f),
                        onClick = onToggleSpeaker
                    )
                }
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.spacedBy(8.dp)
                ) {
                    InCallTile(
                        label = "bluetooth",
                        icon = Icons.Filled.BluetoothAudio,
                        active = effectiveState.isBluetooth,
                        modifier = Modifier.weight(1f),
                        onClick = onToggleBluetooth
                    )
                    InCallTile(
                        label = "espera",
                        icon = Icons.Filled.Pause,
                        active = effectiveState.phase == W10mCallPhase.HOLDING,
                        modifier = Modifier.weight(1f),
                        onClick = onToggleHold
                    )
                    InCallTile(
                        label = effectiveState.simLabel,
                        icon = Icons.Filled.SimCard,
                        active = false,
                        enabled = false,
                        modifier = Modifier.weight(1f),
                        onClick = {}
                    )
                }
            }
        } else {
            Spacer(modifier = Modifier.height(16.dp))
        }

        // Bottom Bar: Incoming Answer/Reject OR Unobstructed Red Hangup Bar
        Column(modifier = Modifier.fillMaxWidth()) {
            when {
                effectiveState.phase == W10mCallPhase.RINGING -> {
                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        horizontalArrangement = Arrangement.spacedBy(8.dp)
                    ) {
                        Box(
                            modifier = Modifier
                                .weight(1f)
                                .height(56.dp)
                                .background(W10mAnswerGreen)
                                .clickable(onClick = onAnswer),
                            contentAlignment = Alignment.Center
                        ) {
                            Row(verticalAlignment = Alignment.CenterVertically) {
                                Icon(
                                    imageVector = Icons.Filled.Call,
                                    contentDescription = "Atender",
                                    tint = Color.White
                                )
                                Spacer(modifier = Modifier.width(8.dp))
                                Text(
                                    text = "atender",
                                    color = Color.White,
                                    style = MaterialTheme.typography.titleMedium
                                )
                            }
                        }
                        Box(
                            modifier = Modifier
                                .weight(1f)
                                .height(56.dp)
                                .background(W10mDangerRed)
                                .clickable(onClick = onReject),
                            contentAlignment = Alignment.Center
                        ) {
                            Row(verticalAlignment = Alignment.CenterVertically) {
                                Icon(
                                    imageVector = Icons.Filled.CallEnd,
                                    contentDescription = "Recusar",
                                    tint = Color.White
                                )
                                Spacer(modifier = Modifier.width(8.dp))
                                Text(
                                    text = "recusar",
                                    color = Color.White,
                                    style = MaterialTheme.typography.titleMedium
                                )
                            }
                        }
                    }
                }
                effectiveState.phase == W10mCallPhase.DISCONNECTED -> {
                    Box(
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(54.dp)
                            .background(W10mColors.DarkSurface)
                            .border(1.dp, W10mColors.DarkBorder)
                            .clickable(onClick = onClose),
                        contentAlignment = Alignment.Center
                    ) {
                        Text(
                            text = "fechar",
                            color = W10mColors.DarkPrimaryText,
                            style = MaterialTheme.typography.titleMedium
                        )
                    }
                }
                else -> {
                    if (effectiveState.allowDirectHangup) {
                        Box(
                            modifier = Modifier
                                .fillMaxWidth()
                                .height(58.dp)
                                .background(W10mDangerRed)
                                .clickable(onClick = onHangup),
                            contentAlignment = Alignment.Center
                        ) {
                            Row(verticalAlignment = Alignment.CenterVertically) {
                                Icon(
                                    imageVector = Icons.Filled.CallEnd,
                                    contentDescription = "Encerrar chamada",
                                    tint = Color.White,
                                    modifier = Modifier.size(24.dp)
                                )
                                Spacer(modifier = Modifier.width(10.dp))
                                Text(
                                    text = "encerrar",
                                    color = Color.White,
                                    style = MaterialTheme.typography.titleLarge
                                )
                            }
                        }
                    }
                }
            }
        }
    }
}

@Composable
private fun InCallTile(
    label: String,
    icon: ImageVector,
    active: Boolean,
    modifier: Modifier = Modifier,
    enabled: Boolean = true,
    onClick: () -> Unit
) {
    val bgColor = if (active) MaterialTheme.colorScheme.primary else W10mColors.DarkSurface
    val contentColor = if (enabled) W10mColors.DarkPrimaryText else W10mColors.DarkSecondaryText

    Column(
        modifier = modifier
            .height(84.dp)
            .background(bgColor)
            .border(1.dp, W10mColors.DarkBorder)
            .then(if (enabled) Modifier.clickable(onClick = onClick) else Modifier)
            .padding(8.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.Center
    ) {
        Icon(
            imageVector = icon,
            contentDescription = label,
            tint = contentColor,
            modifier = Modifier.size(24.dp)
        )
        Spacer(modifier = Modifier.height(6.dp))
        Text(
            text = label,
            color = contentColor,
            style = MaterialTheme.typography.labelMedium,
            maxLines = 1,
            overflow = TextOverflow.Ellipsis
        )
    }
}

@Composable
private fun InCallDtmfKeypad(
    onDigit: (Char) -> Unit,
    onHide: () -> Unit
) {
    val rows = listOf(
        listOf('1', '2', '3'),
        listOf('4', '5', '6'),
        listOf('7', '8', '9'),
        listOf('*', '0', '#')
    )

    Column(
        modifier = Modifier.fillMaxWidth(),
        verticalArrangement = Arrangement.spacedBy(6.dp)
    ) {
        rows.forEach { row ->
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.spacedBy(6.dp)
            ) {
                row.forEach { digit ->
                    Box(
                        modifier = Modifier
                            .weight(1f)
                            .height(54.dp)
                            .background(W10mColors.DarkSurface)
                            .border(1.dp, W10mColors.DarkBorder)
                            .clickable { onDigit(digit) },
                        contentAlignment = Alignment.Center
                    ) {
                        Text(
                            text = digit.toString(),
                            color = W10mColors.DarkPrimaryText,
                            fontSize = 24.sp,
                            fontWeight = FontWeight.Light,
                            textAlign = TextAlign.Center
                        )
                    }
                }
            }
        }
        Box(
            modifier = Modifier
                .fillMaxWidth()
                .height(42.dp)
                .background(W10mColors.DarkSurface)
                .border(1.dp, W10mColors.DarkBorder)
                .clickable(onClick = onHide),
            contentAlignment = Alignment.Center
        ) {
            Text(
                text = "ocultar teclado",
                color = W10mColors.DarkSecondaryText,
                style = MaterialTheme.typography.labelMedium
            )
        }
    }
}

private fun phaseLabel(phase: W10mCallPhase, elapsedSeconds: Int): String {
    return when (phase) {
        W10mCallPhase.RINGING -> "chamando"
        W10mCallPhase.DIALING -> "discando..."
        W10mCallPhase.ACTIVE -> {
            val mins = elapsedSeconds / 60
            val secs = elapsedSeconds % 60
            String.format("%02d:%02d", mins, secs)
        }
        W10mCallPhase.HOLDING -> "em espera"
        W10mCallPhase.DISCONNECTED -> "encerrada"
    }
}
