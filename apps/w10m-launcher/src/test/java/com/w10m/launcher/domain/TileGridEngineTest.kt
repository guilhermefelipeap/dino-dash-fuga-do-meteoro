package com.w10m.launcher.domain

import org.junit.Test
import kotlin.test.assertEquals
import kotlin.test.assertIs
import kotlin.test.assertTrue

class TileGridEngineTest {

    @Test
    fun `pack places two medium tiles on row 0 in 4-column mode and wraps third`() {
        val tiles = listOf(
            AppTile(id = "phone", label = "Phone", size = TileSize.MEDIUM),
            AppTile(id = "messaging", label = "Messaging", size = TileSize.MEDIUM),
            AppTile(id = "mail", label = "Mail", size = TileSize.MEDIUM)
        )

        val placed = TileGridEngine.pack(tiles, columns = 4)

        assertEquals(3, placed.size)
        assertEquals(PlacedTile(tiles[0], col = 0, row = 0), placed[0])
        assertEquals(PlacedTile(tiles[1], col = 2, row = 0), placed[1])
        assertEquals(PlacedTile(tiles[2], col = 0, row = 2), placed[2])
    }

    @Test
    fun `pack fits three medium tiles on row 0 in 6-column mode`() {
        val tiles = listOf(
            AppTile(id = "phone", label = "Phone", size = TileSize.MEDIUM),
            AppTile(id = "messaging", label = "Messaging", size = TileSize.MEDIUM),
            AppTile(id = "mail", label = "Mail", size = TileSize.MEDIUM)
        )

        val placed = TileGridEngine.pack(tiles, columns = 6)

        assertEquals(3, placed.size)
        assertEquals(PlacedTile(tiles[0], col = 0, row = 0), placed[0])
        assertEquals(PlacedTile(tiles[1], col = 2, row = 0), placed[1])
        assertEquals(PlacedTile(tiles[2], col = 4, row = 0), placed[2])
    }

    @Test
    fun `pack backfills small tiles into gaps without overlapping`() {
        val tiles = listOf(
            AppTile(id = "s1", label = "S1", size = TileSize.SMALL),
            AppTile(id = "m1", label = "M1", size = TileSize.MEDIUM),
            AppTile(id = "s2", label = "S2", size = TileSize.SMALL),
            AppTile(id = "w1", label = "W1", size = TileSize.WIDE)
        )

        val placed = TileGridEngine.pack(tiles, columns = 4)

        assertEquals(4, placed.size)
        assertEquals(0, placed[0].col)
        assertEquals(0, placed[0].row)
        assertEquals(1, placed[1].col)
        assertEquals(0, placed[1].row)
        // s2 fits in col 3, row 0 (next to m1 which occupies cols 1..2, rows 0..1)
        assertEquals(3, placed[2].col)
        assertEquals(0, placed[2].row)
        // w1 (4x2) needs full 4 columns, so it lands on row 2
        assertEquals(0, placed[3].col)
        assertEquals(2, placed[3].row)
    }

    @Test
    fun `createOrMergeFolder merges two AppTiles into a TileFolder containing both`() {
        val phone = AppTile(id = "phone", label = "Phone", size = TileSize.MEDIUM)
        val sms = AppTile(id = "sms", label = "Messaging", size = TileSize.MEDIUM)
        val camera = AppTile(id = "camera", label = "Camera", size = TileSize.MEDIUM)

        val result = TileGridEngine.createOrMergeFolder(
            tiles = listOf(phone, sms, camera),
            draggedId = "sms",
            targetId = "phone"
        )

        assertEquals(2, result.size)
        val folder = assertIs<TileFolder>(result[0])
        assertEquals(listOf("phone", "sms"), folder.children.map { it.id })
        assertEquals("camera", result[1].id)
    }

    @Test
    fun `createOrMergeFolder merges an AppTile into an existing TileFolder`() {
        val phone = AppTile(id = "phone", label = "Phone", size = TileSize.MEDIUM)
        val sms = AppTile(id = "sms", label = "Messaging", size = TileSize.MEDIUM)
        val mail = AppTile(id = "mail", label = "Mail", size = TileSize.MEDIUM)
        val existingFolder = TileFolder(
            id = "folder_comm",
            label = "Communication",
            size = TileSize.MEDIUM,
            children = listOf(phone, sms)
        )

        val result = TileGridEngine.createOrMergeFolder(
            tiles = listOf(existingFolder, mail),
            draggedId = "mail",
            targetId = "folder_comm"
        )

        assertEquals(1, result.size)
        val updated = assertIs<TileFolder>(result[0])
        assertEquals("folder_comm", updated.id)
        assertEquals("Communication", updated.label)
        assertEquals(listOf("phone", "sms", "mail"), updated.children.map { it.id })
    }

    @Test
    fun `createOrMergeFolder is a no-op when draggedId equals targetId or missing`() {
        val phone = AppTile(id = "phone", label = "Phone", size = TileSize.MEDIUM)
        val tiles = listOf<TileItem>(phone)

        assertEquals(tiles, TileGridEngine.createOrMergeFolder(tiles, "phone", "phone"))
        assertEquals(tiles, TileGridEngine.createOrMergeFolder(tiles, "missing", "phone"))
        assertTrue(TileGridEngine.pack(emptyList(), columns = 4).isEmpty())
    }
}
