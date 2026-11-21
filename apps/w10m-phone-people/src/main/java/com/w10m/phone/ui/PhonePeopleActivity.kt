package com.w10m.phone.ui

import android.Manifest
import android.annotation.SuppressLint
import android.app.role.RoleManager
import android.content.Intent
import android.content.pm.PackageManager
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.provider.CallLog
import android.provider.ContactsContract
import android.telecom.TelecomManager
import androidx.activity.ComponentActivity
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.compose.setContent
import androidx.activity.result.contract.ActivityResultContracts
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
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.text.BasicTextField
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.Backspace
import androidx.compose.material.icons.automirrored.filled.CallMade
import androidx.compose.material.icons.automirrored.filled.CallMissed
import androidx.compose.material.icons.automirrored.filled.CallReceived
import androidx.compose.material.icons.filled.Call
import androidx.compose.material.icons.filled.Search
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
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
import com.w10m.core.ui.W10mAlphabetJumpOverlay
import com.w10m.core.ui.W10mPivotHeader
import com.w10m.phone.domain.CallStateReducer
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

private val W10mEmergencyRed = Color(0xFFA20025)

data class CallLogEntry(
    val id: String,
    val displayName: String,
    val number: String,
    val type: Int,
    val dateMillis: Long
)

data class ContactEntry(
    val id: String,
    val name: String,
    val number: String
) {
    val sectionLetter: Char
        get() {
            val first = name.trim().firstOrNull()?.uppercaseChar() ?: return '#'
            return if (first in 'A'..'Z') first else '#'
        }

    val initials: String
        get() {
            val parts = name.trim().split(Regex("\\s+")).filter { it.isNotEmpty() }
            return when {
                parts.isEmpty() -> "#"
                parts.size == 1 -> parts[0].take(2).uppercase()
                else -> "${parts.first().first()}${parts.last().first()}".uppercase()
            }
        }
}

class PhonePeopleActivity : ComponentActivity() {

    private var externalDialNumber = mutableStateOf("")
    private var initialTab = mutableIntStateOf(1) // Default to keypad for fast dialing

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        handleDialIntent(intent)

        val themeState = runCatching {
            W10mThemeClient(this).loadThemeState()
        }.getOrElse {
            W10mThemeState()
        }

