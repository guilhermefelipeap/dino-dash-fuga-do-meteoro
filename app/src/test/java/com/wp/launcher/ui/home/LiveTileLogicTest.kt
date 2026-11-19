package com.wp.launcher.ui.home

import com.wp.launcher.ui.theme.MetroAppearance
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class LiveTileLogicTest {

    @Test
    fun `immersiveMode is enabled by default in MetroAppearance`() {
        val appearance = MetroAppearance()
        assertTrue(appearance.immersiveMode)
    }

    @Test
    fun `peopleMosaicInitials pads to 9 cells and uses uppercase contact initials`() {
        val cells = peopleMosaicInitials(listOf("Ana", "Bruno", "Carlos"))
        assertEquals(9, cells.size)
        assertEquals("A", cells[0])
        assertEquals("B", cells[1])
        assertEquals("C", cells[2])
    }

    @Test
    fun `peopleMosaicInitials provides default Metro initials when contacts list is empty`() {
        val cells = peopleMosaicInitials(emptyList())
        assertEquals(9, cells.size)
        assertTrue(cells.all { it.isNotBlank() })
    }
}
