package com.w10m.messages.ui

import android.Manifest
import android.app.role.RoleManager
import android.content.ContentValues
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.database.ContentObserver
import android.os.Build
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.provider.Telephony
import android.telephony.SmsManager
import androidx.activity.ComponentActivity
import androidx.activity.compose.BackHandler
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.compose.setContent
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.imePadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.systemBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.text.BasicTextField
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.automirrored.filled.Send
import androidx.compose.material.icons.filled.Add
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.Sms
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.core.content.ContextCompat
import com.w10m.core.theme.W10mTheme
import com.w10m.core.theme.W10mThemeClient
import com.w10m.core.theme.W10mThemeState
import com.w10m.core.ui.W10mCommandAction
import com.w10m.core.ui.W10mCommandBar
import com.w10m.messages.domain.SmsMessageItem
import com.w10m.messages.domain.SmsSendPlan
import com.w10m.messages.domain.SmsThreadGrouper
import com.w10m.messages.domain.SmsThreadSummary
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

class MessagesActivity : ComponentActivity() {

    private val externalRecipient = mutableStateOf<String?>(null)
    private val externalDraftBody = mutableStateOf("")

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        handleIncomingIntent(intent)

        setContent {
            val scope = rememberCoroutineScope()
            var themeState by remember { mutableStateOf(W10mThemeState()) }
            var hasSmsRole by remember { mutableStateOf(checkSmsRole(this)) }
            var hasReadPermission by remember { mutableStateOf(checkReadSmsPermission(this)) }
            var allMessages by remember { mutableStateOf<List<SmsMessageItem>>(emptyList()) }
            var activeThreadNormalized by remember { mutableStateOf<String?>(null) }
            var activeThreadDisplay by remember { mutableStateOf("") }
            var draftText by remember { mutableStateOf("") }
            var statusNotice by remember { mutableStateOf<String?>(null) }
            var rolePromptEmphasized by remember { mutableStateOf(false) }
            var showNewMessageBar by remember { mutableStateOf(false) }
            var newRecipientInput by remember { mutableStateOf("") }
            var isSending by remember { mutableStateOf(false) }

            suspend fun refreshMessages() {
                hasSmsRole = checkSmsRole(this@MessagesActivity)
                hasReadPermission = checkReadSmsPermission(this@MessagesActivity)
                if (hasSmsRole || hasReadPermission) {
                    allMessages = withContext(Dispatchers.IO) {
                        queryAllSmsMessages(this@MessagesActivity)
                    }
                } else {
                    allMessages = emptyList()
                }
            }

            val roleLauncher = rememberLauncherForActivityResult(
                contract = ActivityResultContracts.StartActivityForResult()
            ) {
                hasSmsRole = checkSmsRole(this@MessagesActivity)
                if (hasSmsRole) {
                    rolePromptEmphasized = false
                    statusNotice = null
                }
                scope.launch { refreshMessages() }
            }

            val permissionLauncher = rememberLauncherForActivityResult(
                contract = ActivityResultContracts.RequestMultiplePermissions()
            ) {
                hasReadPermission = checkReadSmsPermission(this@MessagesActivity)
                scope.launch { refreshMessages() }
            }

            fun requestSmsRole() {
                val roleIntent = buildRequestSmsRoleIntent(this@MessagesActivity)
                if (roleIntent != null) {
                    roleLauncher.launch(roleIntent)
                } else {
                    statusNotice = "Solicitação de app de SMS padrão indisponível neste dispositivo."
                }
            }

            LaunchedEffect(Unit) {
                themeState = withContext(Dispatchers.IO) {
                    W10mThemeClient(this@MessagesActivity).loadThemeState()
                }
                refreshMessages()
            }

            val incomingRecipient = externalRecipient.value
            val incomingBody = externalDraftBody.value
            LaunchedEffect(incomingRecipient, incomingBody) {
                if (!incomingRecipient.isNullOrBlank()) {
                    val normalized = SmsThreadGrouper.normalizeAddress(incomingRecipient)
                    if (normalized.isNotEmpty()) {
                        activeThreadNormalized = normalized
                        activeThreadDisplay = incomingRecipient.trim()
                    }
                    if (incomingBody.isNotBlank()) {
                        draftText = incomingBody
                    }
                    externalRecipient.value = null
                    externalDraftBody.value = ""
                }
            }

            DisposableEffect(hasSmsRole, hasReadPermission) {
                if (!hasSmsRole && !hasReadPermission) {
                    onDispose { }
                } else {
                    val observer = object : ContentObserver(Handler(Looper.getMainLooper())) {
                        override fun onChange(selfChange: Boolean) {
                            scope.launch { refreshMessages() }
                        }
                    }
                    val registered = runCatching {
                        contentResolver.registerContentObserver(
                            Telephony.Sms.CONTENT_URI,
                            true,
                            observer
                        )
                        true
                    }.getOrDefault(false)

                    onDispose {
                        if (registered) {
                            runCatching { contentResolver.unregisterContentObserver(observer) }
                        }
                    }
                }
            }

            val threads = remember(allMessages) {
                SmsThreadGrouper.groupAndSort(allMessages)
            }

            val activeNormalized = activeThreadNormalized
            val activeMessages = remember(allMessages, activeNormalized) {
                if (activeNormalized == null) {
                    emptyList()
                } else {
                    allMessages
                        .filter { SmsThreadGrouper.normalizeAddress(it.address) == activeNormalized }
                        .sortedWith(compareBy<SmsMessageItem> { it.timestampMs }.thenBy { it.id })
                }
            }

            BackHandler(enabled = activeNormalized != null || showNewMessageBar) {
                when {
                    activeNormalized != null -> {
                        activeThreadNormalized = null
                        activeThreadDisplay = ""
                        statusNotice = null
                        rolePromptEmphasized = false
                    }
                    showNewMessageBar -> {
                        showNewMessageBar = false
                        newRecipientInput = ""
                    }
                }
            }

            W10mTheme(state = themeState) {
                Box(
                    modifier = Modifier
                        .fillMaxSize()
                        .background(MaterialTheme.colorScheme.background)
                        .systemBarsPadding()
                        .imePadding()
                ) {
                    if (activeNormalized == null) {
                        ThreadListScreen(
                            threads = threads,
                            hasSmsRole = hasSmsRole,
                            hasReadPermission = hasReadPermission,
                            showNewMessageBar = showNewMessageBar,
                            newRecipientInput = newRecipientInput,
                            statusNotice = statusNotice,
                            onNewRecipientChange = { newRecipientInput = it },
                            onStartNewThread = { rawAddress ->
                                val trimmed = rawAddress.trim()
                                val normalized = SmsThreadGrouper.normalizeAddress(trimmed)
                                if (normalized.isNotEmpty()) {
                                    activeThreadNormalized = normalized
                                    activeThreadDisplay = trimmed
                                    showNewMessageBar = false
                                    newRecipientInput = ""
                                    statusNotice = null
                                } else {
                                    statusNotice = "Informe um número de telefone válido."
                                }
                            },
                            onCloseNewMessageBar = {
                                showNewMessageBar = false
                                newRecipientInput = ""
                            },
                            onOpenThread = { summary ->
                                activeThreadNormalized = summary.normalizedAddress
                                activeThreadDisplay = summary.displayAddress
                                statusNotice = null
                                rolePromptEmphasized = false
                            },
                            onRequestSmsRole = { requestSmsRole() },
                            onRequestReadPermission = {
                                permissionLauncher.launch(
                                    arrayOf(
                                        Manifest.permission.READ_SMS,
                                        Manifest.permission.SEND_SMS
                                    )
                                )
                            },
                            onToggleNewComposer = {
                                showNewMessageBar = !showNewMessageBar
                                statusNotice = null
                            },
                            onRefresh = {
                                scope.launch { refreshMessages() }
                            }
                        )
                    } else {
                        val recipientForSend = activeThreadDisplay.ifBlank { activeNormalized }
                        ConversationScreen(
                            recipientDisplay = recipientForSend,
                            messages = activeMessages,
                            draftText = draftText,
                            hasSmsRole = hasSmsRole,
                            rolePromptEmphasized = rolePromptEmphasized,
                            statusNotice = statusNotice,
                            isSending = isSending,
                            onBack = {
                                activeThreadNormalized = null
                                activeThreadDisplay = ""
                                statusNotice = null
                                rolePromptEmphasized = false
                            },
                            onDraftChange = {
                                draftText = it
                                if (statusNotice != null) statusNotice = null
                            },
                            onRequestSmsRole = { requestSmsRole() },
                            onSend = {
                                if (isSending) return@ConversationScreen
                                val currentHasRole = checkSmsRole(this@MessagesActivity)
                                hasSmsRole = currentHasRole
                                when (val plan = SmsThreadGrouper.planSend(draftText, currentHasRole)) {
                                    SmsSendPlan.RequestDefaultRole -> {
                                        rolePromptEmphasized = true
                                        statusNotice = "Defina Mensagens como app de SMS padrão para enviar."
                                        requestSmsRole()
                                    }
                                    SmsSendPlan.InvalidEmpty -> {
                                        statusNotice = "Digite uma mensagem antes de enviar."
                                    }
                                    is SmsSendPlan.Single, is SmsSendPlan.Multipart -> {
                                        isSending = true
                                        statusNotice = null
                                        scope.launch {
                                            val result = withContext(Dispatchers.IO) {
                                                dispatchPlannedSms(
                                                    context = this@MessagesActivity,
                                                    recipient = recipientForSend,
                                                    plan = plan
                                                )
                                            }
                                            isSending = false
                                            result.fold(
                                                onSuccess = {
                                                    draftText = ""
                                                    refreshMessages()
                                                },
                                                onFailure = { error ->
                                                    if (error is SecurityException) {
                                                        rolePromptEmphasized = true
                                                        statusNotice = "Permissão de SMS padrão necessária para enviar."
                                                    } else {
                                                        statusNotice = "Não foi possível enviar o SMS: ${error.message ?: "erro desconhecido"}"
                                                    }
                                                }
                                            )
                                        }
                                    }
                                }
                            }
                        )
                    }
                }
            }
        }
    }

    override fun onNewIntent(intent: Intent) {
        super.onNewIntent(intent)
        setIntent(intent)
        handleIncomingIntent(intent)
    }

    private fun handleIncomingIntent(intent: Intent?) {
        if (intent == null) return
        val action = intent.action
        if (action != Intent.ACTION_SENDTO && action != Intent.ACTION_SEND && action != Intent.ACTION_VIEW) {
            return
        }

        val recipient = SmsThreadGrouper.extractRecipientFromSchemeSpecificPart(
            intent.data?.schemeSpecificPart
        )
        if (recipient.isNotEmpty()) {
            externalRecipient.value = recipient
        }

        val body = intent.getStringExtra("sms_body")
            ?: intent.getStringExtra(Intent.EXTRA_TEXT)
            ?: ""
        if (body.isNotBlank()) {
            externalDraftBody.value = body
        }
    }
}

