package com.wp.launcher.ui.home

import androidx.activity.compose.BackHandler
import androidx.compose.foundation.ExperimentalFoundationApi
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.combinedClickable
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
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.grid.GridCells
import androidx.compose.foundation.lazy.grid.LazyVerticalGrid
import androidx.compose.foundation.lazy.grid.items
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.text.BasicTextField
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Search
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.wp.launcher.domain.AppIndexer
import com.wp.launcher.model.AppEntry
import com.wp.launcher.ui.theme.LocalMetroPalette
import kotlinx.coroutines.launch

@OptIn(ExperimentalFoundationApi::class)
@Composable
fun AppListScreen(
    uiState: LauncherUiState,
    onQueryChange: (String) -> Unit,
    onLaunchApp: (AppEntry) -> Unit,
    onPinApp: (AppEntry) -> Unit,
    onOpenAppInfo: (AppEntry) -> Unit,
    onUninstallApp: (AppEntry) -> Unit,
    onBackToStart: () -> Unit,
    modifier: Modifier = Modifier
) {
    val palette = LocalMetroPalette.current
    val listState = rememberLazyListState()
    val scope = rememberCoroutineScope()
    var showJumpOverlay by remember { mutableStateOf(false) }
    var contextApp by remember { mutableStateOf<AppEntry?>(null) }

    BackHandler(enabled = showJumpOverlay) {
        showJumpOverlay = false
    }

    val sectionIndexByHeader = remember(uiState.appSections) {
        val map = mutableMapOf<String, Int>()
        var cursor = 0
        for (section in uiState.appSections) {
            map[section.header] = cursor
            cursor += 1 + section.items.size
        }
        map
    }

    Box(modifier = modifier.fillMaxSize()) {
        Column(
            modifier = Modifier
                .fillMaxSize()
                .padding(horizontal = 16.dp, vertical = 16.dp)
        ) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                verticalAlignment = Alignment.CenterVertically
            ) {
                IconButton(onClick = onBackToStart) {
                    Icon(
                        imageVector = Icons.AutoMirrored.Filled.ArrowBack,
                        contentDescription = "Voltar",
                        tint = palette.onBackground
                    )
                }
                Row(
                    modifier = Modifier
                        .weight(1f)
                        .border(1.5.dp, palette.onBackground.copy(alpha = 0.5f))
                        .padding(horizontal = 12.dp, vertical = 10.dp),
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    Icon(
                        imageVector = Icons.Default.Search,
                        contentDescription = null,
                        tint = palette.secondaryText,
                        modifier = Modifier.size(18.dp)
                    )
                    Spacer(modifier = Modifier.width(8.dp))
                    Box(modifier = Modifier.weight(1f)) {
                        if (uiState.searchQuery.isEmpty()) {
                            Text(
                                text = "buscar aplicativos...",
                                color = palette.secondaryText,
                                fontSize = 15.sp
                            )
                        }
                        BasicTextField(
                            value = uiState.searchQuery,
                            onValueChange = onQueryChange,
                            singleLine = true,
                            textStyle = TextStyle(
                                color = palette.onBackground,
                                fontSize = 15.sp
                            ),
                            cursorBrush = SolidColor(palette.accent),
                            modifier = Modifier.fillMaxWidth()
                        )
                    }
                    if (uiState.searchQuery.isNotEmpty()) {
                        Icon(
                            imageVector = Icons.Default.Close,
                            contentDescription = "Limpar",
                            tint = palette.secondaryText,
                            modifier = Modifier
                                .size(18.dp)
                                .clickable { onQueryChange("") }
                        )
                    }
                }
            }

            Spacer(modifier = Modifier.height(14.dp))

            LazyColumn(
                state = listState,
                modifier = Modifier.fillMaxSize(),
                verticalArrangement = Arrangement.spacedBy(4.dp)
            ) {
                uiState.appSections.forEach { section ->
                    item(key = "header_${section.header}") {
                        Box(
                            modifier = Modifier
                                .padding(top = 10.dp, bottom = 6.dp)
                                .size(38.dp)
                                .background(palette.accent)
                                .clickable { showJumpOverlay = true },
                            contentAlignment = Alignment.Center
                        ) {
                            Text(
                                text = section.header,
                                color = Color.White,
                                fontSize = 20.sp,
                                fontWeight = FontWeight.Light
                            )
                        }
                    }

                    items(section.items, key = { "${it.packageName}/${it.activityName}" }) { app ->
                        Box {
                            Row(
                                modifier = Modifier
                                    .fillMaxWidth()
                                    .combinedClickable(
                                        onClick = { onLaunchApp(app) },
                                        onLongClick = { contextApp = app }
                                    )
                                    .padding(vertical = 10.dp),
                                verticalAlignment = Alignment.CenterVertically
                            ) {
                                Box(
                                    modifier = Modifier
                                        .size(38.dp)
                                        .background(palette.accent.copy(alpha = 0.85f)),
                                    contentAlignment = Alignment.Center
                                ) {
                                    Text(
                                        text = app.label.take(1).uppercase(),
                                        color = Color.White,
                                        fontSize = 16.sp,
                                        fontWeight = FontWeight.Light
                                    )
                                }
                                Spacer(modifier = Modifier.width(14.dp))
                                Text(
                                    text = app.label,
                                    color = palette.onBackground,
                                    fontSize = 19.sp,
                                    fontWeight = FontWeight.Light
                                )
                            }

                            DropdownMenu(
                                expanded = contextApp == app,
                                onDismissRequest = { contextApp = null }
                            ) {
                                DropdownMenuItem(
                                    text = { Text("Fixar na Tela Inicial") },
                                    onClick = {
                                        onPinApp(app)
                                        contextApp = null
                                    }
                                )
                                if (!app.isSystemIntegrated) {
                                    DropdownMenuItem(
                                        text = { Text("Informações do App") },
                                        onClick = {
                                            onOpenAppInfo(app)
                                            contextApp = null
                                        }
                                    )
                                    DropdownMenuItem(
                                        text = { Text("Desinstalar") },
                                        onClick = {
                                            onUninstallApp(app)
                                            contextApp = null
                                        }
                                    )
                                }
                            }
                        }
                    }
                }
            }
        }

        if (showJumpOverlay) {
            Box(
                modifier = Modifier
                    .fillMaxSize()
                    .background(palette.background.copy(alpha = 0.94f))
                    .clickable { showJumpOverlay = false }
                    .padding(24.dp),
                contentAlignment = Alignment.Center
            ) {
                LazyVerticalGrid(
                    columns = GridCells.Fixed(4),
                    horizontalArrangement = Arrangement.spacedBy(12.dp),
                    verticalArrangement = Arrangement.spacedBy(12.dp)
                ) {
                    items(AppIndexer.alphabetKeys) { key ->
                        val targetIndex = sectionIndexByHeader[key]
                        val enabled = targetIndex != null
                        Box(
                            modifier = Modifier
                                .size(64.dp)
                                .background(
                                    if (enabled) palette.accent else palette.cardBackground
                                )
                                .clickable(enabled = enabled) {
                                    showJumpOverlay = false
                                    if (targetIndex != null) {
                                        scope.launch { listState.scrollToItem(targetIndex) }
                                    }
                                },
                            contentAlignment = Alignment.Center
                        ) {
                            Text(
                                text = key,
                                color = if (enabled) Color.White else palette.secondaryText,
                                fontSize = 24.sp,
                                fontWeight = FontWeight.Light
                            )
                        }
                    }
                }
            }
        }
    }
}
