package com.wp.launcher.ui.phone

import android.Manifest
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.activity.result.contract.ActivityResultContracts
import androidx.activity.viewModels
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
import androidx.compose.foundation.layout.safeDrawingPadding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.grid.GridCells
import androidx.compose.foundation.lazy.grid.LazyVerticalGrid
import androidx.compose.foundation.lazy.grid.items
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.pager.HorizontalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.foundation.text.BasicTextField
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.automirrored.filled.Backspace
import androidx.compose.material.icons.filled.Call
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.RectangleShape
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.wp.launcher.domain.AppIndexer
import com.wp.launcher.ui.theme.LocalMetroPalette
import com.wp.launcher.ui.theme.MetroTheme
import kotlinx.coroutines.launch

class PhonePeopleActivity : ComponentActivity() {
    private val viewModel: PhonePeopleViewModel by viewModels()

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        val initialTab = intent.getIntExtra("tab", 0).coerceIn(0, 2)

        setContent {
            val uiState by viewModel.uiState.collectAsState()
            MetroTheme(appearance = uiState.appearance) {
                PhonePeopleScreen(
                    uiState = uiState,
                    initialTab = initialTab,
                    onBack = { finish() },
                    onPermissionsGranted = { viewModel.refresh() },
                    onQueryChange = viewModel::setContactQuery,
                    onAppendDigit = viewModel::appendDialDigit,
                    onBackspace = viewModel::backspaceDial,
                    onCall = viewModel::callNumber
                )
            }
        }
    }

    override fun onResume() {
        super.onResume()
        viewModel.refresh()
    }
}

@Composable
private fun PhonePeopleScreen(
    uiState: PhonePeopleUiState,
    initialTab: Int,
    onBack: () -> Unit,
    onPermissionsGranted: () -> Unit,
    onQueryChange: (String) -> Unit,
    onAppendDigit: (String) -> Unit,
    onBackspace: () -> Unit,
    onCall: (String) -> Unit
) {
    val palette = LocalMetroPalette.current
    val pagerState = rememberPagerState(initialPage = initialTab, pageCount = { 3 })
    val scope = rememberCoroutineScope()
    val tabs = listOf("histórico", "teclado", "contatos")

    val permissionLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.RequestMultiplePermissions()
    ) {
        onPermissionsGranted()
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(palette.background)
            .safeDrawingPadding()
            .padding(horizontal = 16.dp, vertical = 12.dp)
    ) {
        Row(verticalAlignment = Alignment.CenterVertically) {
            IconButton(onClick = onBack) {
                Icon(Icons.AutoMirrored.Filled.ArrowBack, contentDescription = "Voltar", tint = palette.onBackground)
            }
            Text(
                text = "TELEFONE & PESSOAS",
                color = palette.accent,
                fontSize = 13.sp,
                fontWeight = FontWeight.Bold
            )
        }

        Row(
            modifier = Modifier
                .fillMaxWidth()
                .padding(vertical = 8.dp),
            horizontalArrangement = Arrangement.spacedBy(20.dp)
        ) {
            tabs.forEachIndexed { idx, title ->
                val selected = pagerState.currentPage == idx
                Text(
                    text = title,
                    color = if (selected) palette.onBackground else palette.secondaryText,
                    fontSize = 30.sp,
                    fontWeight = FontWeight.Light,
                    modifier = Modifier.clickable {
                        scope.launch { pagerState.animateScrollToPage(idx) }
                    }
                )
            }
        }

        HorizontalPager(
            state = pagerState,
            modifier = Modifier.fillMaxSize()
        ) { page ->
            when (page) {
                0 -> RecentCallsTab(
                    uiState = uiState,
                    onRequestPermission = {
                        permissionLauncher.launch(
                            arrayOf(
                                Manifest.permission.READ_CALL_LOG,
                                Manifest.permission.READ_CONTACTS,
                                Manifest.permission.CALL_PHONE
                            )
                        )
                    },
                    onCall = onCall
                )
                1 -> DialerTab(
                    dialNumber = uiState.dialNumber,
                    onAppendDigit = onAppendDigit,
                    onBackspace = onBackspace,
                    onCall = { onCall(uiState.dialNumber) }
                )
                else -> ContactsTab(
                    uiState = uiState,
                    onQueryChange = onQueryChange,
                    onRequestPermission = {
                        permissionLauncher.launch(
                            arrayOf(
                                Manifest.permission.READ_CONTACTS,
                                Manifest.permission.CALL_PHONE
                            )
                        )
                    },
                    onCall = onCall
                )
            }
        }
    }
}

