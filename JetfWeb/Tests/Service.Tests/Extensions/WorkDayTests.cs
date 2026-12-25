using Service.EnumTax;
using Service.Helpers;
using Service.Services.WorkDay;
using Service.Tests.Support;
using System;
using Xunit;

namespace Service.Tests.Extensions
{
    /// <summary>工作天與海快最後傳輸日計算。2026-01-02 為星期五。</summary>
    public class WorkDayTests
    {
        private static readonly DateTime Friday = new DateTime(2026, 1, 2);
        private static readonly DateTime[] None = Array.Empty<DateTime>();
        private readonly WorkDayService _service = new WorkDayService(TestDatabase.Jetf(), TestDatabase.DataCenter());

        [Fact]
        public void 週末預設為假日且可由設定覆寫()
        {
            var saturday = Friday.AddDays(1);

            Assert.Equal(DateType.WorkDay, _service.GetDateType(Friday, None, None));
            Assert.Equal(DateType.Holiday, _service.GetDateType(saturday, None, None));
            Assert.Equal(DateType.WorkDay, _service.GetDateType(saturday, new[] { saturday }, None));
            Assert.Equal(DateType.Holiday, _service.GetDateType(Friday, None, new[] { Friday }));
        }

        [Fact]
        public void 工作天計算跳過週末假日並計入補班日()
        {
            var saturday = Friday.AddDays(1);
            var monday = Friday.AddDays(3);

            Assert.Equal(monday, _service.AddWorkDays(None, None, Friday, 1));
            Assert.Equal(monday.AddDays(1), _service.AddWorkDays(None, new[] { monday }, Friday, 1));
            Assert.Equal(saturday, _service.AddWorkDays(new[] { saturday }, None, Friday, 1));
            Assert.Equal(Friday, _service.AddWorkDays(None, None, Friday, 0));
        }

        [Theory]
        [InlineData("郵聯", 3)]
        [InlineData("華揚(眾信)", 7)]
        [InlineData("其他業者", 6)]
        [InlineData(null, 6)]
        public void 最後傳輸日依清關業者計算(string broker, int expectedDays)
        {
            var result = SeaLastTransmitDateHelper.GetLastTransmitDate(_service, None, None, broker, Friday);
            Assert.Equal(Friday.AddDays(expectedDays), result);
        }
    }
}
