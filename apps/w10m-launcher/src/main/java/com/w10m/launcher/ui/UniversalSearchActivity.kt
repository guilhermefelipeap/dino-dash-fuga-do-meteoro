package com.w10m.launcher.ui

import android.Manifest
import android.content.Intent
import android.content.pm.PackageManager
import android.net.Uri
import android.os.Bundle
import android.provider.ContactsContract
import android.provider.Settings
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
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.text.BasicTextField
import androidx.compose.foundation.text.KeyboardActions
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.filled.Apps
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Person
import androidx.compose.material.icons.filled.Public
import androidx.compose.material.icons.filled.Search
import androidx.compose.material.icons.filled.Settings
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
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.input.ImeAction
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.core.content.ContextCompat
import com.w10m.core.theme.W10mTheme
import com.w10m.core.theme.W10mThemeClient
import com.w10m.launcher.domain.SearchCategory
import com.w10m.launcher.domain.SearchItem
import com.w10m.launcher.domain.SearchSection
import com.w10m.launcher.domain.UniversalSearchEngine

class UniversalSearchActivity : ComponentActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        val themeState = W10mThemeClient(this).loadThemeState()
        val initialQuery = intent?.getStringExtra("query").orEmpty()
        val apps = loadInstalledAppsAsSearchItems()
        val contacts = loadContactsAsSearchItems()
        val settings = builtInSettingsItems()

        setContent {
            W10mTheme(state = themeState) {
                UniversalSearchScreen(
                    initialQuery = initialQuery,
                    searchTarget = themeState.searchTarget,
                    apps = apps,
                    contacts = contacts,
                    settings = settings,
                    onSelect = { item -> handleSelection(item) },
                    onBack = { finish() }
                )
            }
        }
    }

    private fun handleSelection(item: SearchItem) {
        when (item.category) {
            SearchCategory.APPS -> {
                val launchIntent = packageManager.getLaunchIntentForPackage(item.payload)
                if (launchIntent != null) {
                    launchIntent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
                    runCatching { startActivity(launchIntent) }
                }
            }

            SearchCategory.CONTACTS -> {
                val dialIntent = Intent(Intent.ACTION_DIAL, Uri.parse("tel:${item.payload}"))
                runCatching { startActivity(dialIntent) }
            }

            SearchCategory.SETTINGS -> {
                val settingsIntent = Intent(item.payload).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
                runCatching { startActivity(settingsIntent) }
            }

            SearchCategory.WEB -> {
                val webIntent = Intent(Intent.ACTION_VIEW, Uri.parse(item.payload))
                    .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
                runCatching { startActivity(webIntent) }
            }
        }
    }

    private fun loadInstalledAppsAsSearchItems(): List<SearchItem> {
        val launcherIntent = Intent(Intent.ACTION_MAIN).addCategory(Intent.CATEGORY_LAUNCHER)
        val resolved = runCatching {
            packageManager.queryIntentActivities(launcherIntent, 0)
        }.getOrDefault(emptyList())

        return resolved
            .mapNotNull { info ->
                val pkg = info.activityInfo?.packageName ?: return@mapNotNull null
                val label = info.loadLabel(packageManager)?.toString()?.trim().orEmpty()
                if (label.isEmpty()) return@mapNotNull null
                SearchItem(
                    id = "app_$pkg",
                    title = label,
                    subtitle = pkg,
                    category = SearchCategory.APPS,
                    payload = pkg
                )
            }
            .distinctBy { it.payload }
    }

    private fun loadContactsAsSearchItems(): List<SearchItem> {
        val granted = ContextCompat.checkSelfPermission(
            this,
            Manifest.permission.READ_CONTACTS
        ) == PackageManager.PERMISSION_GRANTED
        if (!granted) return emptyList()

        val results = mutableListOf<SearchItem>()
        runCatching {
            contentResolver.query(
                ContactsContract.CommonDataKinds.Phone.CONTENT_URI,
                arrayOf(
                    ContactsContract.CommonDataKinds.Phone._ID,
                    ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME,
                    ContactsContract.CommonDataKinds.Phone.NUMBER
                ),
                null,
                null,
                "${ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME} ASC"
            )?.use { cursor ->
                val idCol = cursor.getColumnIndex(ContactsContract.CommonDataKinds.Phone._ID)
                val nameCol = cursor.getColumnIndex(ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME)
                val numberCol = cursor.getColumnIndex(ContactsContract.CommonDataKinds.Phone.NUMBER)
                while (cursor.moveToNext() && results.size < 200) {
                    val id = if (idCol >= 0) cursor.getString(idCol).orEmpty() else results.size.toString()
                    val name = if (nameCol >= 0) cursor.getString(nameCol).orEmpty() else ""
                    val number = if (numberCol >= 0) cursor.getString(numberCol).orEmpty() else ""
                    if (name.isNotBlank() && number.isNotBlank()) {
                        results.add(
                            SearchItem(
                                id = "contact_$id",
                                title = name,
                                subtitle = number,
                                category = SearchCategory.CONTACTS,
                                payload = number
                            )
                        )
                    }
                }
            }
        }
        return results
    }

    private fun builtInSettingsItems(): List<SearchItem> = listOf(
        SearchItem("set_wifi", "Wi-Fi", "Network & wireless", SearchCategory.SETTINGS, Settings.ACTION_WIFI_SETTINGS),
        SearchItem("set_bt", "Bluetooth", "Paired devices", SearchCategory.SETTINGS, Settings.ACTION_BLUETOOTH_SETTINGS),
        SearchItem("set_display", "Display", "Brightness, scale, rotation", SearchCategory.SETTINGS, Settings.ACTION_DISPLAY_SETTINGS),
        SearchItem("set_sound", "Sound", "Volume & ringtones", SearchCategory.SETTINGS, Settings.ACTION_SOUND_SETTINGS),
        SearchItem("set_apps", "Apps", "Installed applications", SearchCategory.SETTINGS, Settings.ACTION_APPLICATION_SETTINGS),
        SearchItem("set_battery", "Battery", "Power & battery saver", SearchCategory.SETTINGS, Settings.ACTION_BATTERY_SAVER_SETTINGS),
        SearchItem("set_security", "Privacy & security", "Permissions & lock screen", SearchCategory.SETTINGS, Settings.ACTION_SECURITY_SETTINGS),
        SearchItem("set_about", "About phone", "Device & build info", SearchCategory.SETTINGS, Settings.ACTION_DEVICE_INFO_SETTINGS)
    )
}