@Composable
private fun RecentCallsTab(
    uiState: PhonePeopleUiState,
    onRequestPermission: () -> Unit,
    onCall: (String) -> Unit
) {
    val palette = LocalMetroPalette.current
    if (!uiState.hasCallLogPermission) {
        PermissionPromptBox(
            message = "Permita acesso ao registro de chamadas para visualizar seu histórico aqui.",
            onGrant = onRequestPermission
        )
        return
    }
    if (uiState.recentCalls.isEmpty()) {
        Box(modifier = Modifier.fillMaxSize(), contentAlignment = Alignment.Center) {
            Text("Nenhuma chamada recente.", color = palette.secondaryText, fontSize = 18.sp)
        }
        return
    }
    LazyColumn(
        modifier = Modifier.fillMaxSize(),
        verticalArrangement = Arrangement.spacedBy(10.dp)
    ) {
        items(uiState.recentCalls, key = { it.id }) { call ->
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .clickable { onCall(call.number) }
                    .padding(vertical = 8.dp),
                horizontalArrangement = Arrangement.SpaceBetween,
                verticalAlignment = Alignment.CenterVertically
            ) {
                Column(modifier = Modifier.weight(1f)) {
                    Text(call.displayName, color = palette.onBackground, fontSize = 20.sp, fontWeight = FontWeight.Light)
                    Text("${call.typeLabel} · ${call.timeLabel}", color = palette.secondaryText, fontSize = 13.sp)
                }
                Icon(Icons.Default.Call, contentDescription = "Ligar", tint = palette.accent)
            }
        }
    }
}

@Composable
private fun DialerTab(
    dialNumber: String,
    onAppendDigit: (String) -> Unit,
    onBackspace: () -> Unit,
    onCall: () -> Unit
) {
    val palette = LocalMetroPalette.current
    val keys = listOf(
        listOf("1", "2", "3"),
        listOf("4", "5", "6"),
        listOf("7", "8", "9"),
        listOf("*", "0", "#")
    )

    Column(
        modifier = Modifier
            .fillMaxSize()
            .padding(vertical = 12.dp),
        verticalArrangement = Arrangement.SpaceBetween
    ) {
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .padding(vertical = 12.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Text(
                text = dialNumber.ifEmpty { "digite o número" },
                color = if (dialNumber.isEmpty()) palette.secondaryText else palette.onBackground,
                fontSize = 30.sp,
                fontWeight = FontWeight.Light,
                modifier = Modifier.weight(1f)
            )
            if (dialNumber.isNotEmpty()) {
                IconButton(onClick = onBackspace) {
                    Icon(Icons.AutoMirrored.Filled.Backspace, contentDescription = "Apagar", tint = palette.onBackground)
                }
            }
        }

        Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
            keys.forEach { row ->
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.spacedBy(8.dp)
                ) {
                    row.forEach { digit ->
                        Box(
                            modifier = Modifier
                                .weight(1f)
                                .height(64.dp)
                                .background(palette.cardBackground)
                                .clickable { onAppendDigit(digit) },
                            contentAlignment = Alignment.Center
                        ) {
                            Text(
                                text = digit,
                                color = palette.onBackground,
                                fontSize = 26.sp,
                                fontWeight = FontWeight.Light
                            )
                        }
                    }
                }
            }

            Spacer(modifier = Modifier.height(8.dp))
            Button(
                onClick = onCall,
                enabled = dialNumber.isNotBlank(),
                shape = RectangleShape,
                colors = ButtonDefaults.buttonColors(containerColor = palette.accent),
                modifier = Modifier
                    .fillMaxWidth()
                    .height(54.dp)
            ) {
                Icon(Icons.Default.Call, contentDescription = null, tint = Color.White)
                Spacer(modifier = Modifier.width(8.dp))
                Text("ligar", color = Color.White, fontSize = 18.sp)
            }
        }
    }
}