        setContent {
            W10mTheme(state = themeState) {
                PhonePeopleRoot(
                    initialTab = initialTab.intValue,
                    prefilledNumber = externalDialNumber.value,
                    onConsumePrefilled = { externalDialNumber.value = "" },
                    hasCallLogPermission = { hasPermission(Manifest.permission.READ_CALL_LOG) },
                    hasContactsPermission = { hasPermission(Manifest.permission.READ_CONTACTS) },
                    hasCallPhonePermission = { hasPermission(Manifest.permission.CALL_PHONE) },
                    isDefaultDialer = { isDefaultDialerApp() },
                    createDefaultDialerIntent = { buildDefaultDialerRoleIntent() },
                    loadCallLog = { queryCallLog() },
                    loadContacts = { queryContacts() },
                    onPlaceCall = { number -> placeCallSafely(number) }
                )
            }
        }
    }

    override fun onNewIntent(intent: Intent) {
        super.onNewIntent(intent)
        setIntent(intent)
        handleDialIntent(intent)
    }

    private fun handleDialIntent(intent: Intent?) {
        val data = intent?.data ?: return
        if (data.scheme.equals("tel", ignoreCase = true)) {
            val raw = data.schemeSpecificPart.orEmpty()
            val normalized = CallStateReducer.normalizeNumber(raw)
            if (normalized.isNotEmpty()) {
                externalDialNumber.value = normalized
                initialTab.intValue = 1
            }
        }
    }

    private fun hasPermission(permission: String): Boolean {
        return ContextCompat.checkSelfPermission(this, permission) == PackageManager.PERMISSION_GRANTED
    }

    private fun isDefaultDialerApp(): Boolean {
        val telecom = getSystemService(TelecomManager::class.java)
        return telecom?.defaultDialerPackage == packageName
    }

    private fun buildDefaultDialerRoleIntent(): Intent? {
        return runCatching {
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
                val roleManager = getSystemService(RoleManager::class.java)
                if (roleManager != null && roleManager.isRoleAvailable(RoleManager.ROLE_DIALER) &&
                    !roleManager.isRoleHeld(RoleManager.ROLE_DIALER)
                ) {
                    roleManager.createRequestRoleIntent(RoleManager.ROLE_DIALER)
                } else {
                    null
                }
            } else {
                @Suppress("DEPRECATION")
                Intent(TelecomManager.ACTION_CHANGE_DEFAULT_DIALER).apply {
                    putExtra(TelecomManager.EXTRA_CHANGE_DEFAULT_DIALER_PACKAGE_NAME, packageName)
                }
            }
        }.getOrNull()
    }

    @SuppressLint("MissingPermission")
    private fun placeCallSafely(rawNumber: String): Boolean {
        val normalized = CallStateReducer.normalizeNumber(rawNumber)
        if (normalized.isEmpty()) return false

        val uri = Uri.fromParts("tel", normalized, null)
        val isEmergency = CallStateReducer.isEmergencyNumber(normalized)

        // CRITICAL: Emergency numbers MUST NEVER be blocked by permission prompts.
        if (isEmergency) {
            val telecom = getSystemService(TelecomManager::class.java)
            if (hasPermission(Manifest.permission.CALL_PHONE)) {
                val placed = runCatching {
                    telecom?.placeCall(uri, Bundle())
                    telecom != null
                }.getOrDefault(false)
                if (placed) return true
            }
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q && telecom != null) {
                val launchedEmergencyDialer = runCatching {
                    val method = TelecomManager::class.java.getMethod(
                        "createLaunchEmergencyDialerIntent",
                        String::class.java
                    )
                    val emergencyIntent = method.invoke(telecom, normalized) as? Intent
                    if (emergencyIntent != null) {
                        startActivity(emergencyIntent)
                        true
                    } else {
                        false
                    }
                }.getOrDefault(false)
                if (launchedEmergencyDialer) return true
            }
            val launchedPlatformEmergency = runCatching {
                val emergencyDialer = Intent("com.android.phone.EmergencyDialer.DIAL", uri)
                if (packageManager.resolveActivity(emergencyDialer, 0) != null) {
                    startActivity(emergencyDialer)
                    true
                } else {
                    false
                }
            }.getOrDefault(false)
            if (launchedPlatformEmergency) return true
            return runCatching {
                val dialIntent = Intent(Intent.ACTION_DIAL, uri)
                val externalHandler = packageManager.queryIntentActivities(dialIntent, 0)
                    .firstOrNull { it.activityInfo?.packageName != packageName }
                if (externalHandler != null) {
                    dialIntent.setPackage(externalHandler.activityInfo.packageName)
                }
                startActivity(dialIntent)
                true
            }.getOrDefault(false)
        }

        if (hasPermission(Manifest.permission.CALL_PHONE)) {
            val placed = runCatching {
                val telecom = getSystemService(TelecomManager::class.java)
                if (telecom != null) {
                    telecom.placeCall(uri, Bundle())
                    true
                } else {
                    startActivity(Intent(Intent.ACTION_CALL, uri))
                    true
                }
            }.getOrDefault(false)
            if (placed) return true
        }

        return runCatching {
            startActivity(Intent(Intent.ACTION_DIAL, uri))
            true
        }.getOrDefault(false)
    }

    private suspend fun queryCallLog(): List<CallLogEntry> = withContext(Dispatchers.IO) {
        if (!hasPermission(Manifest.permission.READ_CALL_LOG)) return@withContext emptyList()
        runCatching {
            val result = mutableListOf<CallLogEntry>()
            val projection = arrayOf(
                CallLog.Calls._ID,
                CallLog.Calls.CACHED_NAME,
                CallLog.Calls.NUMBER,
                CallLog.Calls.TYPE,
                CallLog.Calls.DATE
            )
            contentResolver.query(
                CallLog.Calls.CONTENT_URI,
                projection,
                null,
                null,
                "${CallLog.Calls.DATE} DESC"
            )?.use { cursor ->
                val idIdx = cursor.getColumnIndex(CallLog.Calls._ID)
                val nameIdx = cursor.getColumnIndex(CallLog.Calls.CACHED_NAME)
                val numIdx = cursor.getColumnIndex(CallLog.Calls.NUMBER)
                val typeIdx = cursor.getColumnIndex(CallLog.Calls.TYPE)
                val dateIdx = cursor.getColumnIndex(CallLog.Calls.DATE)

                var count = 0
                while (cursor.moveToNext() && count < 100) {
                    val number = if (numIdx >= 0) cursor.getString(numIdx).orEmpty() else ""
                    val name = if (nameIdx >= 0) cursor.getString(nameIdx).orEmpty() else ""
                    result.add(
                        CallLogEntry(
                            id = if (idIdx >= 0) cursor.getString(idIdx).orEmpty() else "$count",
                            displayName = name.ifBlank { number.ifBlank { "Desconhecido" } },
                            number = number,
                            type = if (typeIdx >= 0) cursor.getInt(typeIdx) else CallLog.Calls.INCOMING_TYPE,
                            dateMillis = if (dateIdx >= 0) cursor.getLong(dateIdx) else 0L
                        )
                    )
                    count++
                }
            }
            result
        }.getOrDefault(emptyList())
    }

    private suspend fun queryContacts(): List<ContactEntry> = withContext(Dispatchers.IO) {
        if (!hasPermission(Manifest.permission.READ_CONTACTS)) return@withContext emptyList()
        runCatching {
            val result = mutableListOf<ContactEntry>()
            val seen = mutableSetOf<String>()
            val projection = arrayOf(
                ContactsContract.CommonDataKinds.Phone._ID,
                ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME_PRIMARY,
                ContactsContract.CommonDataKinds.Phone.NUMBER
            )
            contentResolver.query(
                ContactsContract.CommonDataKinds.Phone.CONTENT_URI,
                projection,
                null,
                null,
                "${ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME_PRIMARY} ASC"
            )?.use { cursor ->
                val idIdx = cursor.getColumnIndex(ContactsContract.CommonDataKinds.Phone._ID)
                val nameIdx = cursor.getColumnIndex(ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME_PRIMARY)
                val numIdx = cursor.getColumnIndex(ContactsContract.CommonDataKinds.Phone.NUMBER)

                while (cursor.moveToNext()) {
                    val name = if (nameIdx >= 0) cursor.getString(nameIdx).orEmpty().trim() else ""
                    val number = if (numIdx >= 0) cursor.getString(numIdx).orEmpty().trim() else ""
                    if (name.isEmpty() && number.isEmpty()) continue
                    val dedupKey = "${name.lowercase()}|${CallStateReducer.normalizeNumber(number)}"
                    if (!seen.add(dedupKey)) continue
                    result.add(
                        ContactEntry(
                            id = if (idIdx >= 0) cursor.getString(idIdx).orEmpty() else dedupKey,
                            name = name.ifBlank { number },
                            number = number
                        )
                    )
                }
            }
            result.sortedBy { it.name.lowercase(Locale.getDefault()) }
        }.getOrDefault(emptyList())
    }
}

