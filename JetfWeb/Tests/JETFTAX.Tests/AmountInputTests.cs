using JETFTAX.Controllers;
using JETFTAX.Models.SeaClearanceFee;
using JETFTAX.Tests.Support;
using Service.Models;
using System.Collections.Specialized;
using System.Globalization;
using System.Reflection;
using System.Web.Mvc;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>會寫入金額的畫面：格式錯誤的金額必須提示，不可存成 0 或其他金額。</summary>
    public class AmountInputTests
    {
        private static readonly MethodInfo CreateFee = typeof(SeaClearanceFeeController).GetMethod(nameof(SeaClearanceFeeController.Create));
        private static readonly MethodInfo UpdateProcess = typeof(ShipmentInboundProcessController).GetMethod(nameof(ShipmentInboundProcessController.UpdateProcessType));
        private static readonly MethodInfo SaveStage = typeof(ShipmentInboundProcessStageController).GetMethod(nameof(ShipmentInboundProcessStageController.SaveProcess));

        // 沒有提供 Service，若未先擋下就會發生例外，不會寫入任何資料。
        [Theory]
        [InlineData("\"3.7\"")]
        [InlineData("\"3000000000\"")]
        [InlineData("\"1,000\"")]
        public void 報關費用格式錯誤時提示(string fee)
            => Assert.Equal("費用格式不正確，請輸入整數", Submit(new SeaClearanceFeeController(null, null), CreateFee, $"{{\"CustCode\":\"C1\",\"X2Fee\":{fee},\"G1Fee\":\"\"}}"));

        /// <summary>報關費用畫面以表單格式送出，不是 JSON。</summary>
        [Theory]
        [InlineData("3.7", false)]
        [InlineData("3000000000", false)]
        [InlineData("500", true)]
        [InlineData("", true)]
        public void 報關費用以表單送出時的檢查結果相同(string fee, bool valid)
        {
            var context = EmptyController.CreateContext(new FakeHttpContext(method: "POST", contentType: "application/x-www-form-urlencoded; charset=UTF-8"));
            var binding = new ModelBindingContext
            {
                ModelMetadata = ModelMetadataProviders.Current.GetMetadataForType(null, typeof(SeaClearanceFeeViewModel)),
                ValueProvider = new NameValueCollectionValueProvider(new NameValueCollection
                {
                    ["CustCode"] = "C1", ["X2Fee"] = fee, ["G1Fee"] = "", ["MoveWarehouseFee"] = "", ["TransferG1Fee"] = "", ["TransferWarehouseFee"] = ""
                }, CultureInfo.CurrentCulture)
            };

            var model = (SeaClearanceFeeViewModel)new DefaultModelBinder().BindModel(context, binding);

            Assert.Equal(valid, binding.ModelState.IsValid);
            Assert.Equal(valid && fee != "" ? 500 : (int?)null, model.X2Fee);
        }

        [Theory]
        [InlineData("3000000000")]
        [InlineData("\"3.7\"")]
        [InlineData("\"abc\"")]
        public void 貨件回倉金額格式錯誤時提示(string tax)
        {
            const string message = "資料格式不正確，請確認金額為整數";

            Assert.Equal(message, Submit(new ShipmentInboundProcessController(null, null, null), UpdateProcess, $"{{\"Id\":1,\"ProcessType\":2,\"Tax\":{tax}}}"));
            Assert.Equal(message, Submit(new ShipmentInboundProcessStageController(null, null), SaveStage, $"{{\"ProcessType\":2,\"Tax\":{tax}}}"));
        }

        [Fact]
        public void 沒有填寫的欄位不算格式錯誤()
        {
            AssertValid(CreateFee, "{\"CustCode\":\"C1\",\"X2Fee\":\"\",\"G1Fee\":\"500\",\"MoveWarehouseFee\":\"\",\"TransferG1Fee\":\"\",\"TransferWarehouseFee\":\"\"}");
            AssertValid(UpdateProcess, "{\"Id\":1,\"ProcessType\":2,\"ProcessTransNo\":null,\"ProcessImporter\":\"\",\"Tax\":0,\"Ccfee\":0,\"Cod\":120,\"FreightPayerNo\":\"\",\"FreightFee\":0,\"Fee\":30,\"PickupTime\":null}");
            AssertValid(SaveStage, "{\"Id\":null,\"TrackingNo\":\"A1\",\"ProcessType\":null,\"ProcessTransNo\":null,\"Tax\":null,\"CcFee\":null,\"Cod\":null,\"FreightPayerNo\":\"\",\"FreightFee\":0,\"Fee\":0,\"PickupTime\":null}");
        }

        private static string Submit(Controller controller, MethodInfo action, string json)
        {
            var values = JsonRequest.Bind(action, json, out var state);
            controller.ModelState.Merge(state);
            var result = (JsonResult)action.Invoke(controller, new[] { values[action.GetParameters()[0].Name] });
            var response = (ResponseModel)result.Data;
            Assert.NotEqual("success", response.status);
            return response.msg;
        }

        private static void AssertValid(MethodInfo action, string json)
        {
            JsonRequest.Bind(action, json, out var state);
            Assert.True(state.IsValid);
        }
    }
}
