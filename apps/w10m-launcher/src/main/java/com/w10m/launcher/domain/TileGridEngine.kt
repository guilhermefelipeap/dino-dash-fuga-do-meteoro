package com.w10m.launcher.domain

enum class TileSize(val colSpan: Int, val rowSpan: Int) {
    SMALL(1, 1),
    MEDIUM(2, 2),
    WIDE(4, 2)
}

sealed interface TileItem {
    val id: String
    val label: String
    val size: TileSize
}

data class AppTile(
    override val id: String,
    override val label: String,
    override val size: TileSize,
    val packageName: String = "",
    val activityName: String = "",
    val accentOverrideHex: Long? = null
) : TileItem

data class TileFolder(
    override val id: String,
    override val label: String,
    override val size: TileSize = TileSize.MEDIUM,
    val children: List<AppTile>
) : TileItem

data class PlacedTile(
    val item: TileItem,
    val col: Int,
    val row: Int
)

object TileGridEngine {

    fun pack(tiles: List<TileItem>, columns: Int): List<PlacedTile> {
        require(columns >= 1) { "columns must be at least 1, was $columns" }
        if (tiles.isEmpty()) return emptyList()

        val occupied = mutableListOf<BooleanArray>()
        val placed = ArrayList<PlacedTile>(tiles.size)

        for (tile in tiles) {
            val spanCols = tile.size.colSpan.coerceAtMost(columns)
            val spanRows = tile.size.rowSpan

            var placedRow = -1
            var placedCol = -1
            var row = 0

            while (placedRow == -1) {
                ensureRows(occupied, row + spanRows, columns)
                for (col in 0..(columns - spanCols)) {
                    if (canFit(occupied, row, col, spanRows, spanCols)) {
                        placedRow = row
                        placedCol = col
                        break
                    }
                }
                if (placedRow == -1) {
                    row++
                }
            }

            markOccupied(occupied, placedRow, placedCol, spanRows, spanCols)
            placed.add(PlacedTile(item = tile, col = placedCol, row = placedRow))
        }

        return placed
    }

    fun createOrMergeFolder(
        tiles: List<TileItem>,
        draggedId: String,
        targetId: String
    ): List<TileItem> {
        if (draggedId == targetId) return tiles

        val dragged = tiles.firstOrNull { it.id == draggedId } ?: return tiles
        val target = tiles.firstOrNull { it.id == targetId } ?: return tiles

        val draggedChildren: List<AppTile> = when (dragged) {
            is AppTile -> listOf(dragged)
            is TileFolder -> dragged.children
        }

        val mergedFolder: TileFolder = when (target) {
            is TileFolder -> {
                val existingIds = target.children.mapTo(mutableSetOf()) { it.id }
                val additions = draggedChildren.filter { it.id !in existingIds }
                target.copy(children = target.children + additions)
            }

            is AppTile -> {
                val combined = (listOf(target) + draggedChildren).distinctBy { it.id }
                TileFolder(
                    id = "folder_${target.id}_${dragged.id}",
                    label = "Folder",
                    size = target.size,
                    children = combined
                )
            }
        }

        return tiles.mapNotNull { item ->
            when (item.id) {
                draggedId -> null
                targetId -> mergedFolder
                else -> item
            }
        }
    }

    private fun ensureRows(occupied: MutableList<BooleanArray>, requiredRows: Int, columns: Int) {
        while (occupied.size < requiredRows) {
            occupied.add(BooleanArray(columns))
        }
    }

    private fun canFit(
        occupied: List<BooleanArray>,
        startRow: Int,
        startCol: Int,
        spanRows: Int,
        spanCols: Int
    ): Boolean {
        for (r in startRow until (startRow + spanRows)) {
            val rowCells = occupied[r]
            for (c in startCol until (startCol + spanCols)) {
                if (rowCells[c]) return false
            }
        }
        return true
    }

    private fun markOccupied(
        occupied: MutableList<BooleanArray>,
        startRow: Int,
        startCol: Int,
        spanRows: Int,
        spanCols: Int
    ) {
        for (r in startRow until (startRow + spanRows)) {
            val rowCells = occupied[r]
            for (c in startCol until (startCol + spanCols)) {
                rowCells[c] = true
            }
        }
    }
}
