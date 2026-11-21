package com.w10m.messages.domain

import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class SmsThreadGrouperTest {

    @Test
    fun `groupAndSort groups messages by normalized phone number and sorts by lastTimestampMs descending`() {
        val messages = listOf(
            SmsMessageItem(
                id = 1L,
                address = "+55 (11) 99999-1234",
                body = "Primeira mensagem",
                timestampMs = 1_000L,
                isIncoming = true
            ),
            SmsMessageItem(
                id = 2L,
                address = "+55 21 98888-0000",
                body = "Conversa mais recente",
                timestampMs = 5_000L,
                isIncoming = true
            ),
            SmsMessageItem(
                id = 3L,
                address = "+55 11 999991234",
                body = "Resposta mais nova",
                timestampMs = 3_000L,
                isIncoming = false
            )
        )

        val threads = SmsThreadGrouper.groupAndSort(messages)

        assertEquals(2, threads.size)

        assertEquals("+5521988880000", threads[0].normalizedAddress)
        assertEquals("+55 21 98888-0000", threads[0].displayAddress)
        assertEquals("Conversa mais recente", threads[0].lastBody)
        assertEquals(5_000L, threads[0].lastTimestampMs)
        assertEquals(1, threads[0].messageCount)

        assertEquals("+5511999991234", threads[1].normalizedAddress)
        assertEquals("+55 11 999991234", threads[1].displayAddress)
        assertEquals("Resposta mais nova", threads[1].lastBody)
        assertEquals(3_000L, threads[1].lastTimestampMs)
        assertEquals(2, threads[1].messageCount)
    }

    @Test
    fun `normalizeAddress strips formatting while preserving leading plus and alphanumeric sender IDs`() {
        assertEquals("+5511999991234", SmsThreadGrouper.normalizeAddress("  +55 (11) 99999-1234  "))
        assertEquals("11999991234", SmsThreadGrouper.normalizeAddress("(11) 99999.1234"))
        assertEquals("TIM", SmsThreadGrouper.normalizeAddress("  TIM "))
    }

    @Test
    fun `planSend returns RequestDefaultRole when app does not hold ROLE_SMS`() {
        val result = SmsThreadGrouper.planSend("Oi", hasSmsRole = false)

        assertEquals(SmsSendPlan.RequestDefaultRole, result)
    }

    @Test
    fun `planSend returns InvalidEmpty for blank messages when app holds ROLE_SMS`() {
        val result = SmsThreadGrouper.planSend("   ", hasSmsRole = true)

        assertEquals(SmsSendPlan.InvalidEmpty, result)
    }

    @Test
    fun `planSend returns Single for messages up to 160 chars and Multipart above 160 chars`() {
        val shortPlan = SmsThreadGrouper.planSend("Oi", hasSmsRole = true)
        assertEquals(SmsSendPlan.Single("Oi"), shortPlan)

        val boundaryBody = "a".repeat(160)
        val boundaryPlan = SmsThreadGrouper.planSend(boundaryBody, hasSmsRole = true)
        assertEquals(SmsSendPlan.Single(boundaryBody), boundaryPlan)

        val longBody = "a".repeat(200)
        val multipartPlan = SmsThreadGrouper.planSend(longBody, hasSmsRole = true)
        assertTrue(multipartPlan is SmsSendPlan.Multipart)
        assertEquals(SmsSendPlan.Multipart(longBody), multipartPlan)
    }

    @Test
    fun `extractRecipientFromSchemeSpecificPart preserves leading plus in E164 URIs`() {
        assertEquals(
            "+5511999991234",
            SmsThreadGrouper.extractRecipientFromSchemeSpecificPart("+5511999991234?body=oi")
        )
        assertEquals(
            "+5511999991234",
            SmsThreadGrouper.extractRecipientFromSchemeSpecificPart("%2B5511999991234?body=oi")
        )
    }
}
