using NLog;
using Dapper;
using Service.EnumTax;
using Service.Models;
using Service.Models.SeaClearance;
using Service.Services.SeaClearanceDetailEditHistory;
using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.Linq;

namespace Service.Services.SeaClearance
{
    public partial class SeaClearanceService
    {
        /// <summary>
        /// 備註字數上限，與資料表 SeaClearanceRemark.Remark 的長度相同。
        /// </summary>
        private const int RemarkMaxLength = 200;

        /// <summary>
        /// 檢查備註內容，前後空白不計入字數。
        /// </summary>
        /// <param name="remark">畫面輸入的備註。</param>
        /// <returns>錯誤訊息，可以儲存時回傳 null。</returns>
        internal static string GetRemarkError(string remark)
        {
            if (string.IsNullOrWhiteSpace(remark))
            {
                return "備註內容不可為空";
            }

            var length = remark.Trim().Length;
            return length > RemarkMaxLength
                ? $"備註最多 {RemarkMaxLength} 字，目前 {length} 字"
                : null;
        }

        /// <summary>
        /// 新增海運通關備註
        /// </summary>
        /// <param name="seaClearanceDetailId"></param>
        /// <param name="remark"></param>
        /// <param name="userId"></param>
        /// <returns></returns>
        public ResponseModel AddSeaClearanceRemark(int seaClearanceDetailId, string remark)
        {
            var error = GetRemarkError(remark);
            if (error != null)
            {
                return new ResponseModel(error);
            }

            conn.Open();
            using (var transaction = conn.BeginTransaction())
            {
                try
                {
                    var insertSql = @"
                        INSERT INTO jetf.dbo.SeaClearanceRemark 
                        (SeaClearanceDetailId, Remark, CrtUser, CreateTime)
                        VALUES (@SeaClearanceDetailId, @Remark, @CrtUser, @CreateTime);
                        SELECT CAST(SCOPE_IDENTITY() as int);
                    ";

                    var id = conn.QuerySingle<int>(insertSql, new
                    {
                        SeaClearanceDetailId = seaClearanceDetailId,
                        Remark = remark.Trim(),
                        CrtUser = _currentUser.UserId,
                        CreateTime = DateTime.Now
                    }, transaction);

                    //編輯紀錄
                    _editHistoryService.RecordEdit(
                       transaction,
                       conn,
                       seaClearanceDetailId,
                       SeaClearanceEditField.Remark,
                       remark.Trim(),
                       ""
                    );

                    transaction.Commit();
                    return new ResponseModel { ReturnObject = id };
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "新增海運通關備註時發生錯誤");
                    transaction.Rollback();
                    return new ResponseModel(ex.Message);
                }
                finally
                {
                    conn.Close();
                }
            }
        }

        /// <summary>
        /// 取得海運通關的所有備註
        /// </summary>
        /// <param name="seaClearanceDetailId"></param>
        /// <returns></returns>
        public List<SeaClearanceRemarkModel> GetSeaClearanceRemarks(int seaClearanceDetailId)
        {
            var sql = @"
                SELECT 
                    Id,
                    SeaClearanceDetailId,
                    Remark,
                    CrtUser,
                    CreateTime
                FROM jetf.dbo.SeaClearanceRemark
                WHERE SeaClearanceDetailId = @SeaClearanceDetailId
                ORDER BY CreateTime DESC
            ";

            return conn.Query<SeaClearanceRemarkModel>(sql, new
            {
                SeaClearanceDetailId = seaClearanceDetailId
            }).ToList();
        }
    }
}