@Composable
private fun ThreadListScreen(
    threads: List<SmsThreadSummary>,
    hasSmsRole: Boolean,
    hasReadPermission: Boolean,
    showNewMessageBar: Boolean,
    newRecipientInput: String,
    statusNotice: String?,
    onNewRecipientChange: (String) -> Unit,
    onStartNewThread: (String) -> Unit,
    onCloseNewMessageBar: () -> Unit,
    onOpenThread: (SmsThreadSummary) -> Unit,
    onRequestSmsRole: () -> Unit,
    onRequestReadPermission: () -> Unit,
    onToggleNewComposer: () -> Unit,
    onRefresh: () -> Unit
) {
    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(MaterialTheme.colorScheme.background)
    ) {
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = 16.dp, vertical = 12.dp)
        ) {
            Text(
                text = "mensagens",
                style = MaterialTheme.typography.headlineMedium,
                color = MaterialTheme.colorScheme.onBackground
            )
            Text(
                text = "SMS · Windows 10 Mobile",
                style = MaterialTheme.typography.labelSmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant
            )
        }

        if (!hasSmsRole) {
            DefaultSmsRoleBanner(
                emphasized = false,
                onRequestSmsRole = onRequestSmsRole
            )
        } else if (!hasReadPermission) {
            PermissionBanner(onRequestPermission = onRequestReadPermission)
        }

        if (showNewMessageBar) {
            NewConversationBar(
                recipient = newRecipientInput,
                onRecipientChange = onNewRecipientChange,
                onOpen = { onStartNewThread(newRecipientInput) },
                onClose = onCloseNewMessageBar
            )
        }

        if (!statusNotice.isNullOrBlank()) {
            StatusNoticeStrip(message = statusNotice)
        }

        HorizontalDivider(thickness = 1.dp, color = MaterialTheme.colorScheme.outline)

        Box(
            modifier = Modifier
                .weight(1f)
                .fillMaxWidth()
        ) {
            if (threads.isEmpty()) {
                Column(
                    modifier = Modifier
                        .fillMaxSize()
                        .padding(24.dp),
                    verticalArrangement = Arrangement.Center,
                    horizontalAlignment = Alignment.Start
                ) {
                    Text(
                        text = if (hasSmsRole || hasReadPermission) {
                            "Nenhuma conversa SMS ainda."
                        } else {
                            "Conceda acesso ou defina como app padrão de SMS."
                        },
                        style = MaterialTheme.typography.titleMedium,
                        color = MaterialTheme.colorScheme.onBackground
                    )
                    Spacer(modifier = Modifier.height(6.dp))
                    Text(
                        text = "Toque em + na barra inferior para iniciar um novo SMS.",
                        style = MaterialTheme.typography.bodyMedium,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
            } else {
                LazyColumn(
                    modifier = Modifier.fillMaxSize(),
                    contentPadding = PaddingValues(vertical = 4.dp)
                ) {
                    items(threads, key = { it.normalizedAddress }) { thread ->
                        ThreadRow(
                            thread = thread,
                            onClick = { onOpenThread(thread) }
                        )
                        HorizontalDivider(
                            thickness = 1.dp,
                            color = MaterialTheme.colorScheme.outline
                        )
                    }
                }
            }
        }

        W10mCommandBar(
            actions = listOf(
                W10mCommandAction(
                    label = "Nova",
                    icon = Icons.Filled.Add,
                    onClick = onToggleNewComposer
                ),
                W10mCommandAction(
                    label = "Atualizar",
                    icon = Icons.Filled.Refresh,
                    onClick = onRefresh
                )
            ),
            overflowActions = listOf(
                W10mCommandAction(
                    label = "App de SMS padrão",
                    icon = Icons.Filled.Sms,
                    onClick = onRequestSmsRole
                )
            )
        )
    }
}

