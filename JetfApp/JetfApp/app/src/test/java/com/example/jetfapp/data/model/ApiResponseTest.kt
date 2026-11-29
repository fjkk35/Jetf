package com.example.jetfapp.data.model

import com.google.gson.Gson
import com.google.gson.reflect.TypeToken
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class ApiResponseTest {
    private val gson = Gson()

    @Test
    fun `login reads account status and optional region independently`() {
        fun login(json: String) = gson.fromJson(json, LoginResponse::class.java)

        val configured = login("""{"isSuccess":true,"data":true,"pdtDataType":"TACT"}""")
        assertTrue(configured.isSuccess)
        assertEquals(LoginData(true, "TACT"), configured.data)
        assertEquals(LoginData(true, null), login("""{"data":true,"pdtDataType":null}""").data)
        assertEquals(LoginData(false, null), login("""{"data":false}""").data)
    }

    @Test
    fun `standard response still reads the typed data and status fields`() {
        val type = object : TypeToken<ApiEnvelope<List<String>>>() {}.type
        val response = gson.fromJson<ApiEnvelope<List<String>>>(
            """{"isSuccess":true,"code":200,"message":"OK","data":["FTZ"]}""", type
        )
        assertTrue(response.isSuccess)
        assertEquals(200, response.code)
        assertEquals("OK", response.message)
        assertEquals(listOf("FTZ"), response.data)
    }
}
