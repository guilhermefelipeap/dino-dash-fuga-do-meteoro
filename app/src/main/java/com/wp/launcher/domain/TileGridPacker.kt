package com.wp.launcher.domain

import com.wp.launcher.model.TileItem
import com.wp.launcher.model.TileSize

object TileGridPacker {
    const val GRID_COLUMNS = 4

    fun pack(tiles: List<TileItem>): List<TileItem> {
        if (tiles.isEmpty()) return emptyList()
        val occupied = mutableSetOf<Pair<Int, Int>>()
        val result = ArrayList<TileItem>(tiles.size)

        for (tile in tiles) {
            val (col, row) = findFirstAvailable(occupied, tile.size)
            markOccupied(occupied, col, row, tile.size)
            result.add(tile.copy(col = col, row = row))
        }
        return result
    }

    fun resizeTile(tiles: List<TileItem>, tileId: String, newSize: TileSize): List<TileItem> {
        val updated = tiles.map { tile ->
            if (tile.id == tileId) {
                val clampedCol = tile.col.coerceIn(0, (GRID_COLUMNS - newSize.cols).coerceAtLeast(0))
                tile.copy(size = newSize, col = clampedCol)
            } else {
                tile
            }
        }
        return pack(updated)
    }

    fun moveTile(tiles: List<TileItem>, tileId: String, deltaRow: Int): List<TileItem> {
        val index = tiles.indexOfFirst { it.id == tileId }
        if (index == -1 || deltaRow == 0) return pack(tiles)

        val targetIndex = (index + deltaRow).coerceIn(0, tiles.lastIndex)
        if (targetIndex == index) return pack(tiles)

        val mutable = tiles.toMutableList()
        val item = mutable.removeAt(index)
        mutable.add(targetIndex, item)
        return pack(mutable)
    }

    fun addTile(tiles: List<TileItem>, tile: TileItem): List<TileItem> {
        if (tiles.any { it.id == tile.id }) return pack(tiles)
        return pack(tiles + tile)
    }

    fun removeTile(tiles: List<TileItem>, tileId: String): List<TileItem> {
        return pack(tiles.filterNot { it.id == tileId })
    }

    private fun findFirstAvailable(occupied: Set<Pair<Int, Int>>, size: TileSize): Pair<Int, Int> {
        var row = 0
        while (true) {
            val maxStartCol = GRID_COLUMNS - size.cols
            for (col in 0..maxStartCol) {
                if (canPlace(occupied, col, row, size)) {
                    return col to row
                }
            }
            row++
        }
    }

    private fun canPlace(occupied: Set<Pair<Int, Int>>, startCol: Int, startRow: Int, size: TileSize): Boolean {
        for (r in startRow until startRow + size.rows) {
            for (c in startCol until startCol + size.cols) {
                if ((c to r) in occupied) return false
            }
        }
        return true
    }

    private fun markOccupied(occupied: MutableSet<Pair<Int, Int>>, startCol: Int, startRow: Int, size: TileSize) {
        for (r in startRow until startRow + size.rows) {
            for (c in startCol until startCol + size.cols) {
                occupied.add(c to r)
            }
        }
    }
}