@Composable
private fun ContactsTab(
    uiState: PhonePeopleUiState,
    onQueryChange: (String) -> Unit,
    onRequestPermission: () -> Unit,
    onCall: (String) -> Unit
) {
    val palette = LocalMetroPalette.current
    if (!uiState.hasContactsPermission) {
        PermissionPromptBox(
            message = "Permita acesso aos contatos para exibir e pesquisar sua agenda no estilo Pessoas.",
            onGrant = onRequestPermission
        )
        return
    }

    val listState = rememberLazyListState()
    val scope = rememberCoroutineScope()
    var showJumpOverlay by remember { mutableStateOf(false) }

    val sectionIndexByHeader = remember(uiState.contactSections) {
        val map = mutableMapOf<String, Int>()
        var cursor = 0
        for (section in uiState.contactSections) {
            map[section.header] = cursor
            cursor += 1 + section.items.size
        }
        map
    }

    Box(modifier = Modifier.fillMaxSize()) {
        Column(modifier = Modifier.fillMaxSize()) {
            Box(
                modifier = Modifier
                    .fillMaxWidth()
                    .border(1.5.dp, palette.onBackground.copy(alpha = 0.5f))
                    .padding(horizontal = 12.dp, vertical = 10.dp)
            ) {
                if (uiState.contactQuery.isEmpty()) {
                    Text("buscar contato ou número...", color = palette.secondaryText, fontSize = 15.sp)
                }
                BasicTextField(
                    value = uiState.contactQuery,
                    onValueChange = onQueryChange,
                    singleLine = true,
                    textStyle = TextStyle(color = palette.onBackground, fontSize = 15.sp),
                    cursorBrush = SolidColor(palette.accent),
                    modifier = Modifier.fillMaxWidth()
                )
            }

            Spacer(modifier = Modifier.height(12.dp))

            LazyColumn(
                state = listState,
                modifier = Modifier.fillMaxSize(),
                verticalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                uiState.contactSections.forEach { section ->
                    item(key = "contact_header_${section.header}") {
                        Box(
                            modifier = Modifier
                                .padding(top = 8.dp, bottom = 4.dp)
                                .size(34.dp)
                                .background(palette.accent)
                                .clickable { showJumpOverlay = true },
                            contentAlignment = Alignment.Center
                        ) {
                            Text(
                                text = section.header,
                                color = Color.White,
                                fontSize = 18.sp,
                                fontWeight = FontWeight.Light
                            )
                        }
                    }

                    items(section.items, key = { "${it.id}_${it.phoneNumber}" }) { contact ->
                        Row(
                            modifier = Modifier
                                .fillMaxWidth()
                                .clickable { onCall(contact.phoneNumber) }
                                .padding(vertical = 8.dp),
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            Box(
                                modifier = Modifier
                                    .size(42.dp)
                                    .background(palette.accent.copy(alpha = 0.85f)),
                                contentAlignment = Alignment.Center
                            ) {
                                Text(
                                    text = contact.name.take(1).uppercase(),
                                    color = Color.White,
                                    fontSize = 18.sp,
                                    fontWeight = FontWeight.Light
                                )
                            }
                            Spacer(modifier = Modifier.width(12.dp))
                            Column {
                                Text(contact.name, color = palette.onBackground, fontSize = 19.sp, fontWeight = FontWeight.Light)
                                Text(contact.phoneNumber, color = palette.secondaryText, fontSize = 13.sp)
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
                    .padding(16.dp),
                contentAlignment = Alignment.Center
            ) {
                LazyVerticalGrid(
                    columns = GridCells.Fixed(4),
                    horizontalArrangement = Arrangement.spacedBy(10.dp),
                    verticalArrangement = Arrangement.spacedBy(10.dp)
                ) {
                    items(AppIndexer.alphabetKeys) { key ->
                        val targetIndex = sectionIndexByHeader[key]
                        val enabled = targetIndex != null
                        Box(
                            modifier = Modifier
                                .size(58.dp)
                                .background(if (enabled) palette.accent else palette.cardBackground)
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
                                fontSize = 22.sp,
                                fontWeight = FontWeight.Light
                            )
                        }
                    }
                }
            }
        }
    }
}

@Composable
private fun PermissionPromptBox(message: String, onGrant: () -> Unit) {
    val palette = LocalMetroPalette.current
    Column(
        modifier = Modifier
            .fillMaxSize()
            .padding(16.dp),
        verticalArrangement = Arrangement.Center
    ) {
        Text(message, color = palette.onBackground, fontSize = 17.sp, fontWeight = FontWeight.Light)
        Spacer(modifier = Modifier.height(16.dp))
        Button(
            onClick = onGrant,
            colors = ButtonDefaults.buttonColors(containerColor = palette.accent)
        ) {
            Text("conceder permissão", color = Color.White)
        }
    }
}
