package com.wp.launcher.data

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test

class NotificationStoreTest {

    @Test
    fun `ignores ongoing and group summary notifications`() {
        NotificationStore.updateFromEntries(
            listOf(
                RawNotificationEntry(
                    key = "1",
                    packageName = "com.whatsapp",
                    title = "Alice",
                    text = "Oi!",
                    isOngoing = false,
                    isGroupSummary = false
                ),
                RawNotificationEntry(
                    key = "2",
                    packageName = "com.whatsapp",
                    title = "Resumo",
                    text = "2 mensagens",
                    isOngoing = false,
                    isGroupSummary = true
                ),
                RawNotificationEntry(
                    key = "3",
                    packageName = "com.spotify",
                    title = "Tocando agora",
                    text = "Música",
                    isOngoing = true,
                    isGroupSummary = false
                )
            )
        )

        val states = NotificationStore.states.value
        assertEquals(1, states["com.whatsapp"]?.count)
        assertEquals("Alice", states["com.whatsapp"]?.latestTitle)
        assertEquals("Oi!", states["com.whatsapp"]?.latestText)
        assertNull(states["com.spotify"])
    }
}
