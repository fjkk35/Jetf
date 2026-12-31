using Service.Data;
using Service.Models.CptTradeVan;
using Service.Models.SeaClearanceCreate;
using Service.Services.SeaClearance;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using Xunit;

namespace Service.Tests.Clearance
{
    /// <summary>海快後段報關的期限、滯報費與進出倉時間更新條件。</summary>
    public class SeaClearanceRuleTests
    {
        [Theory]
        [InlineData("2026-01-16", "X2", 0)]
        [InlineData("2026-01-19", "X2", 600)]
        [InlineData("2026-01-14", "X2", -400)]
        [InlineData("2026-01-19", "轉移倉", 0)]
        [InlineData("2026-01-19", "轉G1", 0)]
        public void 進口日十五天後每日滯報費二百元(string declaredDate, string postEntry, int expected)
        {
            var detail = Detail(postEntry);
            detail.ImportDate = "20260101";
            detail.ProDateTime = DateTime.Parse(declaredDate);

            Target.Call<SeaClearanceService>("CalculateDeadlines", detail);

            Assert.Equal(expected, detail.LateDeclarationFee);
            Assert.Equal(new DateTime(2026, 1, 6), detail.CustomerDeadline);
            Assert.Equal(new DateTime(2026, 1, 16), detail.ProDateTimeDeadline);
            Assert.Equal(new DateTime(2026, 4, 1), detail.CloseDate);
        }

        [Fact]
        public void 進口日格式錯誤時不計算期限()
        {
            var detail = Detail("X2");
            detail.ImportDate = "2026-01-01";

            Target.Call<SeaClearanceService>("CalculateDeadlines", detail);

            Assert.Null(detail.CustomerDeadline);
            Assert.Equal(0, detail.LateDeclarationFee);
        }

        [Theory]
        [InlineData("X2", true)]
        [InlineData(" g1 ", true)]
        [InlineData("轉G1", true)]
        [InlineData("移倉", false)]
        [InlineData("", false)]
        public void 特定報關方式才可更新進出倉時間(string postEntry, bool expected) =>
            Assert.Equal(expected, Target.Call<SeaClearanceService>("CanUpdateSignInOutTime", Detail(postEntry)));

        [Fact]
        public void 進出倉時間都有值或缺少單號時不可更新()
        {
            var completed = Detail("X2");
            completed.SignInTime = completed.SignOutTime = new DateTime(2026, 1, 1);
            var missing = Detail("X2");
            missing.TrackingNo = null;
            var partial = Detail("X2");
            partial.SignInTime = new DateTime(2026, 1, 1);

            Assert.Equal(false, Target.Call<SeaClearanceService>("CanUpdateSignInOutTime", completed));
            Assert.Equal(false, Target.Call<SeaClearanceService>("CanUpdateSignInOutTime", missing));
            Assert.Equal(true, Target.Call<SeaClearanceService>("CanUpdateSignInOutTime", partial));
        }

        [Theory]
        [InlineData(null, "An error occurred while sending the request.", "關貿查詢失敗，請稍後重新查詢")]
        [InlineData(null, null, "關貿查詢失敗，請稍後重新查詢")]
        [InlineData("fail", "查無資料", "查無艙單到港日")]
        [InlineData("ok", "查詢成功", "查無艙單到港日")]
        public void 沒有艙單到港日時區分查詢失敗與查無資料(string status, string message, string expected) =>
            Assert.Equal(expected, SeaClearanceService.GetNoImportDateMessage(new Gb326Model { Status = status, Msg = message }));

        [Theory]
        [InlineData(null, "備註內容不可為空")]
        [InlineData(" \n ", "備註內容不可為空")]
        [InlineData("聯繫客戶", null)]
        public void 備註不可空白(string remark, string expected) => Assert.Equal(expected, SeaClearanceService.GetRemarkError(remark));

        [Fact]
        public void 備註最多兩百字且不計前後空白()
        {
            Assert.Null(SeaClearanceService.GetRemarkError($" {new string('字', 200)}\n"));
            Assert.Equal("備註最多 200 字，目前 201 字", SeaClearanceService.GetRemarkError(new string('字', 201)));
        }

        [Fact]
        public void 簽審類別依排序合併名稱()
        {
            SeaClearanceDetailApprovalCategoryEntity Row(int detailId, int categoryId) =>
                new SeaClearanceDetailApprovalCategoryEntity { SeaClearanceDetailId = detailId, ApprovalCategoryId = categoryId };
            var categories = new List<ApprovalCategoryEntity>
            {
                new ApprovalCategoryEntity { Id = 1, CategoryName = "乙", Sort = 2 },
                new ApprovalCategoryEntity { Id = 2, CategoryName = "甲", Sort = 1 }
            };

            // 明細 12 的類別已不存在，不列出。
            var names = SeaClearanceService.JoinApprovalCategoryNames(
                new List<SeaClearanceDetailApprovalCategoryEntity> { Row(10, 1), Row(10, 2), Row(11, 1), Row(12, 9) }, categories);

            Assert.Equal(new Dictionary<int, string> { [10] = "甲, 乙", [11] = "乙" }, names);
            Assert.Empty(SeaClearanceService.JoinApprovalCategoryNames(new List<SeaClearanceDetailApprovalCategoryEntity>(), categories));
        }

        private static SeaClearanceDetailQueryModel Detail(string postEntry) => new SeaClearanceDetailQueryModel
        {
            MainNumber = "M1", TrackingNo = "T1",
            SeaOrderOriginals = new List<SeaOrderOriginalModel> { new SeaOrderOriginalModel { Post_Entry = postEntry, Gw = 1 } }
        };
    }
}
