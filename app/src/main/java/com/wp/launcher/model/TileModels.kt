package com.wp.launcher.model

import kotlinx.serialization.Serializable

@Serializable
enum class TileSize(val cols: Int, val rows: Int) {
    SMALL(1, 1),
    MEDIUM(2, 2),
    WIDE(4, 2)
}

@Serializable
enum class TileKind {
    APP,
    PHONE,
    PEOPLE,
    SETTINGS,
    CLOCK,
    WEATHER
}

@Serializable
data class TileItem(
    val id: String,
    val label: String,
    val kind: TileKind,
    val packageName: String? = null,
    val size: TileSize = TileSize.MEDIUM,
    val col: Int = 0,
    val row: Int = 0
)
