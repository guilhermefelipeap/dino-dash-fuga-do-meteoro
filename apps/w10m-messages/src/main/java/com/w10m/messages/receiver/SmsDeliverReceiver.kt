package com.w10m.messages.receiver

import android.content.BroadcastReceiver
import android.content.ContentValues
import android.content.Context
import android.content.Intent
import android.provider.Telephony
import android.util.Log
import java.util.concurrent.Executors

class SmsDeliverReceiver : BroadcastReceiver() {

    override fun onReceive(context: Context, intent: Intent?) {
        if (intent?.action != Telephony.Sms.Intents.SMS_DELIVER_ACTION) {
            return
        }

        val messages = Telephony.Sms.Intents.getMessagesFromIntent(intent)
        if (messages.isNullOrEmpty()) {
            return
        }

        val pendingResult = goAsync()
        val appContext = context.applicationContext

        executor.execute {
            try {
                val groupedBySender = linkedMapOf<String, MutableList<Pair<String, Long>>>()
                for (sms in messages) {
                    val sender = sms.displayOriginatingAddress ?: sms.originatingAddress ?: ""
                    val body = sms.displayMessageBody ?: sms.messageBody ?: ""
                    val timestamp = sms.timestampMillis.takeIf { it > 0L } ?: System.currentTimeMillis()
                    groupedBySender.getOrPut(sender) { mutableListOf() }.add(body to timestamp)
                }

                for ((sender, parts) in groupedBySender) {
                    val combinedBody = parts.joinToString(separator = "") { it.first }
                    val timestampMs = parts.maxOf { it.second }
                    val values = ContentValues().apply {
                        put(Telephony.Sms.ADDRESS, sender)
                        put(Telephony.Sms.BODY, combinedBody)
                        put(Telephony.Sms.DATE, System.currentTimeMillis())
                        put(Telephony.Sms.DATE_SENT, timestampMs)
                        put(Telephony.Sms.READ, 0)
                        put(Telephony.Sms.SEEN, 0)
                        put(Telephony.Sms.TYPE, Telephony.Sms.MESSAGE_TYPE_INBOX)
                    }

                    runCatching {
                        appContext.contentResolver.insert(Telephony.Sms.Inbox.CONTENT_URI, values)
                        appContext.contentResolver.notifyChange(Telephony.Sms.CONTENT_URI, null)
                    }.onFailure { error ->
                        Log.w(TAG, "Unable to persist incoming SMS", error)
                    }
                }
            } finally {
                pendingResult.finish()
            }
        }
    }

    private companion object {
        private const val TAG = "SmsDeliverReceiver"
        private val executor = Executors.newSingleThreadExecutor()
    }
}
