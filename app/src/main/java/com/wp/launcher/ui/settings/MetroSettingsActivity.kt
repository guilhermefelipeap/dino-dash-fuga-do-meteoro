package com.wp.launcher.ui.settings

import android.app.role.RoleManager
import android.content.Intent
import android.os.Build
import android.os.Bundle
import android.provider.Settings
import androidx.activity.ComponentActivity
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ExperimentalLayoutApi
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawingPadding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.Slider
import androidx.compose.material3.SliderDefaults
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.RectangleShape
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.wp.launcher.data.LauncherPreferencesRepository
import com.wp.launcher.data.launcherDataStore
import com.wp.launcher.ui.theme.AccentColor
import com.wp.launcher.ui.theme.BackgroundStyle
import com.wp.launcher.ui.theme.LocalMetroPalette
import com.wp.launcher.ui.theme.MetroAppearance
import com.wp.launcher.ui.theme.MetroTheme
import com.wp.launcher.ui.theme.ThemeMode
import kotlinx.coroutines.launch

class MetroSettingsActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        val repo = LauncherPreferencesRepository(applicationContext.launcherDataStore)

        setContent {
            val appearance by repo.appearanceFlow.collectAsState(initial = MetroAppearance())
            val scope = rememberCoroutineScope()

            MetroTheme(appearance = appearance) {
                MetroSettingsScreen(
                    appearance = appearance,
                    onUpdateAppearance = { updated ->
                        scope.launch { repo.saveAppearance(updated) }
                    },
                    onBack = { finish() }
                )
            }
        }
    }
}

