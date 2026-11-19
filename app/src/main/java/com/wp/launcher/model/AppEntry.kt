package com.wp.launcher.model

data class AppEntry(
    val label: String,
    val packageName: String,
    val activityName: String,
    val isSystemIntegrated: Boolean = false
)
