package com.w10m.settings.ui

import android.content.Intent
import android.os.Bundle
import android.provider.Settings
import androidx.activity.ComponentActivity
import androidx.activity.compose.BackHandler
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
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.text.BasicTextField
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Devices
import androidx.compose.material.icons.filled.Lock
import androidx.compose.material.icons.filled.Palette
import androidx.compose.material.icons.filled.Person
import androidx.compose.material.icons.filled.PhoneAndroid
import androidx.compose.material.icons.filled.Schedule
import androidx.compose.material.icons.filled.Search
import androidx.compose.material.icons.filled.SystemUpdate
import androidx.compose.material.icons.filled.Wifi
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.w10m.core.theme.W10mTheme
import com.w10m.core.theme.W10mThemeClient
import com.w10m.core.theme.W10mThemeState
import com.w10m.settings.data.W10mThemeProvider
import com.w10m.settings.domain.SettingsCategory
import com.w10m.settings.domain.SettingsCategoryRegistry
import com.w10m.settings.domain.SettingsSubItem

private sealed interface SettingsRoute {
    data object Home : SettingsRoute
    data class CategoryDetail(val category: SettingsCategory) : SettingsRoute
    data object Personalization : SettingsRoute
}

class SettingsMainActivity : ComponentActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        val initialTheme = W10mThemeClient(this).loadThemeState()

        setContent {
            var themeState by remember { mutableStateOf(initialTheme) }
            var route by remember { mutableStateOf<SettingsRoute>(SettingsRoute.Home) }
            var searchQuery by remember { mutableStateOf("") }

            W10mTheme(state = themeState) {
                BackHandler(enabled = route !is SettingsRoute.Home) {
                    route = SettingsRoute.Home
                }

                when (val current = route) {
                    SettingsRoute.Home -> {
                        SettingsHomeScreen(
                            query = searchQuery,
                            onQueryChange = { searchQuery = it },
                            onSelectCategory = { category ->
                                if (category.id == SettingsCategoryRegistry.ROUTE_PERSONALIZATION) {
                                    route = SettingsRoute.Personalization
                                } else {
                                    route = SettingsRoute.CategoryDetail(category)
                                }
                            },
                            onSelectSubItem = { item ->
                                handleSubItemClick(
                                    item = item,
                                    onOpenPersonalization = { route = SettingsRoute.Personalization }
                                )
                            }
                        )
                    }

                    is SettingsRoute.CategoryDetail -> {
                        SettingsCategoryDetailScreen(
                            category = current.category,
                            onBack = { route = SettingsRoute.Home },
                            onSelectSubItem = { item ->
                                handleSubItemClick(
                                    item = item,
                                    onOpenPersonalization = { route = SettingsRoute.Personalization }
                                )
                            }
                        )
                    }

                    SettingsRoute.Personalization -> {
                        PersonalizationScreen(
                            themeState = themeState,
                            onUpdateTheme = { updated ->
                                themeState = updated
                                W10mThemeProvider.saveThemeState(this, updated)
                            },
                            onBack = { route = SettingsRoute.Home }
                        )
                    }
                }
            }
        }
    }

    private fun handleSubItemClick(
        item: SettingsSubItem,
        onOpenPersonalization: () -> Unit
    ) {
        if (item.inAppRoute == SettingsCategoryRegistry.ROUTE_PERSONALIZATION) {
            onOpenPersonalization()
            return
        }
        val action = item.systemAction ?: return
        launchSystemSettingsAction(action)
    }

    private fun launchSystemSettingsAction(action: String) {
        runCatching {
            startActivity(Intent(action))
        }.onFailure {
            runCatching {
                startActivity(Intent(Settings.ACTION_SETTINGS))
            }
        }
    }
}

