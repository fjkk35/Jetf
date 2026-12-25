using System;
using System.Data;

namespace Service.Tests.Support
{
    /// <summary>報表查詢結果的範例資料。名稱與服務的查詢方法相同，不含真實資料。</summary>
    internal static class ReportSamples
    {
        private const string Amounts = " TOTAL_BAG_NUMBER:int TOTAL_COUNT:int TOTAL_CCFEE:int TOTAL_TAX_N:int TOTAL_TAX_Y:int TOTAL_TAX_C:int TOTAL_PIECE:int TOTAL_GW:decimal";

        private const string Status = "DATADATE I_DATA_TYPE MAINNUMBER DESPATCH_NO DESPATCH_NAME TRANS_NO TRANS_NAME INCLUDE_TAX TOTAL_FEE:int TOTAL_OUT_BAG_NUMBER:int " +
            "TOTAL_OUT_PIECE:int TOTAL_PIECE_C3:int TOTAL_GW_PIECE_All" + Amounts;

        private const string Arrival = "DATADATE DATA_TYPE MAINNUMBER CONT_NO DESPATCH_NO DESPATCH_NAME TRANS_NO TRANS_NAME INCLUDE_TAX TOTAL_FEE2:int TOTAL_IN_TIME_PIECE:int TOTAL_IN_TIME_GW:decimal " +
            "TOTAL_PIECE_HCT:int TOTAL_PIECE_JETF:int TOTAL_PIECE_WHS:int TOTAL_PIECE_CAR:int TOTAL_PIECE_OTH:int TOTAL_CC:decimal TOTAL_TARIFF:decimal" + Amounts;

        private const string Daily = "TRAN_TYPE DATA_TYPE DESPATCH_NAME TOTAL_CC:decimal TOTAL_CCAdd:decimal TOTAL_FEE2:int TOTAL_FEE2Add:int TOTAL_TARIFF:decimal TOTAL_TARIFFAdd:decimal " +
            "TOTAL_TAX_NAdd:int TOTAL_TAX_YAdd:int TOTAL_CCFEEAdd:int TOTAL_GWAdd:decimal TOTAL_BAG_NUMBERAdd:int TOTAL_COUNTAdd:int" + Amounts;