@Composable
private fun ThreadRow(
    thread: SmsThreadSummary,
    onClick: () -> Unit
) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .clickable(onClick = onClick)
            .padding(horizontal = 16.dp, vertical = 14.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Box(
            modifier = Modifier
                .size(40.dp)
                .background(MaterialTheme.colorScheme.surface)
                .border(1.dp, MaterialTheme.colorScheme.outline),
            contentAlignment = Alignment.Center
        ) {
            Text(
                text = thread.displayAddress.takeLast(2).ifEmpty { "#" },
                style = MaterialTheme.typography.labelMedium,
                color = MaterialTheme.colorScheme.primary
            )
        }

        Spacer(modifier = Modifier.width(12.dp))

        Column(modifier = Modifier.weight(1f)) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.SpaceBetween,
                verticalAlignment = Alignment.CenterVertically
            ) {
                Text(
                    text = thread.displayAddress.ifBlank { "Desconhecido" },
                    style = MaterialTheme.typography.titleMedium,
                    color = MaterialTheme.colorScheme.onBackground,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis,
                    modifier = Modifier.weight(1f)
                )
                Spacer(modifier = Modifier.width(8.dp))
                Text(
                    text = formatTimestamp(thread.lastTimestampMs),
                    style = MaterialTheme.typography.labelSmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }
            Spacer(modifier = Modifier.height(4.dp))
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.SpaceBetween,
                verticalAlignment = Alignment.CenterVertically
            ) {
                Text(
                    text = thread.lastBody,
                    style = MaterialTheme.typography.bodyMedium,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis,
                    modifier = Modifier.weight(1f)
                )
                Spacer(modifier = Modifier.width(8.dp))
                Text(
                    text = thread.messageCount.toString(),
                    style = MaterialTheme.typography.labelSmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }
        }
    }
}

