using System;
using System.Collections.Generic;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// 個資欄位清單。查詢結果的 SELECT 清單用到這些欄位時，資料不提供給 AI，只直接顯示給使用者。
    /// 依欄位名稱比對，不分資料表與大小寫；新增含個資的資料表時要把欄位名稱補進來。
    /// </summary>
    public static class AiPersonalData
    {
        private static readonly HashSet<string> Columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // 姓名、證號
            "RECIPIENT", "RECIPIENT2", "RECIPIENTID", "RECIPIENTID2", "RECID",
            "TAX_PAYER", "TAX_RECID", "TAXPAYER", "TAXPAYER_ID",
            "IMPORTER", "IMPORTER_S", "IMPORTER_ID", "IMPORTER_ID_S", "Importer_Name",
            "OrderImporter", "OrderImporterId", "OriginalImporter", "OriginalImporterId", "ProcessImporter",
            "CorrectImporterName", "CorrectImporterId", "TaxRecId",
            "E_IMPORTER", "E_IMPORTER_ID", "O_IMPORTER", "O_IMPORTER_ID", "CHECK_IMPORTER", "CHECK_IMPORTER_ID",
            "CONSIGNEE_NAME", "CONSIGNEE_ID", "ConsigneeName", "Consignment_Consignee_Name", "GoodsShipment_Consignee_Name",
            "RECEIVER", "RECEIVER_S", "RECEIVER_ID", "RECEIVER_ID_S", "RECEIVER_NAME", "RECEIVER_CERT_ID", "REC_NAME",
            "SENDER", "SENDER_NAME", "EXPORTER", "ReturnerName", "ReceiverName",
            "CName", "CTaxNo", "SName", "CORRECT_ID", "CORRECT_Name",
            "ContactPerson", "CUST_CONTACT", "RESPERSON", "RepresentativePerson_Name", "ContactChangeData",

            // 電話
            "RECPHONE", "F_RECPHONE", "IM_PHONENO", "IM_PHONENO_S", "E_IM_PHONENO", "O_IM_PHONENO",
            "O_IM_PHONENO_FORMAT", "O_IM_PHONENO_FORMAT2", "CHECK_IM_PHONENO", "PR_IMPHONENO", "FIX_PHONENO",
            "ImporterPhone", "ProcessImporterPhone", "CorrectImporterPhone", "CONSIGNEE_PHONE", "ConsigneePhone",
            "RECEIVER_PHONE", "RECEIVER_PHONE_S", "RECEIVER_MOBILE", "RECEIVER_TEL", "REC_PHONE", "SEND_PHONE",
            "DECLARANT_MOBILE", "DECLARANT_PHONE", "HANDLER_PHONE", "MOBILE_PHONE", "TELEPHONE", "PHONE", "TEL",
            "CTel", "ERTEL1", "ERTEL2", "ETTEL1", "ETTEL2", "TD_TEL", "ReturnerPhone", "ReceiverPhone",

            // 地址
            "RECADDRESS", "F_RECADDRESS", "IM_ADD", "IM_ADD_S", "EX_ADD", "EX_ADD_S", "FIX_ADD",
            "ImporterAddr", "ImporterAddress", "ProcessImporterAddr", "ConsigneeAddress",
            "Consignment_Consignee_Address_Line", "GoodsShipment_Consignee_Address_Line", "Importer_Address_Line",
            "RECEIVER_ADDRESS", "RECEIVER_ADDRESS_S", "REC_ADD", "Address", "CAddr", "SAddr", "ERADDR", "ETADDR", "TD_ADDR",
            "ReturnerAddr", "ReceiverAddr",

            // 含收件人姓名、電話、地址的傳送紀錄，例如新遞傳送新竹物流紀錄
            "RequestJson", "ResponseJson",

            // 海快後段報關的編輯紀錄，舊值、新值可能是申報人姓名、證號或聯絡資料
            "OldValue", "NewValue",

            // LINE 使用者的名稱、大頭照與識別碼
            "DisplayName", "PictureUrl", "LineUserId"

            // Email 依公司認定不屬於個資，不列入。
        };

        /// <summary>
        /// 判斷欄位名稱是否為個資欄位。
        /// </summary>
        public static bool IsPersonalColumn(string columnName)
        {
            return !string.IsNullOrEmpty(columnName) && Columns.Contains(columnName);
        }
    }
}