        /// <summary>建立指定查詢的結果；最後一筆的數值留空，並包含沒有客戶或倉儲的資料。</summary>
        public static DataTable Table(string query)
        {
            switch (query)
            {
                case "IncomeReport_Details":
                    return Tables.Sample("DATADATE TRAN_TYPE DATA_TYPE DESPATCH_NO DESPATCH_NAME TRANS_NO TRANS_NAME INCLUDE_TAX TARIFF:decimal CC:decimal TOTAL_CC:decimal TOTAL_FEE:int " +
                        "TOTAL_FEE2:decimal TOTAL_TAX:int TOTAL_CCFEE:int TOTAL_GW:decimal TOTAL_BAG_NUMBER:int TOTAL_COUNT:int", 5, Group);
                case "IncomeReport_Day":
                case "IncomeReport_Day2":
                    return Tables.Sample(Daily, 5, Group);
                case "IncomeETAReport":
                case "IncomeETAReport_Type":
                case "IncomeETAReport_Day":
                case "IncomeETAReport_Day2":
                    return Tables.Sample(Arrival, 5, Group);
                case "IncomeDetailsReport:SEA":
                case "IncomeDetails:SEA":
                    return Tables.Sample($"{Status} TOTAL_CC:decimal TOTAL_TARIFF:decimal", 5, Group);
                case "IncomeDetailsReport:ETL":
                case "IncomeDetails:ETL":
                    return Tables.Sample($"{Status} TOTAL_CC:int TOTAL_TARIFF:int", 5, Group);
                case "GetOrder_Cargo_Manifest":
                    return Tables.Sample("MawbNo To Broker Date BillingCode Tel Fax FlightNo TotalCnt TotalGrossWeight ItemNo MasterBagNo Ctn GrossWeight Description DeclaredTo Remark Manifest_CrtDateTime", 4, (row, seed) =>
                    {
                        row["MawbNo"] = seed == 4 ? "" : seed < 3 ? "M1" : "M2";
                        if (seed != 2) (row["Ctn"], row["GrossWeight"], row["Manifest_CrtDateTime"]) = ($"{seed}", $"{seed}.5", $"2026/1/{seed} 08:30:00");
                        // 第二筆的件數與重量不是數字，沒有建立時間。
                        if (seed % 2 == 0) row["Manifest_CrtDateTime"] = "";
                    });
                case "GetB6F_Unpacking_Upload":
                    return Tables.Sample("FLIGHTDATE CUSTOMER FLIGHTNUMBER MAINNUMBER BAGNO TRACKINGNO REMARK SCAN_UPLOAD_TIME:date SCAN_UPLOAD_TIME2:date SCAN_UPLOAD_OPE SCAN_UPLOAD_OPE2 ZZZA_UPLOAD_TIME:date", 3,
                        (row, seed) => Clear(row, seed == 3, "SCAN_UPLOAD_TIME", "SCAN_UPLOAD_TIME2", "ZZZA_UPLOAD_TIME"));
                case "GetB6F_Sea_Unpacking_Upload":
                    return Tables.Sample("DATATYPE MAINNUMBER TRACKINGNO PDTMESSAGE SCAN_UPLOAD_OPE SCAN_UPLOAD_TIME:date", 3, (row, seed) => Clear(row, seed == 3, "SCAN_UPLOAD_TIME"));
                case "GetPdtUnpacking":
                    return Tables.Sample("DataType BagNo TrackingNo UploadOpe UploadTime:date", 3, (row, seed) => Clear(row, seed == 3, "UploadTime"));
                case "GetScanCargoDetailsPdf":
                    // 第一家超過一頁 100 筆，另有沒有派件公司的資料。
                    return Tables.Sample("TransName CarNo Data FIELD_X", 105, (row, seed) =>
                    {
                        row["TransName"] = seed > 104 ? null : seed > 102 ? "乙物流" : "甲物流";
                        row["CarNo"] = "CAR-1";
                    });
                case "ScanCargo":
                case "ScanCargoExclude":
                    return Tables.Sample("TransName DESPATCHNAME Data FIELD_X TRACKINGNO ArrivalTime:date", 4, (row, seed) =>
                    {
                        (row["TransName"], row["DESPATCHNAME"]) = (seed == 1 ? "乙物流" : "甲物流", seed % 2 == 0 ? "客戶二" : "客戶一");
                        Clear(row, seed == 4, "ArrivalTime");
                    });
                case "GetClearanceInfoScanCargoDetails":
                    return Tables.Create("MAIN_NUMBER Data SIGN_OUT_TIME:date BAG_NUMBER MERGE_NUMBER TransName DESPATCHNAME",
                        new object[] { "M1", "D1", new DateTime(2026, 1, 2), "B1", "G1", "甲物流", "客戶一" },
                        new object[] { "M1", null, new DateTime(2026, 1, 2), "B2", "G2", "甲物流", "客戶一" },
                        new object[] { "M1", null, new DateTime(2026, 1, 2), "B3", "G3", "甲物流", "客戶一" },
                        new object[] { "M1", null, new DateTime(2026, 1, 2), "B4", "G4", "甲物流", "客戶一" },
                        new object[] { "M1", null, new DateTime(2026, 1, 2), "B4", "G5", "甲物流", "客戶一" },
                        new object[] { "M1", null, null, "B5", "G6", "甲物流", "客戶一" },
                        new object[] { "M2", "D2", null, "B6", "G7", "甲物流", "客戶二" },
                        new object[] { "M3", null, new DateTime(2026, 1, 2), "B7", "G8", "乙物流", "客戶二" });
                case "GetClearanceInfoScanCargoCustomer":
                    return Tables.Create("MAIN_NUMBER DESPATCHNAME", new object[] { "M1", "客戶一" }, new object[] { "M1", "客戶二" }, new object[] { "M2", "客戶二" });
                case "GetBatchSearchCargo2":
                    return Tables.Sample("EXPRESS_NO TrackingNo ORDER_NO", 3, (row, seed) => { if (seed == 2) row["EXPRESS_NO"] = " "; });
                case "GetEtlBagNo":
                    return Tables.Sample("BAGNO MAINNUMBER TRACKINGNO", 3);
                case "GetInvoiceWork":
                    return Tables.Sample("Seq InvoiceNo InvoiceDate Amount:int Tax:int TotalAmount:int VATNo VATTitle Email ProductName TrackingNo", 2);
                case "GetCainiaoTaxEdit":
                    return Tables.Sample("TrackingNo TAX_PAYMENT TRANS_TAXPAYMENT", 3);
                case "SeaModifyGReport":
                    return Tables.Sample("TAX1 TAX2:int CCFEE:int COD:int FEE:int TO_DLV_COD:int MEMO MODIFY_DATADATE DATADATE SOURCE CUST_NAME TRACKINGNO DLV_INV RECIPIENT RECPHONE COMBINE TYPE DLV_COM INCLUDE_TAX", 4, (row, seed) =>
                    {
                        row["TAX1"] = seed == 1 ? "非數字" : $"{seed}00";
                        (row["COMBINE"], row["TYPE"], row["INCLUDE_TAX"]) = (seed == 1 ? "Y" : "N", seed < 3 ? "G" : "X", "NYDC".Substring(seed - 1, 1));
                    });
                case "SeaModifyReport":
                    return Tables.Sample("TAX_AMOUNT MODIFY_DATADATE DATA_TYPE MAIN_NUMBER BAG_NUMBER MERGE_NUMBER TAX_NUMBER JETF_SERIAL", 3, (row, seed) => row["TAX_AMOUNT"] = seed == 3 ? "" : $"{seed}00");
                default:
                    throw new ArgumentOutOfRangeException(nameof(query), query, null);
            }
        }

        private static void Group(DataRow row, int seed)
        {
            foreach (DataColumn column in row.Table.Columns)
            {
                if (seed == 5 && column.DataType != typeof(string)) row[column] = DBNull.Value;
                else if (column.ColumnName == "DATADATE") row[column] = seed < 3 ? "20260101" : "20260102";
                else if (column.ColumnName == "TRAN_TYPE") row[column] = seed % 2 == 0 ? "進口海快" : "進口空快";
                else if (column.ColumnName.EndsWith("DATA_TYPE", StringComparison.Ordinal)) row[column] = seed == 4 ? null : seed < 3 ? "倉儲一" : "倉儲二";
                else if (column.ColumnName == "DESPATCH_NAME") row[column] = seed == 3 ? null : seed % 2 == 0 ? "客戶二" : "客戶一";
                else if (column.ColumnName == "TOTAL_GW_PIECE_All") row[column] = $"{seed}00.5,{seed}0";
                else if (column.ColumnName == "INCLUDE_TAX") row[column] = "NYDCN".Substring(seed - 1, 1);
            }
        }

        private static void Clear(DataRow row, bool clear, params string[] columns)
        {
            if (!clear) return;
            foreach (var column in columns) row[column] = DBNull.Value;
        }
    }
}
