package com.w10m.messages.receiver

import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.provider.Telephony
import android.util.Log

/**
 * ROLE_SMS eligibility stub receiver for WAP_PUSH_DELIVER.
 * W10M Messages is SMS-only in v1 (no MMS transport).
 */
class MmsStubReceiver : BroadcastReceiver() {

    override fun onReceive(context: Context, intent: Intent?) {
        if (intent?.action != Telephony.Sms.Intents.WAP_PUSH_DELIVER_ACTION) {
            return
        }
        Log.i(TAG, "Ignored WAP_PUSH_DELIVER intent: MMS transport is not enabled in SMS-only v1.")
    }

    private companion object {
        private const val TAG = "MmsStubReceiver"
    }
}