@Composable
private fun SettingsHomeScreen(
    query: String,
    onQueryChange: (String) -> Unit,
    onSelectCategory: (SettingsCategory) -> Unit,
    onSelectSubItem: (SettingsSubItem) -> Unit
) {
    val colors = MaterialTheme.colorScheme
    val filteredCategories = remember(query) { SettingsCategoryRegistry.filter(query) }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(colors.background)
            .systemBarsPadding()
    ) {
        // W10M Settings Header
        Text(
            text = "Configurações",
            style = MaterialTheme.typography.displaySmall,
            color = colors.onBackground,
            modifier = Modifier.padding(start = 16.dp, end = 16.dp, top = 20.dp, bottom = 12.dp)
        )

        // Instant Search Bar (0dp corners, 1dp border)
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = 16.dp, vertical = 8.dp)
                .height(44.dp)
                .background(colors.surface)
                .border(1.dp, colors.outline)
                .padding(horizontal = 12.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Icon(
                imageVector = Icons.Filled.Search,
                contentDescription = "Pesquisar",
                tint = colors.onSurfaceVariant,
                modifier = Modifier.size(20.dp)
            )
            Spacer(modifier = Modifier.width(10.dp))
            Box(
                modifier = Modifier.weight(1f),
                contentAlignment = Alignment.CenterStart
            ) {
                if (query.isEmpty()) {
                    Text(
                        text = "Localizar uma configuração",
                        style = MaterialTheme.typography.bodyLarge,
                        color = colors.onSurfaceVariant
                    )
                }
                BasicTextField(
                    value = query,
                    onValueChange = onQueryChange,
                    singleLine = true,
                    textStyle = MaterialTheme.typography.bodyLarge.copy(color = colors.onSurface),
                    cursorBrush = SolidColor(colors.primary),
                    modifier = Modifier.fillMaxWidth()
                )
            }
            if (query.isNotEmpty()) {
                Icon(
                    imageVector = Icons.Filled.Close,
                    contentDescription = "Limpar",
                    tint = colors.onSurfaceVariant,
                    modifier = Modifier
                        .size(20.dp)
                        .clickable { onQueryChange("") }
                )
            }
        }

        Spacer(modifier = Modifier.height(6.dp))
        HorizontalDivider(thickness = 1.dp, color = colors.outline)

        if (filteredCategories.isEmpty()) {
            Box(
                modifier = Modifier
                    .fillMaxSize()
                    .padding(24.dp),
                contentAlignment = Alignment.TopStart
            ) {
                Text(
                    text = "Nenhuma configuração encontrada para \"$query\".",
                    style = MaterialTheme.typography.bodyLarge,
                    color = colors.onSurfaceVariant
                )
            }
        } else {
            LazyColumn(modifier = Modifier.fillMaxSize()) {
                items(filteredCategories, key = { it.id }) { category ->
                    SettingsCategoryRow(
                        category = category,
                        onClick = { onSelectCategory(category) }
                    )
                    if (query.isNotBlank()) {
                        category.items.forEach { subItem ->
                            Row(
                                modifier = Modifier
                                    .fillMaxWidth()
                                    .background(colors.surface)
                                    .clickable { onSelectSubItem(subItem) }
                                    .padding(start = 56.dp, end = 16.dp, top = 10.dp, bottom = 10.dp),
                                verticalAlignment = Alignment.CenterVertically
                            ) {
                                Column(modifier = Modifier.weight(1f)) {
                                    Text(
                                        text = subItem.title,
                                        style = MaterialTheme.typography.bodyLarge,
                                        color = colors.onSurface
                                    )
                                    Text(
                                        text = subItem.subtitle,
                                        style = MaterialTheme.typography.bodyMedium,
                                        color = colors.onSurfaceVariant,
                                        maxLines = 1,
                                        overflow = TextOverflow.Ellipsis
                                    )
                                }
                            }
                            HorizontalDivider(thickness = 1.dp, color = colors.outline)
                        }
                    } else {
                        HorizontalDivider(thickness = 1.dp, color = colors.outline)
                    }
                }
            }
        }
    }
}

@Composable
private fun SettingsCategoryRow(
    category: SettingsCategory,
    onClick: () -> Unit
) {
    val colors = MaterialTheme.colorScheme
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .clickable(onClick = onClick)
            .padding(horizontal = 16.dp, vertical = 14.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Icon(
            imageVector = categoryIcon(category.id),
            contentDescription = category.title,
            tint = colors.primary,
            modifier = Modifier.size(28.dp)
        )
        Spacer(modifier = Modifier.width(16.dp))
        Column(modifier = Modifier.weight(1f)) {
            Text(
                text = category.title,
                style = MaterialTheme.typography.titleLarge,
                color = colors.onBackground,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
            Spacer(modifier = Modifier.height(2.dp))
            Text(
                text = category.subtitle,
                style = MaterialTheme.typography.bodyMedium,
                color = colors.onSurfaceVariant,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
        }
    }
}

@Composable
private fun SettingsCategoryDetailScreen(
    category: SettingsCategory,
    onBack: () -> Unit,
    onSelectSubItem: (SettingsSubItem) -> Unit
) {
    val colors = MaterialTheme.colorScheme
    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(colors.background)
            .systemBarsPadding()
    ) {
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
                text = category.title,
                style = MaterialTheme.typography.headlineMedium,
                color = colors.onBackground,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
        }

        HorizontalDivider(thickness = 1.dp, color = colors.outline)

        LazyColumn(modifier = Modifier.fillMaxSize()) {
            items(category.items, key = { it.title }) { item ->
                Column(
                    modifier = Modifier
                        .fillMaxWidth()
                        .clickable { onSelectSubItem(item) }
                        .padding(horizontal = 16.dp, vertical = 16.dp),
                    verticalArrangement = Arrangement.spacedBy(2.dp)
                ) {
                    Text(
                        text = item.title,
                        style = MaterialTheme.typography.titleLarge,
                        color = colors.onBackground
                    )
                    Text(
                        text = item.subtitle,
                        style = MaterialTheme.typography.bodyMedium,
                        color = colors.onSurfaceVariant
                    )
                }
                HorizontalDivider(thickness = 1.dp, color = colors.outline)
            }
        }
    }
}

private fun categoryIcon(categoryId: String): ImageVector = when (categoryId) {
    "system" -> Icons.Filled.PhoneAndroid
    "devices" -> Icons.Filled.Devices
    "network" -> Icons.Filled.Wifi
    "personalization" -> Icons.Filled.Palette
    "accounts" -> Icons.Filled.Person
    "time_language" -> Icons.Filled.Schedule
    "privacy" -> Icons.Filled.Lock
    "update_security" -> Icons.Filled.SystemUpdate
    else -> Icons.Filled.PhoneAndroid
}