@Composable
private fun NewConversationBar(
    recipient: String,
    onRecipientChange: (String) -> Unit,
    onOpen: () -> Unit,
    onClose: () -> Unit
) {
    Column(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .border(1.dp, MaterialTheme.colorScheme.outline)
            .padding(12.dp)
    ) {
        Row(
            modifier = Modifier.fillMaxWidth(),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.SpaceBetween
        ) {
            Text(
                text = "Nova mensagem SMS",
                style = MaterialTheme.typography.labelMedium,
                color = MaterialTheme.colorScheme.onSurface
            )
            Icon(
                imageVector = Icons.Filled.Close,
                contentDescription = "Fechar",
                tint = MaterialTheme.colorScheme.onSurfaceVariant,
                modifier = Modifier
                    .size(20.dp)
                    .clickable(onClick = onClose)
            )
        }
        Spacer(modifier = Modifier.height(8.dp))
        Row(
            modifier = Modifier.fillMaxWidth(),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Box(
                modifier = Modifier
                    .weight(1f)
                    .background(MaterialTheme.colorScheme.background)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .padding(horizontal = 10.dp, vertical = 10.dp)
            ) {
                if (recipient.isEmpty()) {
                    Text(
                        text = "Número (ex: +5511999991234)",
                        style = MaterialTheme.typography.bodyMedium,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
                BasicTextField(
                    value = recipient,
                    onValueChange = onRecipientChange,
                    singleLine = true,
                    textStyle = MaterialTheme.typography.bodyLarge.copy(
                        color = MaterialTheme.colorScheme.onBackground
                    ),
                    cursorBrush = SolidColor(MaterialTheme.colorScheme.primary),
                    modifier = Modifier.fillMaxWidth()
                )
            }
            Spacer(modifier = Modifier.width(8.dp))
            Box(
                modifier = Modifier
                    .background(MaterialTheme.colorScheme.primary)
                    .clickable(onClick = onOpen)
                    .padding(horizontal = 16.dp, vertical = 10.dp),
                contentAlignment = Alignment.Center
            ) {
                Text(
                    text = "Abrir",
                    style = MaterialTheme.typography.labelMedium,
                    color = Color.White
                )
            }
        }
    }
}

@Composable
private fun ConversationScreen(
    recipientDisplay: String,
    messages: List<SmsMessageItem>,
    draftText: String,
    hasSmsRole: Boolean,
    rolePromptEmphasized: Boolean,
    statusNotice: String?,
    isSending: Boolean,
    onBack: () -> Unit,
    onDraftChange: (String) -> Unit,
    onRequestSmsRole: () -> Unit,
    onSend: () -> Unit
) {
    val listState = rememberLazyListState()
    LaunchedEffect(messages.size) {
        if (messages.isNotEmpty()) {
            listState.scrollToItem(messages.lastIndex)
        }
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(MaterialTheme.colorScheme.background)
    ) {
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .background(MaterialTheme.colorScheme.background)
                .padding(horizontal = 12.dp, vertical = 12.dp),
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
                    tint = MaterialTheme.colorScheme.onBackground
                )
            }
            Spacer(modifier = Modifier.width(8.dp))
            Column(modifier = Modifier.weight(1f)) {
                Text(
                    text = recipientDisplay,
                    style = MaterialTheme.typography.titleLarge,
                    color = MaterialTheme.colorScheme.onBackground,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis
                )
                Text(
                    text = "${messages.size} mensagens · SMS",
                    style = MaterialTheme.typography.labelSmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }
        }

        HorizontalDivider(thickness = 1.dp, color = MaterialTheme.colorScheme.outline)

        if (!hasSmsRole) {
            DefaultSmsRoleBanner(
                emphasized = rolePromptEmphasized,
                onRequestSmsRole = onRequestSmsRole
            )
        }

        if (!statusNotice.isNullOrBlank()) {
            StatusNoticeStrip(message = statusNotice)
        }

        LazyColumn(
            state = listState,
            modifier = Modifier
                .weight(1f)
                .fillMaxWidth(),
            contentPadding = PaddingValues(horizontal = 14.dp, vertical = 12.dp),
            verticalArrangement = Arrangement.spacedBy(10.dp)
        ) {
            items(messages, key = { "${it.id}_${it.timestampMs}" }) { message ->
                SmsBubbleRow(message = message)
            }
        }

        HorizontalDivider(thickness = 1.dp, color = MaterialTheme.colorScheme.outline)

        val trimmedLength = draftText.trim().length
        if (trimmedLength > SmsThreadGrouper.SINGLE_SMS_LIMIT) {
            val estimatedParts = ((trimmedLength - 1) / 153) + 1
            Text(
                text = "$trimmedLength caracteres · envio multipart ($estimatedParts partes SMS)",
                style = MaterialTheme.typography.labelSmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                modifier = Modifier
                    .fillMaxWidth()
                    .background(MaterialTheme.colorScheme.surface)
                    .padding(horizontal = 14.dp, vertical = 4.dp)
            )
        }

        Row(
            modifier = Modifier
                .fillMaxWidth()
                .background(MaterialTheme.colorScheme.surface)
                .padding(horizontal = 12.dp, vertical = 10.dp),
            verticalAlignment = Alignment.Bottom
        ) {
            Box(
                modifier = Modifier
                    .weight(1f)
                    .background(MaterialTheme.colorScheme.background)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .padding(horizontal = 12.dp, vertical = 10.dp)
            ) {
                if (draftText.isEmpty()) {
                    Text(
                        text = "Escrever mensagem SMS...",
                        style = MaterialTheme.typography.bodyLarge,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
                BasicTextField(
                    value = draftText,
                    onValueChange = onDraftChange,
                    textStyle = MaterialTheme.typography.bodyLarge.copy(
                        color = MaterialTheme.colorScheme.onBackground
                    ),
                    cursorBrush = SolidColor(MaterialTheme.colorScheme.primary),
                    modifier = Modifier.fillMaxWidth()
                )
            }

            Spacer(modifier = Modifier.width(8.dp))

            Box(
                modifier = Modifier
                    .size(44.dp)
                    .background(
                        if (isSending) MaterialTheme.colorScheme.outline
                        else MaterialTheme.colorScheme.primary
                    )
                    .clickable(enabled = !isSending, onClick = onSend),
                contentAlignment = Alignment.Center
            ) {
                Icon(
                    imageVector = Icons.AutoMirrored.Filled.Send,
                    contentDescription = "Enviar SMS",
                    tint = Color.White,
                    modifier = Modifier.size(20.dp)
                )
            }
        }
    }
}

@Composable
private fun SmsBubbleRow(message: SmsMessageItem) {
    Row(
        modifier = Modifier.fillMaxWidth(),
        horizontalArrangement = if (message.isIncoming) Arrangement.Start else Arrangement.End
    ) {
        val bubbleModifier = if (message.isIncoming) {
            Modifier
                .widthIn(max = 280.dp)
                .background(MaterialTheme.colorScheme.surface)
                .border(1.dp, MaterialTheme.colorScheme.outline)
                .padding(horizontal = 12.dp, vertical = 8.dp)
        } else {
            Modifier
                .widthIn(max = 280.dp)
                .background(MaterialTheme.colorScheme.primary)
                .padding(horizontal = 12.dp, vertical = 8.dp)
        }

        Column(modifier = bubbleModifier) {
            Text(
                text = message.body,
                style = MaterialTheme.typography.bodyLarge,
                color = if (message.isIncoming) {
                    MaterialTheme.colorScheme.onSurface
                } else {
                    MaterialTheme.colorScheme.onPrimary
                }
            )
            Spacer(modifier = Modifier.height(4.dp))
            Text(
                text = formatTimestamp(message.timestampMs),
                fontSize = 11.sp,
                fontWeight = FontWeight.Normal,
                color = if (message.isIncoming) {
                    MaterialTheme.colorScheme.onSurfaceVariant
                } else {
                    MaterialTheme.colorScheme.onPrimary.copy(alpha = 0.8f)
                }
            )
        }
    }
}

@Composable
private fun DefaultSmsRoleBanner(
    emphasized: Boolean,
    onRequestSmsRole: () -> Unit
) {
    val borderColor = if (emphasized) {
        MaterialTheme.colorScheme.primary
    } else {
        MaterialTheme.colorScheme.outline
    }

    Row(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .border(1.dp, borderColor)
            .padding(horizontal = 14.dp, vertical = 10.dp),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.SpaceBetween
    ) {
        Column(modifier = Modifier.weight(1f)) {
            Text(
                text = "App de SMS padrão não ativo",
                style = MaterialTheme.typography.labelMedium,
                color = MaterialTheme.colorScheme.onSurface
            )
            Spacer(modifier = Modifier.height(2.dp))
            Text(
                text = "Defina Mensagens como padrão para enviar e receber SMS.",
                style = MaterialTheme.typography.bodyMedium,
                color = MaterialTheme.colorScheme.onSurfaceVariant
            )
        }
        Spacer(modifier = Modifier.width(10.dp))
        Box(
            modifier = Modifier
                .background(MaterialTheme.colorScheme.primary)
                .clickable(onClick = onRequestSmsRole)
                .padding(horizontal = 12.dp, vertical = 8.dp)
        ) {
            Text(
                text = "Definir",
                style = MaterialTheme.typography.labelMedium,
                color = Color.White
            )
        }
    }
}

@Composable
private fun PermissionBanner(onRequestPermission: () -> Unit) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .border(1.dp, MaterialTheme.colorScheme.outline)
            .padding(horizontal = 14.dp, vertical = 10.dp),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.SpaceBetween
    ) {
        Text(
            text = "Permissão de leitura de SMS necessária para listar conversas.",
            style = MaterialTheme.typography.bodyMedium,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
            modifier = Modifier.weight(1f)
        )
        Spacer(modifier = Modifier.width(10.dp))
        Box(
            modifier = Modifier
                .background(MaterialTheme.colorScheme.primary)
                .clickable(onClick = onRequestPermission)
                .padding(horizontal = 12.dp, vertical = 8.dp)
        ) {
            Text(
                text = "Permitir",
                style = MaterialTheme.typography.labelMedium,
                color = Color.White
            )
        }
    }
}

