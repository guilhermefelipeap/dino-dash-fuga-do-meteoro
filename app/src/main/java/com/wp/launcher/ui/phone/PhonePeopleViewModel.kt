package com.wp.launcher.ui.phone

import android.app.Application
import androidx.lifecycle.AndroidViewModel
import androidx.lifecycle.viewModelScope
import com.wp.launcher.data.ContactItem
import com.wp.launcher.data.LauncherPreferencesRepository
import com.wp.launcher.data.PhonePeopleRepository
import com.wp.launcher.data.RecentCallItem
import com.wp.launcher.data.launcherDataStore
import com.wp.launcher.domain.AppIndexer
import com.wp.launcher.ui.theme.MetroAppearance
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch

data class IndexedContactSection(
    val header: String,
    val items: List<ContactItem>
)

fun filterContacts(contacts: List<ContactItem>, query: String): List<ContactItem> {
    val trimmed = query.trim()
    if (trimmed.isEmpty()) return contacts
    val normalizedQuery = AppIndexer.normalizeForSearch(trimmed)
    val digitsQuery = trimmed.filter { it.isDigit() }

    return contacts.filter { item ->
        val matchesName = AppIndexer.normalizeForSearch(item.name).contains(normalizedQuery)
        val matchesPhone = digitsQuery.isNotEmpty() &&
            item.phoneNumber.filter { it.isDigit() }.contains(digitsQuery)
        matchesName || matchesPhone
    }
}

fun indexContacts(contacts: List<ContactItem>, query: String): List<IndexedContactSection> {
    val filtered = filterContacts(contacts, query)
        .sortedBy { AppIndexer.normalizeForSearch(it.name) }
    val grouped = filtered.groupBy { AppIndexer.headerFor(it.name) }
    return AppIndexer.alphabetKeys.mapNotNull { key ->
        val items = grouped[key] ?: return@mapNotNull null
        IndexedContactSection(header = key, items = items)
    }
}

data class PhonePeopleUiState(
    val appearance: MetroAppearance = MetroAppearance(),
    val recentCalls: List<RecentCallItem> = emptyList(),
    val contactSections: List<IndexedContactSection> = emptyList(),
    val contactQuery: String = "",
    val dialNumber: String = "",
    val hasContactsPermission: Boolean = false,
    val hasCallLogPermission: Boolean = false
)

class PhonePeopleViewModel(application: Application) : AndroidViewModel(application) {
    private val prefsRepo = LauncherPreferencesRepository(application.launcherDataStore)
    private val phoneRepo = PhonePeopleRepository(application)

    private val recentCalls = MutableStateFlow<List<RecentCallItem>>(emptyList())
    private val allContacts = MutableStateFlow<List<ContactItem>>(emptyList())
    private val contactQuery = MutableStateFlow("")
    private val dialNumber = MutableStateFlow("")
    private val permsState = MutableStateFlow(false to false)

    val uiState: StateFlow<PhonePeopleUiState> = combine(
        prefsRepo.appearanceFlow,
        recentCalls,
        combine(allContacts, contactQuery) { contacts, q -> indexContacts(contacts, q) to q },
        dialNumber,
        permsState
    ) { appearance, calls, (sections, q), dial, (hasContacts, hasCallLog) ->
        PhonePeopleUiState(
            appearance = appearance,
            recentCalls = calls,
            contactSections = sections,
            contactQuery = q,
            dialNumber = dial,
            hasContactsPermission = hasContacts,
            hasCallLogPermission = hasCallLog
        )
    }.stateIn(
        scope = viewModelScope,
        started = SharingStarted.WhileSubscribed(5000),
        initialValue = PhonePeopleUiState()
    )

    init {
        refresh()
    }

    fun refresh() {
        val hasContacts = phoneRepo.hasContactsPermission()
        val hasCallLog = phoneRepo.hasCallLogPermission()
        permsState.value = hasContacts to hasCallLog

        viewModelScope.launch(Dispatchers.IO) {
            recentCalls.value = phoneRepo.loadRecentCalls()
            allContacts.value = phoneRepo.loadContacts()
        }
    }

    fun setContactQuery(query: String) {
        contactQuery.value = query
    }

    fun appendDialDigit(digit: String) {
        dialNumber.value += digit
    }

    fun backspaceDial() {
        if (dialNumber.value.isNotEmpty()) {
            dialNumber.value = dialNumber.value.dropLast(1)
        }
    }

    fun clearDial() {
        dialNumber.value = ""
    }

    fun callNumber(number: String) {
        phoneRepo.placeCall(number)
    }
}
