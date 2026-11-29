package com.example.jetfapp.data.model

import com.google.gson.annotations.SerializedName

abstract class ApiResponse<T> {
    @SerializedName("isSuccess") val isSuccess: Boolean = false
    @SerializedName("code") val code: Int = 0
    @SerializedName("message") val message: String = ""
    @SerializedName("errorCode") val errorCode: String = ""
    @SerializedName("timestamp") val timestamp: String = ""
    abstract val data: T
}

class ApiEnvelope<T>(@SerializedName("data") override val data: T) : ApiResponse<T>()

data class ApiErrorEnvelope(
    @SerializedName("message") val message: String? = null,
    @SerializedName("errorCode") val errorCode: String? = null,
    @SerializedName("code") val code: Int? = null
)

sealed class ApiResult<out T> {
    data class Success<T>(val data: T, val message: String) : ApiResult<T>()

    data class Failure(
        val message: String,
        val errorCode: String? = null,
        val code: Int? = null
    ) : ApiResult<Nothing>()
}

data class AppConfig(
    val baseUrl: String,
    val hmacKey: String,
    val scanIntentAction: String = "android.intent.action.SCANRESULT",
    val scanDataKeys: List<String> = listOf("SCAN_BARCODE_1", "barcode_string", "decode_data")
) {
    val hasBaseUrl: Boolean
        get() = baseUrl.isNotBlank()

    val hasHmacKey: Boolean
        get() = hmacKey.isNotBlank()
}

data class VersionCheckData(
    @SerializedName("latestVersionCode") val latestVersionCode: String,
    @SerializedName("apkUrl") val apkUrl: String,
    @SerializedName("forceUpdate") val forceUpdate: Boolean,
    @SerializedName("message") val message: String
)

data class SourceType(
    @SerializedName("id") val id: Int,
    @SerializedName("sourceType") val sourceType: String
)

data class ExceptionReason(
    @SerializedName("id") val id: Int,
    @SerializedName("reason") val reason: String
)

data class LoginRequest(
    @SerializedName("account") val account: String,
    @SerializedName("versionCode") val versionCode: String
)

data class LoginData(val accountExists: Boolean, val pdtDataType: String?)

class LoginResponse(
    @SerializedName("data") private val accountExists: Boolean,
    @SerializedName("pdtDataType") private val pdtDataType: String?
) : ApiResponse<LoginData>() {
    override val data: LoginData get() = LoginData(accountExists, pdtDataType)
}

data class TrackingCheckRequest(
    @SerializedName("trackingNo") val trackingNo: String,
    @SerializedName("sourceType") val sourceType: Int
)

data class ShipmentInboundRequest(
    @SerializedName("inboundDate") val inboundDate: String,
    @SerializedName("trackingNo") val trackingNo: String,
    @SerializedName("seqNo") val seqNo: String,
    @SerializedName("locationCode") val locationCode: String,
    @SerializedName("sourceType") val sourceType: Int?,
    @SerializedName("returnTrackingNo") val returnTrackingNo: String,
    @SerializedName("size") val size: String,
    @SerializedName("uploadOpe") val uploadOpe: String
)

data class ShipmentInboundExceptionRequest(
    @SerializedName("seqNo") val seqNo: String,
    @SerializedName("exceptionReasonId") val exceptionReasonId: Int,
    @SerializedName("photo") val photo: String,
    @SerializedName("uploadOpe") val uploadOpe: String
)

data class UpdateLocationCodeRequest(
    @SerializedName("seqNo") val seqNo: String,
    @SerializedName("locationCode") val locationCode: String,
    @SerializedName("editUser") val editUser: String
)

data class GetBatchLocationUpdateCountRequest(
    @SerializedName("oldLocationCode") val oldLocationCode: String,
    @SerializedName("newLocationCode") val newLocationCode: String
)

data class BatchUpdateLocationCodeRequest(
    @SerializedName("oldLocationCode") val oldLocationCode: String,
    @SerializedName("newLocationCode") val newLocationCode: String,
    @SerializedName("editUser") val editUser: String
)

data class UnpackingBagNoRequest(
    @SerializedName("dataType") val dataType: String,
    @SerializedName("bagNo") val bagNo: String,
    @SerializedName("uploadOpe") val uploadOpe: String
)

data class UnpackingTrackingNoRequest(
    @SerializedName("dataType") val dataType: String,
    @SerializedName("bagNo") val bagNo: String,
    @SerializedName("trackingNo") val trackingNo: String,
    @SerializedName("uploadOpe") val uploadOpe: String
)

data class UnpackingPendingRequest(
    @SerializedName("dataType") val dataType: String,
    @SerializedName("bagNo") val bagNo: String,
    @SerializedName("uploadOpe") val uploadOpe: String
)

data class UnpackingBagResult(
    @SerializedName("needUnpacking") val needUnpacking: Boolean,
    @SerializedName("pendingTrackingNos") val pendingTrackingNos: List<String>?
)

data class UnpackingTrackingResult(
    @SerializedName("isUnpackTarget") val isUnpackTarget: Boolean,
    @SerializedName("resultMessage") val resultMessage: String?
)