@Composable
private fun StatusNoticeStrip(message: String) {
    Box(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .border(1.dp, MaterialTheme.colorScheme.primary)
            .padding(horizontal = 14.dp, vertical = 8.dp)
    ) {
        Text(
            text = message,
            style = MaterialTheme.typography.bodyMedium,
            color = MaterialTheme.colorScheme.onSurface
        )
    }
}

private fun checkSmsRole(context: Context): Boolean {
    return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
        val roleManager = context.getSystemService(RoleManager::class.java)
        roleManager?.isRoleHeld(RoleManager.ROLE_SMS) == true
    } else {
        Telephony.Sms.getDefaultSmsPackage(context) == context.packageName
    }
}

private fun checkReadSmsPermission(context: Context): Boolean {
    return ContextCompat.checkSelfPermission(
        context,
        Manifest.permission.READ_SMS
    ) == PackageManager.PERMISSION_GRANTED
}

private fun buildRequestSmsRoleIntent(context: Context): Intent? {
    return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
        val roleManager = context.getSystemService(RoleManager::class.java)
        if (roleManager != null && roleManager.isRoleAvailable(RoleManager.ROLE_SMS)) {
            roleManager.createRequestRoleIntent(RoleManager.ROLE_SMS)
        } else {
            null
        }
    } else {
        Intent(Telephony.Sms.Intents.ACTION_CHANGE_DEFAULT).apply {
            putExtra(Telephony.Sms.Intents.EXTRA_PACKAGE_NAME, context.packageName)
        }
    }
}

