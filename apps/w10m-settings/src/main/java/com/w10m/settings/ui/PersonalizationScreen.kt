package com.w10m.settings.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.aspectRatio
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.systemBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.filled.Check
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Slider
import androidx.compose.material3.SliderDefaults
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.w10m.core.theme.W10mAccentPalette
import com.w10m.core.theme.W10mThemeContract
import com.w10m.core.theme.W10mThemeState
import kotlin.math.roundToInt

private data class SearchTargetOption(
    val id: String,
    val title: String,
    val subtitle: String
)

private val SearchTargetOptions = listOf(
    SearchTargetOption("universal", "Pesquisa Universal W10M", "Aplicativos, contatos e web"),
    SearchTargetOption("web", "Navegador Web", "Abrir busca diretamente no navegador"),
    SearchTargetOption("apps", "Lista de Aplicativos", "Filtrar aplicativos instalados")
)

@Composable
fun PersonalizationScreen(
    themeState: W10mThemeState,
    onUpdateTheme: (W10mThemeState) -> Unit,
    onBack: () -> Unit
) {
    val scrollState = rememberScrollState()
    val colors = MaterialTheme.colorScheme

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(colors.background)
            .systemBarsPadding()
    ) {
        // W10M Header
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = 12.dp, vertical = 14.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Box(
                modifier = Modifier
                    .size(40.dp)
                    .clickable(onClick = onBack),
                contentAlignment = Alignment.Center
            ) {
                Icon(
                    imageVector = Icons.AutoMirrored.Filled.ArrowBack,
                    contentDescription = "Voltar",
                    tint = colors.onBackground
                )
            }
            Spacer(modifier = Modifier.width(8.dp))
            Text(
                text = "Personalização",
                style = MaterialTheme.typography.headlineMedium,
                color = colors.onBackground,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
        }

        HorizontalDivider(thickness = 1.dp, color = colors.outline)

        Column(
            modifier = Modifier
                .fillMaxSize()
                .verticalScroll(scrollState)
                .padding(horizontal = 16.dp, vertical = 16.dp),
            verticalArrangement = Arrangement.spacedBy(24.dp)
        ) {
            // 1. Modo de tema (Escuro / Claro)
            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Text(
                    text = "ESCOLHA SEU MODO",
                    style = MaterialTheme.typography.labelMedium,
                    color = colors.onSurfaceVariant
                )
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.spacedBy(8.dp)
                ) {
                    W10mModeOptionTile(
                        label = "Escuro",
                        selected = themeState.darkMode,
                        onClick = { onUpdateTheme(themeState.copy(darkMode = true)) },
                        modifier = Modifier.weight(1f)
                    )
                    W10mModeOptionTile(
                        label = "Claro",
                        selected = !themeState.darkMode,
                        onClick = { onUpdateTheme(themeState.copy(darkMode = false)) },
                        modifier = Modifier.weight(1f)
                    )
                }
            }

            // 2. Cor de destaque (8-color W10mAccentPalette grid)
            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Text(
                    text = "COR DE DESTAQUE",
                    style = MaterialTheme.typography.labelMedium,
                    color = colors.onSurfaceVariant
                )
                val rows = W10mAccentPalette.chunked(4)
                Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                    rows.forEach { rowAccents ->
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.spacedBy(8.dp)
                        ) {
                            rowAccents.forEach { accent ->
                                val isSelected = themeState.accentColorHex == accent.colorHex
                                Column(
                                    modifier = Modifier.weight(1f),
                                    verticalArrangement = Arrangement.spacedBy(4.dp)
                                ) {
                                    Box(
                                        modifier = Modifier
                                            .fillMaxWidth()
                                            .aspectRatio(1f)
                                            .background(Color(accent.colorHex))
                                            .border(
                                                width = if (isSelected) 2.dp else 1.dp,
                                                color = if (isSelected) colors.onBackground else colors.outline
                                            )
                                            .clickable {
                                                onUpdateTheme(themeState.copy(accentColorHex = accent.colorHex))
                                            },
                                        contentAlignment = Alignment.Center
                                    ) {
                                        if (isSelected) {
                                            Icon(
                                                imageVector = Icons.Filled.Check,
                                                contentDescription = accent.name,
                                                tint = Color.White,
                                                modifier = Modifier.size(22.dp)
                                            )
                                        }
                                    }
                                    Text(
                                        text = accent.name,
                                        style = MaterialTheme.typography.labelSmall,
                                        color = if (isSelected) colors.onBackground else colors.onSurfaceVariant,
                                        maxLines = 1,
                                        overflow = TextOverflow.Ellipsis
                                    )
                                }
                            }
                        }
                    }
                }
            }

            // 3. Opacidade dos blocos
            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                val opacityPercent = (themeState.tileOpacity * 100f).roundToInt()
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.SpaceBetween,
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    Text(
                        text = "OPACIDADE DOS BLOCOS",
                        style = MaterialTheme.typography.labelMedium,
                        color = colors.onSurfaceVariant
                    )
                    Text(
                        text = "$opacityPercent%",
                        style = MaterialTheme.typography.titleMedium,
                        color = colors.onBackground
                    )
                }

                Row(
                    modifier = Modifier.fillMaxWidth(),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(12.dp)
                ) {
                    Box(
                        modifier = Modifier
                            .size(44.dp)
                            .background(colors.surface)
                            .border(1.dp, colors.outline),
                        contentAlignment = Alignment.Center
                    ) {
                        Box(
                            modifier = Modifier
                                .fillMaxSize()
                                .background(Color(themeState.accentColorHex).copy(alpha = themeState.tileOpacity))
                        )
                    }

                    Slider(
                        value = themeState.tileOpacity,
                        onValueChange = { raw ->
                            val snapped = (raw * 20f).roundToInt() / 20f
                            val clamped = snapped.coerceIn(
                                W10mThemeContract.MIN_TILE_OPACITY,
                                W10mThemeContract.MAX_TILE_OPACITY
                            )
                            onUpdateTheme(themeState.copy(tileOpacity = clamped))
                        },
                        valueRange = W10mThemeContract.MIN_TILE_OPACITY..W10mThemeContract.MAX_TILE_OPACITY,
                        modifier = Modifier.weight(1f),
                        colors = SliderDefaults.colors(
                            thumbColor = colors.primary,
                            activeTrackColor = colors.primary,
                            inactiveTrackColor = colors.outline
                        )
                    )
                }
            }

            // 4. Mostrar mais blocos (4/6 colunas)
            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Text(
                    text = "TELA INICIAL",
                    style = MaterialTheme.typography.labelMedium,
                    color = colors.onSurfaceVariant
                )
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .background(colors.surface)
                        .border(1.dp, colors.outline)
                        .clickable { onUpdateTheme(themeState.copy(moreTiles = !themeState.moreTiles)) }
                        .padding(horizontal = 14.dp, vertical = 14.dp),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.SpaceBetween
                ) {
                    Column(modifier = Modifier.weight(1f)) {
                        Text(
                            text = "Mostrar mais blocos",
                            style = MaterialTheme.typography.titleMedium,
                            color = colors.onSurface
                        )
                        Spacer(modifier = Modifier.height(2.dp))
                        Text(
                            text = if (themeState.moreTiles) {
                                "Ativado (grade de 6 colunas)"
                            } else {
                                "Desativado (grade de 4 colunas)"
                            },
                            style = MaterialTheme.typography.bodyMedium,
                            color = colors.onSurfaceVariant
                        )
                    }
                    Spacer(modifier = Modifier.width(12.dp))
                    W10mFlatToggle(checked = themeState.moreTiles)
                }
            }

            // 5. Alvo do botão Pesquisar na barra de navegação
            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Text(
                    text = "ALVO DO BOTÃO PESQUISAR",
                    style = MaterialTheme.typography.labelMedium,
                    color = colors.onSurfaceVariant
                )
                Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                    SearchTargetOptions.forEach { option ->
                        val isSelected = themeState.searchTarget == option.id
                        Row(
                            modifier = Modifier
                                .fillMaxWidth()
                                .background(if (isSelected) colors.primary.copy(alpha = 0.16f) else colors.surface)
                                .border(
                                    width = if (isSelected) 2.dp else 1.dp,
                                    color = if (isSelected) colors.primary else colors.outline
                                )
                                .clickable {
                                    onUpdateTheme(themeState.copy(searchTarget = option.id))
                                }
                                .padding(horizontal = 14.dp, vertical = 12.dp),
                            verticalAlignment = Alignment.CenterVertically,
                            horizontalArrangement = Arrangement.SpaceBetween
                        ) {
                            Column(modifier = Modifier.weight(1f)) {
                                Text(
                                    text = option.title,
                                    style = MaterialTheme.typography.bodyLarge,
                                    fontWeight = if (isSelected) FontWeight.SemiBold else FontWeight.Normal,
                                    color = colors.onSurface
                                )
                                Text(
                                    text = option.subtitle,
                                    style = MaterialTheme.typography.bodyMedium,
                                    color = colors.onSurfaceVariant
                                )
                            }
                            if (isSelected) {
                                Icon(
                                    imageVector = Icons.Filled.Check,
                                    contentDescription = "Selecionado",
                                    tint = colors.primary,
                                    modifier = Modifier.size(20.dp)
                                )
                            }
                        }
                    }
                }
            }

            Spacer(modifier = Modifier.height(16.dp))
        }
    }
}

