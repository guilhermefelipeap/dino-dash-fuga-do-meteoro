package com.wp.launcher.ui.phone

import com.wp.launcher.data.ContactItem
import org.junit.Assert.assertEquals
import org.junit.Test

class PhoneDialFormatterTest {

    @Test
    fun `filterContacts matches accent-insensitive names and phone digits`() {
        val contacts = listOf(
            ContactItem(id = "1", name = "João Silva", phoneNumber = "(11) 99999-1234"),
            ContactItem(id = "2", name = "Maria Souza", phoneNumber = "(21) 98888-5678")
        )

        val byName = filterContacts(contacts, "joao")
        assertEquals(listOf("João Silva"), byName.map { it.name })

        val byDigits = filterContacts(contacts, "98888")
        assertEquals(listOf("Maria Souza"), byDigits.map { it.name })
    }

    @Test
    fun `filterContacts returns all contacts when query is blank`() {
        val contacts = listOf(
            ContactItem(id = "1", name = "Ana", phoneNumber = "123")
        )
        assertEquals(1, filterContacts(contacts, "   ").size)
    }

    @Test
    fun `indexContacts groups accented names under normalized A-Z headers and digits under hash`() {
        val contacts = listOf(
            ContactItem(id = "1", name = "Álvaro", phoneNumber = "111"),
            ContactItem(id = "2", name = "Amanda", phoneNumber = "222"),
            ContactItem(id = "3", name = "99 Táxi", phoneNumber = "333")
        )

        val sections = indexContacts(contacts, "")
        assertEquals(listOf("#", "A"), sections.map { it.header })
        assertEquals(listOf("Álvaro", "Amanda"), sections[1].items.map { it.name })
    }
}
