using Service.Data;
using Service.EnumTax;
using Service.Extensions;
using System;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using TelegramLibrary;

namespace Service.Services.Job.SeaTaxCheckJob
{
    public class SeaTaxCheckJobService
    {
        private const string TelegramGroupId = "A0008"; // 海快通知

        private readonly JetfDbContext _jetfDbContext;
        private readonly TelegramBot _telegramBot;

        /// <summary>初始化海快稅金檢核通知服務。</summary>
        public SeaTaxCheckJobService(JetfDbContext jetfDbContext, TelegramBot telegramBot)
        {
            _jetfDbContext = jetfDbContext;
            _telegramBot = telegramBot;
        }

        /// <summary>發送台灣當日的海快稅金檢核結果到「海快通知」群組。</summary>
        public async Task SendDailyReportAsync()
        {
            var date = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Taipei Standard Time").Date;
            var chatId = _telegramBot.GetChatId(TelegramGroupId);
            if (string.IsNullOrWhiteSpace(chatId))
                throw new InvalidOperationException($"未設定「海快通知」群組（{TelegramGroupId}）的 Telegram Chat ID。");

            var executionTimes = GetExecutionTimes(date);
            var message = FormatReport(date, executionTimes);
            var response = await _telegramBot.SendTextMessageAsync(chatId, message, "HTML");
            if (!response.Ok)
                throw new InvalidOperationException($"海快稅金檢核通知發送失敗：{response.Description}");
        }

        /// <summary>依日期查詢海運費用主檔，取得各來源的最後修改時間。</summary>
        private ILookup<string, DateTime?> GetExecutionTimes(DateTime date)
        {
            var dataDate = date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            return _jetfDbContext.FeeMasters.AsNoTracking()
                .Where(row => row.DataDate == dataDate && row.SourceType == "1")
                .GroupBy(row => row.Source)
                .Select(group => new { Source = group.Key, ExecutedAt = group.Max(row => row.ModiftyDate) })
                .ToLookup(row => row.Source, row => row.ExecutedAt);
        }

        /// <summary>列出連捷以外的作業區，並將執行時間靠左對齊。</summary>
        private static string FormatReport(DateTime date, ILookup<string, DateTime?> executionTimes)
        {
            const string blankDigits = "\u00A0\u00A0";
            const string fullWidthSpace = "\u3000";
            const string columnGap = fullWidthSpace + fullWidthSpace;
            const string emptyTime = blankDigits + fullWidthSpace + blankDigits + fullWidthSpace + blankDigits;

            // 每列在作業區前都保留四個全形和六個半形字元，讓兩欄在混合字型中對齊。
            var table = new StringBuilder("執行時間").Append(' ', 6).Append("作業區");
            var workAreas = Enum.GetValues(typeof(SeaTaxType)).Cast<SeaTaxType>()
                .Where(workArea => workArea != SeaTaxType.UNIJ);
            foreach (var workArea in workAreas)
            {
                var executionTime = executionTimes[workArea.ToString()].SingleOrDefault();
                var timeText = executionTime?.ToString("HH：mm：ss", CultureInfo.InvariantCulture) ?? emptyTime;
                table.Append('\n').Append(timeText).Append(columnGap).Append(workArea.ToDescription());
            }

            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "海快稅金檢核"
                + "\n<pre>" + WebUtility.HtmlEncode(table.ToString()) + "</pre>";
        }
    }
}