@Composable
private fun W10mModeOptionTile(
    label: String,
    selected: Boolean,
    onClick: () -> Unit,
    modifier: Modifier = Modifier
) {
    val colors = MaterialTheme.colorScheme
    Box(
        modifier = modifier
            .height(48.dp)
            .background(if (selected) colors.primary else colors.surface)
            .border(
                width = 1.dp,
                color = if (selected) colors.primary else colors.outline
            )
            .clickable(onClick = onClick),
        contentAlignment = Alignment.Center
    ) {
        Text(
            text = label,
            style = MaterialTheme.typography.titleMedium,
            color = if (selected) Color.White else colors.onSurface
        )
    }
}

@Composable
private fun W10mFlatToggle(checked: Boolean) {
    val colors = MaterialTheme.colorScheme
    Row(
        modifier = Modifier
            .width(48.dp)
            .height(24.dp)
            .background(if (checked) colors.primary else colors.background)
            .border(2.dp, if (checked) colors.primary else colors.onSurface)
            .padding(3.dp),
        horizontalArrangement = if (checked) Arrangement.End else Arrangement.Start,
        verticalAlignment = Alignment.CenterVertically
    ) {
        Box(
            modifier = Modifier
                .size(14.dp)
                .background(if (checked) Color.White else colors.onSurface)
        )
    }
}