@Composable
private fun PhonePeopleRoot(
    initialTab: Int,
    prefilledNumber: String,
    onConsumePrefilled: () -> Unit,
    hasCallLogPermission: () -> Boolean,
    hasContactsPermission: () -> Boolean,
    hasCallPhonePermission: () -> Boolean,
    isDefaultDialer: () -> Boolean,
    createDefaultDialerIntent: () -> Intent?,
    loadCallLog: suspend () -> List<CallLogEntry>,
    loadContacts: suspend () -> List<ContactEntry>,
    onPlaceCall: (String) -> Boolean
) {
    val tabs = remember { listOf("histórico", "teclado", "pessoas") }
    var selectedTab by remember { mutableIntStateOf(initialTab) }
    var dialedNumber by remember { mutableStateOf("") }
    var pendingCallNumber by remember { mutableStateOf<String?>(null) }

    var defaultDialerHeld by remember { mutableStateOf(isDefaultDialer()) }
    var callLogGranted by remember { mutableStateOf(hasCallLogPermission()) }
    var contactsGranted by remember { mutableStateOf(hasContactsPermission()) }
    var callLogEntries by remember { mutableStateOf<List<CallLogEntry>>(emptyList()) }
    var contacts by remember { mutableStateOf<List<ContactEntry>>(emptyList()) }
    var showJumpOverlay by remember { mutableStateOf(false) }

    val coroutineScope = rememberCoroutineScope()

    val roleDialerLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.StartActivityForResult()
    ) {
        defaultDialerHeld = isDefaultDialer()
    }

    val callLogPermissionLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.RequestPermission()
    ) { granted ->
        callLogGranted = granted
        if (granted) {
            coroutineScope.launch { callLogEntries = loadCallLog() }
        }
    }

    val contactsPermissionLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.RequestPermission()
    ) { granted ->
        contactsGranted = granted
        if (granted) {
            coroutineScope.launch { contacts = loadContacts() }
        }
    }

    val callPhonePermissionLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.RequestPermission()
    ) { _ ->
        pendingCallNumber?.let { target ->
            pendingCallNumber = null
            onPlaceCall(target)
        }
    }

    val initiateCall: (String) -> Unit = { number ->
        val normalized = CallStateReducer.normalizeNumber(number)
        if (normalized.isNotEmpty()) {
            // Emergency calls ALWAYS bypass permission gates immediately.
            if (CallStateReducer.isEmergencyNumber(normalized) || hasCallPhonePermission()) {
                onPlaceCall(normalized)
            } else {
                pendingCallNumber = normalized
                callPhonePermissionLauncher.launch(Manifest.permission.CALL_PHONE)
            }
        }
    }

    LaunchedEffect(prefilledNumber) {
        if (prefilledNumber.isNotEmpty()) {
            dialedNumber = prefilledNumber
            selectedTab = 1
            onConsumePrefilled()
        }
    }

    LaunchedEffect(selectedTab, callLogGranted, contactsGranted) {
        when (selectedTab) {
            0 -> if (callLogGranted) callLogEntries = loadCallLog()
            2 -> if (contactsGranted) contacts = loadContacts()
        }
    }

    val peopleListState = rememberLazyListState()
    var peopleSearchQuery by remember { mutableStateOf("") }
    val groupedContacts = remember(contacts, peopleSearchQuery) {
        val query = peopleSearchQuery.trim().lowercase(Locale.getDefault())
        val filtered = if (query.isEmpty()) {
            contacts
        } else {
            contacts.filter {
                it.name.lowercase(Locale.getDefault()).contains(query) ||
                    it.number.contains(query)
            }
        }
        filtered.groupBy { it.sectionLetter }.toSortedMap(compareBy<Char> { if (it == '#') ' ' else it })
    }

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(MaterialTheme.colorScheme.background)
            .systemBarsPadding()
    ) {
        Column(modifier = Modifier.fillMaxSize()) {
            if (!defaultDialerHeld) {
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .background(MaterialTheme.colorScheme.surface)
                        .clickable {
                            val roleIntent = createDefaultDialerIntent()
                            if (roleIntent != null) {
                                runCatching { roleDialerLauncher.launch(roleIntent) }
                            } else {
                                defaultDialerHeld = isDefaultDialer()
                            }
                        }
                        .padding(horizontal = 16.dp, vertical = 8.dp),
                    horizontalArrangement = Arrangement.SpaceBetween,
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    Text(
                        text = "definir como discador padrão",
                        style = MaterialTheme.typography.labelMedium,
                        color = MaterialTheme.colorScheme.primary
                    )
                    Text(
                        text = "ROLE_DIALER",
                        style = MaterialTheme.typography.labelSmall,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
                HorizontalDivider(thickness = 1.dp, color = MaterialTheme.colorScheme.outline)
            }

            W10mPivotHeader(
                tabs = tabs,
                selectedIndex = selectedTab,
                onSelect = { selectedTab = it }
            )

            Box(modifier = Modifier.weight(1f).fillMaxWidth()) {
                when (selectedTab) {
                    0 -> CallLogTab(
                        granted = callLogGranted,
                        entries = callLogEntries,
                        onRequestPermission = {
                            callLogPermissionLauncher.launch(Manifest.permission.READ_CALL_LOG)
                        },
                        onCall = initiateCall
                    )
                    1 -> DialpadTab(
                        number = dialedNumber,
                        onAppend = { dialedNumber += it },
                        onBackspace = {
                            if (dialedNumber.isNotEmpty()) {
                                dialedNumber = dialedNumber.dropLast(1)
                            }
                        },
                        onClear = { dialedNumber = "" },
                        onCall = { initiateCall(dialedNumber) }
                    )
                    2 -> PeopleTab(
                        granted = contactsGranted,
                        searchQuery = peopleSearchQuery,
                        onSearchQueryChange = { peopleSearchQuery = it },
                        groupedContacts = groupedContacts,
                        listState = peopleListState,
                        onRequestPermission = {
                            contactsPermissionLauncher.launch(Manifest.permission.READ_CONTACTS)
                        },
                        onOpenJumpOverlay = { showJumpOverlay = true },
                        onCall = initiateCall
                    )
                }
            }
        }

        if (showJumpOverlay) {
            W10mAlphabetJumpOverlay(
                availableLetters = groupedContacts.keys,
                onSelect = { letter ->
                    showJumpOverlay = false
                    var index = 0
                    for ((section, items) in groupedContacts) {
                        if (section == letter) {
                            coroutineScope.launch { peopleListState.scrollToItem(index) }
                            break
                        }
                        index += 1 + items.size
                    }
                },
                onDismiss = { showJumpOverlay = false }
            )
        }
    }
}

