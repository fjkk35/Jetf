package com.example.jetfapp.viewmodel

import org.junit.Assert.assertEquals
import org.junit.Test

class UnpackingUiStateTest {
    @Test
    fun `selects the account region when it is a dropdown option`() {
        for (region in listOf("FTZ", "TACT")) {
            val state = UnpackingUiState().withDefaultDataType(region)
            assertEquals(region, state.selectedDataType)
        }
    }

    @Test
    fun `allows manual selection for missing or unsupported regions`() {
        for (region in listOf(null, "", "OTHER")) {
            val state = UnpackingUiState().withDefaultDataType(region)
            assertEquals("", state.selectedDataType)
        }
    }
}