@Composable
private fun UniversalSearchScreen(
    initialQuery: String,
    searchTarget: String,
    apps: List<SearchItem>,
    contacts: List<SearchItem>,
    settings: List<SearchItem>,
    onSelect: (SearchItem) -> Unit,
    onBack: () -> Unit
) {
    var query by remember { mutableStateOf(initialQuery) }
    val normalizedTarget = remember(searchTarget) {
        UniversalSearchEngine.normalizeSearchTarget(searchTarget)
    }
    val sections: List<SearchSection> = remember(query, apps, contacts, settings, normalizedTarget) {
        UniversalSearchEngine.rank(
            query = query,
            apps = apps,
            contacts = contacts,
            settings = settings,
            searchTarget = normalizedTarget
        )
    }
    val placeholderText = when (normalizedTarget) {
        UniversalSearchEngine.TARGET_APPS -> "Search installed apps"
        UniversalSearchEngine.TARGET_WEB -> "Search the web"
        else -> "Search apps, contacts, settings, web"
    }
    val emptyDescription = when (normalizedTarget) {
        UniversalSearchEngine.TARGET_APPS -> "Type to search installed apps on your device."
        UniversalSearchEngine.TARGET_WEB -> "Type a query and press Search to open it in your installed browser."
        else -> "Type to search installed apps, contacts, system settings, or hand off to your installed browser."
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(MaterialTheme.colorScheme.background)
            .statusBarsPadding()
    ) {
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = 12.dp, vertical = 12.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Icon(
                imageVector = Icons.AutoMirrored.Filled.ArrowBack,
                contentDescription = "Back",
                tint = MaterialTheme.colorScheme.onBackground,
                modifier = Modifier
                    .size(24.dp)
                    .clickable { onBack() }
            )
            Spacer(modifier = Modifier.width(12.dp))
            Row(
                modifier = Modifier
                    .weight(1f)
                    .background(MaterialTheme.colorScheme.surface)
                    .border(1.dp, MaterialTheme.colorScheme.primary)
                    .padding(horizontal = 12.dp, vertical = 10.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                Icon(
                    imageVector = Icons.Filled.Search,
                    contentDescription = null,
                    tint = MaterialTheme.colorScheme.onSurfaceVariant,
                    modifier = Modifier.size(18.dp)
                )
                Spacer(modifier = Modifier.width(8.dp))
                Box(modifier = Modifier.weight(1f)) {
                    if (query.isEmpty()) {
                        Text(
                            text = placeholderText,
                            style = MaterialTheme.typography.bodyMedium,
                            color = MaterialTheme.colorScheme.onSurfaceVariant
                        )
                    }
                    BasicTextField(
                        value = query,
                        onValueChange = { query = it },
                        singleLine = true,
                        keyboardOptions = KeyboardOptions(imeAction = ImeAction.Search),
                        keyboardActions = KeyboardActions(
                            onSearch = {
                                val targetItem = if (normalizedTarget == UniversalSearchEngine.TARGET_WEB) {
                                    UniversalSearchEngine.buildWebSearchItem(query)
                                } else {
                                    sections.firstOrNull()?.items?.firstOrNull()
                                }
                                if (targetItem != null) {
                                    onSelect(targetItem)
                                }
                            }
                        ),
                        textStyle = TextStyle(
                            color = MaterialTheme.colorScheme.onSurface,
                            fontSize = 15.sp
                        ),
                        cursorBrush = SolidColor(MaterialTheme.colorScheme.primary),
                        modifier = Modifier.fillMaxWidth()
                    )
                }
                if (query.isNotEmpty()) {
                    Icon(
                        imageVector = Icons.Filled.Close,
                        contentDescription = "Clear",
                        tint = MaterialTheme.colorScheme.onSurfaceVariant,
                        modifier = Modifier
                            .size(18.dp)
                            .clickable { query = "" }
                    )
                }
            }
        }

        HorizontalDivider(thickness = 1.dp, color = MaterialTheme.colorScheme.outline)

        if (sections.isEmpty()) {
            Column(
                modifier = Modifier
                    .fillMaxSize()
                    .padding(24.dp),
                verticalArrangement = Arrangement.Top
            ) {
                Text(
                    text = "Universal Search",
                    style = MaterialTheme.typography.headlineMedium,
                    color = MaterialTheme.colorScheme.onBackground
                )
                Spacer(modifier = Modifier.height(8.dp))
                Text(
                    text = emptyDescription,
                    style = MaterialTheme.typography.bodyMedium,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }
        } else {
            LazyColumn(modifier = Modifier.fillMaxSize()) {
                sections.forEach { section ->
                    item(key = "section_${section.category.name}") {
                        Text(
                            text = section.category.name,
                            style = MaterialTheme.typography.labelMedium,
                            color = MaterialTheme.colorScheme.primary,
                            modifier = Modifier
                                .fillMaxWidth()
                                .padding(horizontal = 16.dp, vertical = 10.dp)
                        )
                    }

                    items(
                        items = section.items,
                        key = { it.id }
                    ) { item ->
                        SearchResultRow(
                            item = item,
                            onClick = { onSelect(item) }
                        )
                    }
                }
            }
        }
    }
}

@Composable
private fun SearchResultRow(
    item: SearchItem,
    onClick: () -> Unit
) {
    val icon = when (item.category) {
        SearchCategory.APPS -> Icons.Filled.Apps
        SearchCategory.CONTACTS -> Icons.Filled.Person
        SearchCategory.SETTINGS -> Icons.Filled.Settings
        SearchCategory.WEB -> Icons.Filled.Public
    }

    Row(
        modifier = Modifier
            .fillMaxWidth()
            .clickable { onClick() }
            .padding(horizontal = 16.dp, vertical = 10.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Box(
            modifier = Modifier
                .size(36.dp)
                .background(MaterialTheme.colorScheme.primary),
            contentAlignment = Alignment.Center
        ) {
            Icon(
                imageVector = icon,
                contentDescription = item.category.name,
                tint = Color.White,
                modifier = Modifier.size(20.dp)
            )
        }
        Spacer(modifier = Modifier.width(12.dp))
        Column(modifier = Modifier.weight(1f)) {
            Text(
                text = item.title,
                style = MaterialTheme.typography.bodyLarge,
                color = MaterialTheme.colorScheme.onBackground,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
            if (item.subtitle.isNotBlank()) {
                Text(
                    text = item.subtitle,
                    style = MaterialTheme.typography.bodyMedium,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis
                )
            }
        }
    }
}