@Composable
private fun CallLogTab(
    granted: Boolean,
    entries: List<CallLogEntry>,
    onRequestPermission: () -> Unit,
    onCall: (String) -> Unit
) {
    if (!granted) {
        PermissionPromptPane(
            message = "Conceda permissão para visualizar o histórico de chamadas.",
            buttonText = "permitir histórico",
            onGrant = onRequestPermission
        )
        return
    }

    if (entries.isEmpty()) {
        Box(
            modifier = Modifier.fillMaxSize().padding(24.dp),
            contentAlignment = Alignment.Center
        ) {
            Text(
                text = "Nenhuma chamada recente.",
                style = MaterialTheme.typography.bodyLarge,
                color = MaterialTheme.colorScheme.onSurfaceVariant
            )
        }
        return
    }

    val dateFormatter = remember { SimpleDateFormat("dd/MM HH:mm", Locale.getDefault()) }

    LazyColumn(modifier = Modifier.fillMaxSize()) {
        items(entries, key = { it.id }) { entry ->
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .clickable { onCall(entry.number) }
                    .padding(horizontal = 16.dp, vertical = 12.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                val icon = when (entry.type) {
                    CallLog.Calls.OUTGOING_TYPE -> Icons.AutoMirrored.Filled.CallMade
                    CallLog.Calls.MISSED_TYPE -> Icons.AutoMirrored.Filled.CallMissed
                    else -> Icons.AutoMirrored.Filled.CallReceived
                }
                val tint = if (entry.type == CallLog.Calls.MISSED_TYPE) {
                    W10mEmergencyRed
                } else {
                    MaterialTheme.colorScheme.primary
                }

                Icon(
                    imageVector = icon,
                    contentDescription = null,
                    tint = tint,
                    modifier = Modifier.size(20.dp)
                )
                Spacer(modifier = Modifier.width(14.dp))
                Column(modifier = Modifier.weight(1f)) {
                    Text(
                        text = entry.displayName,
                        style = MaterialTheme.typography.titleMedium,
                        color = MaterialTheme.colorScheme.onBackground,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                    Text(
                        text = "${entry.number} • ${dateFormatter.format(Date(entry.dateMillis))}",
                        style = MaterialTheme.typography.bodyMedium,
                        color = MaterialTheme.colorScheme.onSurfaceVariant,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }
                Icon(
                    imageVector = Icons.Filled.Call,
                    contentDescription = "Ligar",
                    tint = MaterialTheme.colorScheme.onSurfaceVariant,
                    modifier = Modifier.size(20.dp)
                )
            }
            HorizontalDivider(thickness = 1.dp, color = MaterialTheme.colorScheme.outline)
        }
    }
}

@Composable
private fun DialpadTab(
    number: String,
    onAppend: (String) -> Unit,
    onBackspace: () -> Unit,
    onClear: () -> Unit,
    onCall: () -> Unit
) {
    val isEmergency = CallStateReducer.isEmergencyNumber(number)
    val rows = remember {
        listOf(
            listOf("1" to "", "2" to "ABC", "3" to "DEF"),
            listOf("4" to "GHI", "5" to "JKL", "6" to "MNO"),
            listOf("7" to "PQRS", "8" to "TUV", "9" to "WXYZ"),
            listOf("*" to "", "0" to "+", "#" to "")
        )
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .padding(horizontal = 16.dp, vertical = 12.dp),
        verticalArrangement = Arrangement.SpaceBetween
    ) {
        Column(modifier = Modifier.fillMaxWidth()) {
            if (isEmergency) {
                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .background(W10mEmergencyRed)
                        .padding(horizontal = 12.dp, vertical = 6.dp)
                ) {
                    Text(
                        text = "NÚMERO DE EMERGÊNCIA — ACESSO DIRETO",
                        color = Color.White,
                        style = MaterialTheme.typography.labelMedium
                    )
                }
                Spacer(modifier = Modifier.height(8.dp))
            }

            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .height(64.dp)
                    .background(MaterialTheme.colorScheme.surface)
                    .border(1.dp, MaterialTheme.colorScheme.outline)
                    .padding(horizontal = 14.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                Text(
                    text = number.ifEmpty { "digite um número" },
                    fontSize = if (number.isEmpty()) 18.sp else 30.sp,
                    fontWeight = FontWeight.Light,
                    color = if (number.isEmpty()) {
                        MaterialTheme.colorScheme.onSurfaceVariant
                    } else {
                        MaterialTheme.colorScheme.onSurface
                    },
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis,
                    modifier = Modifier.weight(1f)
                )
                if (number.isNotEmpty()) {
                    Box(
                        modifier = Modifier
                            .size(44.dp)
                            .clickable(onClick = onBackspace),
                        contentAlignment = Alignment.Center
                    ) {
                        Icon(
                            imageVector = Icons.AutoMirrored.Filled.Backspace,
                            contentDescription = "Apagar",
                            tint = MaterialTheme.colorScheme.onSurface
                        )
                    }
                }
            }
        }

        Column(
            modifier = Modifier.fillMaxWidth(),
            verticalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            rows.forEach { row ->
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.spacedBy(8.dp)
                ) {
                    row.forEach { (digit, letters) ->
                        Column(
                            modifier = Modifier
                                .weight(1f)
                                .height(64.dp)
                                .background(MaterialTheme.colorScheme.surface)
                                .border(1.dp, MaterialTheme.colorScheme.outline)
                                .clickable { onAppend(digit) },
                            horizontalAlignment = Alignment.CenterHorizontally,
                            verticalArrangement = Arrangement.Center
                        ) {
                            Text(
                                text = digit,
                                fontSize = 26.sp,
                                fontWeight = FontWeight.Light,
                                color = MaterialTheme.colorScheme.onSurface
                            )
                            if (letters.isNotEmpty()) {
                                Text(
                                    text = letters,
                                    style = MaterialTheme.typography.labelSmall,
                                    color = MaterialTheme.colorScheme.onSurfaceVariant
                                )
                            }
                        }
                    }
                }
            }

            Spacer(modifier = Modifier.height(4.dp))

            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                if (number.isNotEmpty()) {
                    Box(
                        modifier = Modifier
                            .width(84.dp)
                            .height(54.dp)
                            .background(MaterialTheme.colorScheme.surface)
                            .border(1.dp, MaterialTheme.colorScheme.outline)
                            .clickable(onClick = onClear),
                        contentAlignment = Alignment.Center
                    ) {
                        Text(
                            text = "limpar",
                            style = MaterialTheme.typography.labelMedium,
                            color = MaterialTheme.colorScheme.onSurfaceVariant
                        )
                    }
                }

                Box(
                    modifier = Modifier
                        .weight(1f)
                        .height(54.dp)
                        .background(
                            if (isEmergency) W10mEmergencyRed else MaterialTheme.colorScheme.primary
                        )
                        .clickable(enabled = number.isNotEmpty(), onClick = onCall),
                    contentAlignment = Alignment.Center
                ) {
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Icon(
                            imageVector = Icons.Filled.Call,
                            contentDescription = "Ligar",
                            tint = Color.White,
                            modifier = Modifier.size(22.dp)
                        )
                        Spacer(modifier = Modifier.width(8.dp))
                        Text(
                            text = if (isEmergency) "ligar emergência" else "ligar",
                            color = Color.White,
                            style = MaterialTheme.typography.titleMedium
                        )
                    }
                }
            }
        }
    }
}

