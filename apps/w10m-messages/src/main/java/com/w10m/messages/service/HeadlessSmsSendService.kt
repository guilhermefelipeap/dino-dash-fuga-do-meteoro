package com.w10m.messages.service

import android.app.Service
import android.app.role.RoleManager
import android.content.ContentValues
import android.content.Context
import android.content.Intent
import android.os.Build
import android.os.IBinder
import android.provider.Telephony
import android.telephony.SmsManager
import android.telephony.TelephonyManager
import android.util.Log
import com.w10m.messages.domain.SmsSendPlan
import com.w10m.messages.domain.SmsThreadGrouper
import java.util.concurrent.Executors

class HeadlessSmsSendService : Service() {

    override fun onBind(intent: Intent?): IBinder? = null

    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        if (intent?.action != TelephonyManager.ACTION_RESPOND_VIA_MESSAGE) {
            stopSelf(startId)
            return START_NOT_STICKY
        }

        val recipient = SmsThreadGrouper.extractRecipientFromSchemeSpecificPart(
            intent.data?.schemeSpecificPart
        )
        val body = intent.getStringExtra(Intent.EXTRA_TEXT)
            ?: intent.getStringExtra("sms_body")
            ?: ""

        if (recipient.isBlank()) {
            stopSelf(startId)
            return START_NOT_STICKY
        }

        val plan = SmsThreadGrouper.planSend(body = body, hasSmsRole = hasSmsRole(this))
        if (plan is SmsSendPlan.RequestDefaultRole || plan is SmsSendPlan.InvalidEmpty) {
            Log.w(TAG, "Skipping headless SMS send: plan=$plan")
            stopSelf(startId)
            return START_NOT_STICKY
        }

        val appContext = applicationContext
        executor.execute {
            try {
                sendPlannedSms(appContext, recipient, plan)
            } finally {
                stopSelf(startId)
            }
        }

        return START_NOT_STICKY
    }

    private fun sendPlannedSms(context: Context, recipient: String, plan: SmsSendPlan) {
        runCatching {
            val smsManager = resolveSmsManager(context) ?: return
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
                SmsSendPlan.InvalidEmpty, SmsSendPlan.RequestDefaultRole -> return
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
        }.onFailure { error ->
            Log.w(TAG, "Failed to send headless SMS response", error)
        }
    }

    private fun hasSmsRole(context: Context): Boolean {
        return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
            val roleManager = context.getSystemService(RoleManager::class.java)
            roleManager?.isRoleHeld(RoleManager.ROLE_SMS) == true
        } else {
            Telephony.Sms.getDefaultSmsPackage(context) == context.packageName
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

    private companion object {
        private const val TAG = "HeadlessSmsSendService"
        private val executor = Executors.newSingleThreadExecutor()
    }
}