private fun queryAllSmsMessages(context: Context): List<SmsMessageItem> {
    return runCatching {
        val projection = arrayOf(
            Telephony.Sms._ID,
            Telephony.Sms.ADDRESS,
            Telephony.Sms.BODY,
            Telephony.Sms.DATE,
            Telephony.Sms.TYPE
        )
        val result = mutableListOf<SmsMessageItem>()
        context.contentResolver.query(
            Telephony.Sms.CONTENT_URI,
            projection,
            null,
            null,
            "${Telephony.Sms.DATE} DESC"
        )?.use { cursor ->
            val idIdx = cursor.getColumnIndex(Telephony.Sms._ID)
            val addressIdx = cursor.getColumnIndex(Telephony.Sms.ADDRESS)
            val bodyIdx = cursor.getColumnIndex(Telephony.Sms.BODY)
            val dateIdx = cursor.getColumnIndex(Telephony.Sms.DATE)
            val typeIdx = cursor.getColumnIndex(Telephony.Sms.TYPE)

            while (cursor.moveToNext()) {
                val id = if (idIdx >= 0) cursor.getLong(idIdx) else 0L
                val address = if (addressIdx >= 0) cursor.getString(addressIdx).orEmpty() else ""
                val body = if (bodyIdx >= 0) cursor.getString(bodyIdx).orEmpty() else ""
                val timestamp = if (dateIdx >= 0) cursor.getLong(dateIdx) else 0L
                val type = if (typeIdx >= 0) cursor.getInt(typeIdx) else Telephony.Sms.MESSAGE_TYPE_INBOX
                result.add(
                    SmsMessageItem(
                        id = id,
                        address = address,
                        body = body,
                        timestampMs = timestamp,
                        isIncoming = type == Telephony.Sms.MESSAGE_TYPE_INBOX
                    )
                )
            }
        }
        result
    }.getOrElse { emptyList() }
}

