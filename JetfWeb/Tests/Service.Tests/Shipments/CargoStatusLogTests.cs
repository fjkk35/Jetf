using Service.Services;
using System;
using Xunit;

namespace Service.Tests.Shipments
{
    /// <summary>貨況相關的查詢紀錄內容。</summary>
    public sealed class CargoStatusLogTests
    {
        [Fact]
        public void 紀錄包含號碼種類帳號與固定格式的時間()
        {
            var model = CargoStatusLogService.CreateModel("T1", CargoStatusLogService.TaxPdf, "tester", "127.0.0.1", new DateTime(2026, 1, 2, 3, 4, 5));

            Assert.Equal(("T1", "稅單查詢", "tester", "127.0.0.1", "2026-01-02 03:04:05"), (model.Dlv_Inv, model.Remark, model.User_Id, model.User_Ip, model.Search_Time));
        }

        /// <summary>畫面依「貨況查詢」讀取紀錄，既有資料也使用這些文字，不可任意更改。</summary>
        [Fact]
        public void 查詢種類的文字固定()
        {
            Assert.Equal(("貨況查詢", "稅單查詢", "簽收單查詢"), (CargoStatusLogService.CargoSearch, CargoStatusLogService.TaxPdf, CargoStatusLogService.SignReceipt));
        }
    }
}
