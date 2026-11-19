package com.wp.launcher.ui.theme

import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class WallpaperDecoderTest {

    @Test
    fun `calculateInSampleSize downsamples large 48MP photos to safe bounds`() {
        val sample = calculateInSampleSize(rawWidth = 6000, rawHeight = 8000, reqWidth = 1080, reqHeight = 1920)
        assertTrue("Expected sample size >= 4, got $sample", sample >= 4)
    }

    @Test
    fun `calculateInSampleSize keeps 1 for already small images`() {
        val sample = calculateInSampleSize(rawWidth = 720, rawHeight = 1280, reqWidth = 1080, reqHeight = 1920)
        assertEquals(1, sample)
    }
}