private fun dispatchPlannedSms(
    context: Context,
    recipient: String,
    plan: SmsSendPlan
): Result<Unit> {
    return runCatching {
        val smsManager = resolveSmsManager(context)
            ?: error("SmsManager indisponível")

        val sentBody = when (plan) {
            is SmsSendPlan.Single -> {
                val parts = smsManager.divideMessage(plan.body)
                if (parts.size > 1) {
                    smsManager.sendMultipartTextMessage(recipient, null, parts, null, null)
                } else {
                    smsManager.sendTextMessage(recipient, null, plan.body, null, null)
                }
                plan.body
            }
            is SmsSendPlan.Multipart -> {
                val parts = smsManager.divideMessage(plan.body)
                smsManager.sendMultipartTextMessage(recipient, null, parts, null, null)
                plan.body
            }
            SmsSendPlan.RequestDefaultRole -> throw SecurityException("ROLE_SMS required")
            SmsSendPlan.InvalidEmpty -> throw IllegalArgumentException("Empty SMS body")
        }

        val values = ContentValues().apply {
            put(Telephony.Sms.ADDRESS, recipient)
            put(Telephony.Sms.BODY, sentBody)
            put(Telephony.Sms.DATE, System.currentTimeMillis())
            put(Telephony.Sms.READ, 1)
            put(Telephony.Sms.TYPE, Telephony.Sms.MESSAGE_TYPE_SENT)
        }
        context.contentResolver.insert(Telephony.Sms.Sent.CONTENT_URI, values)
        context.contentResolver.notifyChange(Telephony.Sms.CONTENT_URI, null)
    }
}

@Suppress("DEPRECATION")
private fun resolveSmsManager(context: Context): SmsManager? {
    return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
        context.getSystemService(SmsManager::class.java)
    } else {
        SmsManager.getDefault()
    }
}

private fun formatTimestamp(timestampMs: Long): String {
    if (timestampMs <= 0L) return ""
    val formatter = SimpleDateFormat("dd/MM HH:mm", Locale.getDefault())
    return formatter.format(Date(timestampMs))
}