@OptIn(ExperimentalLayoutApi::class)
@Composable
private fun MetroSettingsScreen(
    appearance: MetroAppearance,
    onUpdateAppearance: (MetroAppearance) -> Unit,
    onBack: () -> Unit
) {
    val palette = LocalMetroPalette.current
    val context = LocalContext.current
    val scrollState = rememberScrollState()

    val wallpaperPicker = rememberLauncherForActivityResult(
        ActivityResultContracts.OpenDocument()
    ) { uri ->
        if (uri != null) {
            runCatching {
                context.contentResolver.takePersistableUriPermission(
                    uri,
                    Intent.FLAG_GRANT_READ_URI_PERMISSION
                )
            }
            onUpdateAppearance(
                appearance.copy(
                    backgroundStyle = BackgroundStyle.WALLPAPER,
                    wallpaperUri = uri.toString()
                )
            )
        }
    }

    val homeRoleLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.StartActivityForResult()
    ) { }

    val systemShortcuts = remember {
        listOf(
            "Wi-Fi" to Settings.ACTION_WIFI_SETTINGS,
            "Bluetooth" to Settings.ACTION_BLUETOOTH_SETTINGS,
            "Som e vibração" to Settings.ACTION_SOUND_SETTINGS,
            "Tela e brilho" to Settings.ACTION_DISPLAY_SETTINGS,
            "Bateria" to Settings.ACTION_BATTERY_SAVER_SETTINGS,
            "Todos os ajustes do Android" to Settings.ACTION_SETTINGS
        )
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(palette.background)
            .safeDrawingPadding()
            .verticalScroll(scrollState)
            .padding(horizontal = 16.dp, vertical = 12.dp)
    ) {
        Row(verticalAlignment = Alignment.CenterVertically) {
            IconButton(onClick = onBack) {
                Icon(Icons.AutoMirrored.Filled.ArrowBack, contentDescription = "Voltar", tint = palette.onBackground)
            }
            Text("CONFIGURAÇÕES", color = palette.accent, fontSize = 13.sp, fontWeight = FontWeight.Bold)
        }

        Text(
            text = "sistema",
            color = palette.onBackground,
            fontSize = 36.sp,
            fontWeight = FontWeight.Light,
            modifier = Modifier.padding(vertical = 8.dp)
        )

        SectionLabel("tema")
        Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
            ThemeChoiceButton(
                label = "escuro",
                selected = appearance.themeMode == ThemeMode.DARK,
                onClick = { onUpdateAppearance(appearance.copy(themeMode = ThemeMode.DARK)) }
            )
            ThemeChoiceButton(
                label = "claro",
                selected = appearance.themeMode == ThemeMode.LIGHT,
                onClick = { onUpdateAppearance(appearance.copy(themeMode = ThemeMode.LIGHT)) }
            )
        }

        Spacer(modifier = Modifier.height(20.dp))
        SectionLabel("cor de destaque")
        FlowRow(
            horizontalArrangement = Arrangement.spacedBy(10.dp),
            verticalArrangement = Arrangement.spacedBy(10.dp)
        ) {
            AccentColor.entries.forEach { preset ->
                val selected = appearance.accentColor == preset
                Box(
                    modifier = Modifier
                        .size(44.dp)
                        .background(Color(preset.colorHex))
                        .then(
                            if (selected) Modifier.border(3.dp, palette.onBackground) else Modifier
                        )
                        .clickable { onUpdateAppearance(appearance.copy(accentColor = preset)) }
                )
            }
        }

        Spacer(modifier = Modifier.height(20.dp))
        SectionLabel("tela inicial")
        Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
            ThemeChoiceButton(
                label = "fundo sólido",
                selected = appearance.backgroundStyle == BackgroundStyle.SOLID,
                onClick = { onUpdateAppearance(appearance.copy(backgroundStyle = BackgroundStyle.SOLID)) }
            )
            ThemeChoiceButton(
                label = "papel de parede",
                selected = appearance.backgroundStyle == BackgroundStyle.WALLPAPER,
                onClick = { wallpaperPicker.launch(arrayOf("image/*")) }
            )
        }

        if (appearance.backgroundStyle == BackgroundStyle.WALLPAPER) {
            Spacer(modifier = Modifier.height(12.dp))
            Text(
                text = "opacidade das tiles: ${(appearance.tileOpacity * 100).toInt()}%",
                color = palette.secondaryText,
                fontSize = 14.sp
            )
            Slider(
                value = appearance.tileOpacity,
                onValueChange = { onUpdateAppearance(appearance.copy(tileOpacity = it)) },
                valueRange = 0.25f..1.0f,
                colors = SliderDefaults.colors(
                    thumbColor = palette.accent,
                    activeTrackColor = palette.accent
                )
            )
        }

        Spacer(modifier = Modifier.height(20.dp))
        SectionLabel("modo imersivo (tela cheia)")
        Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
            ThemeChoiceButton(
                label = "ativado",
                selected = appearance.immersiveMode,
                onClick = { onUpdateAppearance(appearance.copy(immersiveMode = true)) }
            )
            ThemeChoiceButton(
                label = "desativado",
                selected = !appearance.immersiveMode,
                onClick = { onUpdateAppearance(appearance.copy(immersiveMode = false)) }
            )
        }

        Spacer(modifier = Modifier.height(20.dp))
        SectionLabel("integração android")

        Button(
            onClick = {
                if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
                    val roleManager = context.getSystemService(RoleManager::class.java)
                    if (roleManager != null && roleManager.isRoleAvailable(RoleManager.ROLE_HOME)) {
                        homeRoleLauncher.launch(roleManager.createRequestRoleIntent(RoleManager.ROLE_HOME))
                        return@Button
                    }
                }
                runCatching {
                    context.startActivity(Intent(Settings.ACTION_HOME_SETTINGS))
                }
            },
            shape = RectangleShape,
            colors = ButtonDefaults.buttonColors(containerColor = palette.accent),
            modifier = Modifier.fillMaxWidth()
        ) {
            Text("definir como launcher padrão", color = Color.White)
        }

        Spacer(modifier = Modifier.height(10.dp))

        Button(
            onClick = {
                runCatching {
                    context.startActivity(Intent(Settings.ACTION_NOTIFICATION_LISTENER_SETTINGS))
                }
            },
            shape = RectangleShape,
            colors = ButtonDefaults.buttonColors(containerColor = palette.cardBackground),
            modifier = Modifier.fillMaxWidth()
        ) {
            Text("ativar live tiles (acesso a notificações)", color = palette.onBackground)
        }

        Spacer(modifier = Modifier.height(24.dp))
        SectionLabel("atalhos do aparelho")
        systemShortcuts.forEach { (title, action) ->
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .clickable {
                        runCatching { context.startActivity(Intent(action)) }
                    }
                    .padding(vertical = 12.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                Box(
                    modifier = Modifier
                        .width(6.dp)
                        .height(22.dp)
                        .background(palette.accent)
                )
                Spacer(modifier = Modifier.width(12.dp))
                Text(title, color = palette.onBackground, fontSize = 19.sp, fontWeight = FontWeight.Light)
            }
        }
        Spacer(modifier = Modifier.height(24.dp))
    }
}

@Composable
private fun SectionLabel(text: String) {
    val palette = LocalMetroPalette.current
    Text(
        text = text,
        color = palette.secondaryText,
        fontSize = 14.sp,
        modifier = Modifier.padding(bottom = 8.dp)
    )
}

@Composable
private fun ThemeChoiceButton(label: String, selected: Boolean, onClick: () -> Unit) {
    val palette = LocalMetroPalette.current
    Box(
        modifier = Modifier
            .background(if (selected) palette.accent else palette.cardBackground)
            .clickable(onClick = onClick)
            .padding(horizontal = 16.dp, vertical = 10.dp)
    ) {
        Text(
            text = label,
            color = if (selected) Color.White else palette.onBackground,
            fontSize = 16.sp,
            fontWeight = FontWeight.Light
        )
    }
}