@Composable
private fun PeopleTab(
    granted: Boolean,
    searchQuery: String,
    onSearchQueryChange: (String) -> Unit,
    groupedContacts: Map<Char, List<ContactEntry>>,
    listState: androidx.compose.foundation.lazy.LazyListState,
    onRequestPermission: () -> Unit,
    onOpenJumpOverlay: () -> Unit,
    onCall: (String) -> Unit
) {
    if (!granted) {
        PermissionPromptPane(
            message = "Conceda permissão para acessar seus contatos no hub Pessoas.",
            buttonText = "permitir contatos",
            onGrant = onRequestPermission
        )
        return
    }

    Column(modifier = Modifier.fillMaxSize()) {
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = 16.dp, vertical = 8.dp)
                .background(MaterialTheme.colorScheme.surface)
                .border(1.dp, MaterialTheme.colorScheme.outline)
                .padding(horizontal = 12.dp, vertical = 10.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Icon(
                imageVector = Icons.Filled.Search,
                contentDescription = "Buscar contatos",
                tint = MaterialTheme.colorScheme.onSurfaceVariant,
                modifier = Modifier.size(18.dp)
            )
            Spacer(modifier = Modifier.width(10.dp))
            Box(modifier = Modifier.weight(1f)) {
                if (searchQuery.isEmpty()) {
                    Text(
                        text = "pesquisar pessoas",
                        style = MaterialTheme.typography.bodyLarge,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
                BasicTextField(
                    value = searchQuery,
                    onValueChange = onSearchQueryChange,
                    singleLine = true,
                    textStyle = MaterialTheme.typography.bodyLarge.copy(
                        color = MaterialTheme.colorScheme.onSurface
                    ),
                    cursorBrush = SolidColor(MaterialTheme.colorScheme.primary),
                    modifier = Modifier.fillMaxWidth()
                )
            }
        }

        if (groupedContacts.isEmpty()) {
            Box(
                modifier = Modifier.fillMaxSize().padding(24.dp),
                contentAlignment = Alignment.Center
            ) {
                Text(
                    text = "Nenhum contato encontrado.",
                    style = MaterialTheme.typography.bodyLarge,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }
        } else {
            LazyColumn(
                state = listState,
                modifier = Modifier.fillMaxSize()
            ) {
                groupedContacts.forEach { (letter, sectionContacts) ->
                    item(key = "header_$letter") {
                        Box(
                            modifier = Modifier
                                .padding(horizontal = 16.dp, vertical = 8.dp)
                                .size(38.dp)
                                .background(MaterialTheme.colorScheme.primary)
                                .clickable(onClick = onOpenJumpOverlay),
                            contentAlignment = Alignment.Center
                        ) {
                            Text(
                                text = letter.toString(),
                                color = Color.White,
                                style = MaterialTheme.typography.titleLarge,
                                fontWeight = FontWeight.Light
                            )
                        }
                    }

                    items(sectionContacts, key = { it.id }) { contact ->
                        Row(
                            modifier = Modifier
                                .fillMaxWidth()
                                .clickable { onCall(contact.number) }
                                .padding(horizontal = 16.dp, vertical = 10.dp),
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            // Authentic W10M People Hub circular contact avatar
                            Box(
                                modifier = Modifier
                                    .size(44.dp)
                                    .clip(CircleShape)
                                    .background(MaterialTheme.colorScheme.primary),
                                contentAlignment = Alignment.Center
                            ) {
                                Text(
                                    text = contact.initials,
                                    color = Color.White,
                                    style = MaterialTheme.typography.titleMedium
                                )
                            }
                            Spacer(modifier = Modifier.width(14.dp))
                            Column(modifier = Modifier.weight(1f)) {
                                Text(
                                    text = contact.name,
                                    style = MaterialTheme.typography.titleMedium,
                                    color = MaterialTheme.colorScheme.onBackground,
                                    maxLines = 1,
                                    overflow = TextOverflow.Ellipsis
                                )
                                Text(
                                    text = contact.number,
                                    style = MaterialTheme.typography.bodyMedium,
                                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                                    maxLines = 1,
                                    overflow = TextOverflow.Ellipsis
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
private fun PermissionPromptPane(
    message: String,
    buttonText: String,
    onGrant: () -> Unit
) {
    Column(
        modifier = Modifier
            .fillMaxSize()
            .padding(24.dp),
        verticalArrangement = Arrangement.Center,
        horizontalAlignment = Alignment.Start
    ) {
        Text(
            text = message,
            style = MaterialTheme.typography.bodyLarge,
            color = MaterialTheme.colorScheme.onSurfaceVariant
        )
        Spacer(modifier = Modifier.height(16.dp))
        Box(
            modifier = Modifier
                .background(MaterialTheme.colorScheme.primary)
                .clickable(onClick = onGrant)
                .padding(horizontal = 20.dp, vertical = 12.dp)
        ) {
            Text(
                text = buttonText,
                color = Color.White,
                style = MaterialTheme.typography.titleMedium
            )
        }
    }
}
