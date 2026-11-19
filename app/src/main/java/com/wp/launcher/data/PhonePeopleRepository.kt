package com.wp.launcher.data

import android.Manifest
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.net.Uri
import android.provider.CallLog
import android.provider.ContactsContract
import androidx.core.content.ContextCompat
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

data class ContactItem(
    val id: String,
    val name: String,
    val phoneNumber: String
)

data class RecentCallItem(
    val id: String,
    val displayName: String,
    val number: String,
    val timeLabel: String,
    val typeLabel: String
)

class PhonePeopleRepository(private val context: Context) {

    fun hasContactsPermission(): Boolean =
        ContextCompat.checkSelfPermission(context, Manifest.permission.READ_CONTACTS) == PackageManager.PERMISSION_GRANTED

    fun hasCallLogPermission(): Boolean =
        ContextCompat.checkSelfPermission(context, Manifest.permission.READ_CALL_LOG) == PackageManager.PERMISSION_GRANTED

    fun hasCallPhonePermission(): Boolean =
        ContextCompat.checkSelfPermission(context, Manifest.permission.CALL_PHONE) == PackageManager.PERMISSION_GRANTED

    fun loadRecentCalls(limit: Int = 40): List<RecentCallItem> {
        if (!hasCallLogPermission()) return emptyList()
        val items = mutableListOf<RecentCallItem>()
        val formatter = SimpleDateFormat("dd/MM HH:mm", Locale.getDefault())
        val projection = arrayOf(
            CallLog.Calls._ID,
            CallLog.Calls.CACHED_NAME,
            CallLog.Calls.NUMBER,
            CallLog.Calls.DATE,
            CallLog.Calls.TYPE
        )
        runCatching {
            context.contentResolver.query(
                CallLog.Calls.CONTENT_URI,
                projection,
                null,
                null,
                "${CallLog.Calls.DATE} DESC"
            )?.use { cursor ->
                val idIdx = cursor.getColumnIndexOrThrow(CallLog.Calls._ID)
                val nameIdx = cursor.getColumnIndexOrThrow(CallLog.Calls.CACHED_NAME)
                val numIdx = cursor.getColumnIndexOrThrow(CallLog.Calls.NUMBER)
                val dateIdx = cursor.getColumnIndexOrThrow(CallLog.Calls.DATE)
                val typeIdx = cursor.getColumnIndexOrThrow(CallLog.Calls.TYPE)

                while (cursor.moveToNext() && items.size < limit) {
                    val number = cursor.getString(numIdx).orEmpty()
                    val name = cursor.getString(nameIdx)?.takeIf { it.isNotBlank() } ?: number.ifBlank { "Desconhecido" }
                    val timestamp = cursor.getLong(dateIdx)
                    val typeLabel = when (cursor.getInt(typeIdx)) {
                        CallLog.Calls.INCOMING_TYPE -> "Recebida"
                        CallLog.Calls.OUTGOING_TYPE -> "Efetuada"
                        CallLog.Calls.MISSED_TYPE -> "Perdida"
                        else -> "Chamada"
                    }
                    items.add(
                        RecentCallItem(
                            id = cursor.getString(idIdx),
                            displayName = name,
                            number = number,
                            timeLabel = formatter.format(Date(timestamp)),
                            typeLabel = typeLabel
                        )
                    )
                }
            }
        }
        return items
    }

    fun loadContacts(): List<ContactItem> {
        if (!hasContactsPermission()) return emptyList()
        val contacts = mutableListOf<ContactItem>()
        val seen = mutableSetOf<String>()
        val projection = arrayOf(
            ContactsContract.CommonDataKinds.Phone.CONTACT_ID,
            ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME,
            ContactsContract.CommonDataKinds.Phone.NUMBER
        )
        runCatching {
            context.contentResolver.query(
                ContactsContract.CommonDataKinds.Phone.CONTENT_URI,
                projection,
                null,
                null,
                "${ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME} ASC"
            )?.use { cursor ->
                val idIdx = cursor.getColumnIndexOrThrow(ContactsContract.CommonDataKinds.Phone.CONTACT_ID)
                val nameIdx = cursor.getColumnIndexOrThrow(ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME)
                val numIdx = cursor.getColumnIndexOrThrow(ContactsContract.CommonDataKinds.Phone.NUMBER)
                while (cursor.moveToNext()) {
                    val id = cursor.getString(idIdx)
                    val name = cursor.getString(nameIdx).orEmpty()
                    val number = cursor.getString(numIdx).orEmpty()
                    if (name.isNotBlank() && number.isNotBlank() && seen.add("$id:$number")) {
                        contacts.add(ContactItem(id = id, name = name, phoneNumber = number))
                    }
                }
            }
        }
        return contacts
    }

    fun placeCall(rawNumber: String) {
        val cleaned = rawNumber.trim()
        if (cleaned.isEmpty()) return
        val action = if (hasCallPhonePermission()) Intent.ACTION_CALL else Intent.ACTION_DIAL
        val intent = Intent(action).apply {
            data = Uri.parse("tel:${Uri.encode(cleaned)}")
            addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
        }
        runCatching { context.startActivity(intent) }
    }
}
