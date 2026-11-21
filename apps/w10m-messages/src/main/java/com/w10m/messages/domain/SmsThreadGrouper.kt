package com.w10m.messages.domain

import java.net.URLDecoder

data class SmsMessageItem(
    val id: Long,
    val address: String,
    val body: String,
    val timestampMs: Long,
    val isIncoming: Boolean
)

data class SmsThreadSummary(
    val normalizedAddress: String,
    val displayAddress: String,
    val lastBody: String,
    val lastTimestampMs: Long,
    val messageCount: Int
)

sealed interface SmsSendPlan {
    data object RequestDefaultRole : SmsSendPlan
    data object InvalidEmpty : SmsSendPlan
    data class Single(val body: String) : SmsSendPlan
    data class Multipart(val body: String) : SmsSendPlan
}

object SmsThreadGrouper {
    const val SINGLE_SMS_LIMIT: Int = 160

    fun normalizeAddress(raw: String): String {
        val trimmed = raw.trim()
        if (trimmed.isEmpty()) return ""

        val hasLetters = trimmed.any { it.isLetter() }
        if (hasLetters) {
            return trimmed.replace(Regex("\\s+"), " ")
        }

        val hasLeadingPlus = trimmed.startsWith("+")
        val digitsOnly = trimmed.filter { it.isDigit() }
        if (digitsOnly.isEmpty()) {
            return trimmed
        }

        return if (hasLeadingPlus) "+$digitsOnly" else digitsOnly
    }

    fun groupAndSort(messages: List<SmsMessageItem>): List<SmsThreadSummary> {
        if (messages.isEmpty()) return emptyList()

        return messages
            .groupBy { normalizeAddress(it.address) }
            .map { (normalized, items) ->
                val latest = items.maxWith(
                    compareBy<SmsMessageItem> { it.timestampMs }.thenBy { it.id }
                )
                val displayAddress = latest.address.trim().ifEmpty { normalized }
                SmsThreadSummary(
                    normalizedAddress = normalized,
                    displayAddress = displayAddress,
                    lastBody = latest.body,
                    lastTimestampMs = latest.timestampMs,
                    messageCount = items.size
                )
            }
            .sortedWith(
                compareByDescending<SmsThreadSummary> { it.lastTimestampMs }
                    .thenBy { it.normalizedAddress }
            )
    }

    fun planSend(body: String, hasSmsRole: Boolean): SmsSendPlan {
        if (!hasSmsRole) {
            return SmsSendPlan.RequestDefaultRole
        }

        val trimmed = body.trim()
        if (trimmed.isEmpty()) {
            return SmsSendPlan.InvalidEmpty
        }

        return if (trimmed.length > SINGLE_SMS_LIMIT) {
            SmsSendPlan.Multipart(trimmed)
        } else {
            SmsSendPlan.Single(trimmed)
        }
    }

    fun extractRecipientFromSchemeSpecificPart(rawSchemeSpecificPart: String?): String {
        val part = rawSchemeSpecificPart?.trim().orEmpty()
        if (part.isEmpty()) return ""

        val beforeQuery = part.substringBefore('?')
        val safeForUrlDecode = beforeQuery.replace("+", "%2B")
        val decoded = runCatching {
            URLDecoder.decode(safeForUrlDecode, Charsets.UTF_8.name())
        }.getOrDefault(beforeQuery)

        return decoded
            .substringBefore(',')
            .substringBefore(';')
            .trim()
    }
}
