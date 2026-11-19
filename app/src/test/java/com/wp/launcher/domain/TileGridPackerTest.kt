package com.wp.launcher.domain

import com.wp.launcher.model.TileItem
import com.wp.launcher.model.TileKind
import com.wp.launcher.model.TileSize
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class TileGridPackerTest {

    private fun tile(
        id: String,
        size: TileSize = TileSize.MEDIUM,
        col: Int = 0,
        row: Int = 0
    ) = TileItem(
        id = id,
        label = id,
        kind = TileKind.APP,
        packageName = "pkg.$id",
        size = size,
        col = col,
        row = row
    )

    @Test
    fun `pack places two medium tiles side by side in first two rows`() {
        val packed = TileGridPacker.pack(listOf(tile("a"), tile("b")))
        assertEquals(0, packed[0].col)
        assertEquals(0, packed[0].row)
        assertEquals(2, packed[1].col)
        assertEquals(0, packed[1].row)
    }

    @Test
    fun `resizing right-edge medium tile to wide clamps col to zero and resolves collisions`() {
        val initial = TileGridPacker.pack(listOf(tile("a"), tile("b")))
        val resized = TileGridPacker.resizeTile(initial, "b", TileSize.WIDE)

        val tileA = resized.first { it.id == "a" }
        val tileB = resized.first { it.id == "b" }

        assertEquals(0, tileB.col)
        assertEquals(TileSize.WIDE, tileB.size)
        assertTrue(resized.all { it.col + it.size.cols <= 4 })
        assertTrue(!overlaps(tileA, tileB))
    }

    @Test
    fun `moveTile swaps order and keeps grid collision-free`() {
        val initial = TileGridPacker.pack(
            listOf(
                tile("a", TileSize.WIDE),
                tile("b", TileSize.MEDIUM),
                tile("c", TileSize.MEDIUM)
            )
        )
        val moved = TileGridPacker.moveTile(initial, "b", deltaRow = -1)
        assertEquals("b", moved.first().id)
        for (i in moved.indices) {
            for (j in i + 1 until moved.size) {
                assertTrue(!overlaps(moved[i], moved[j]))
            }
        }
    }

    @Test
    fun `removeTile removes target and repacks remaining tiles`() {
        val initial = TileGridPacker.pack(listOf(tile("a"), tile("b"), tile("c")))
        val remaining = TileGridPacker.removeTile(initial, "a")
        assertEquals(2, remaining.size)
        assertEquals(0, remaining.first { it.id == "b" }.col)
        assertEquals(0, remaining.first { it.id == "b" }.row)
    }

    private fun overlaps(x: TileItem, y: TileItem): Boolean {
        val xEnd = x.col + x.size.cols
        val yEnd = y.col + y.size.cols
        val xRowEnd = x.row + x.size.rows
        val yRowEnd = y.row + y.size.rows
        return x.col < yEnd && xEnd > y.col && x.row < yRowEnd && xRowEnd > y.row
    }
}
