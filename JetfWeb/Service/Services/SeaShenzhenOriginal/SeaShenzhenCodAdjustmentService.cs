using NLog;
using Service.Data;
using Service.Models;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using System.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace Service.Services.SeaShenzhenOriginal
{
    /// <summary>
    /// 依託運單號查詢原檔，經新竹物流確認後同步調整託運原檔及財務到付款。
    /// </summary>
    public class SeaShenzhenCodAdjustmentService : _BaseService
    {
        private readonly ICurrentUser _currentUser;
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly SeaShenzhenHctClient _client;

        /// <summary>
        /// 初始化代收金額調整服務，與排程共用新竹物流用戶端。
        /// </summary>
        public SeaShenzhenCodAdjustmentService(JetfDbContext jetfDbContext, DataCenterDbContext dataCenterDbContext,
            SeaShenzhenHctClient client,
            ICurrentUser currentUser) : base(jetfDbContext, dataCenterDbContext)
        {
            _currentUser = currentUser;
            _client = client;
        }

        /// <summary>
        /// 以完整託運單號比對原檔，確認單號只對應一筆資料且由新竹物流配送。
        /// </summary>
        /// <param name="jetfSerial">保留前導零的託運單號。</param>
        /// <returns>可調整的託運資料及版本，或無法調整的原因。</returns>
        public ResponseModel Search(string jetfSerial)
        {
            jetfSerial = jetfSerial?.Trim();
            if (string.IsNullOrEmpty(jetfSerial))
            {
                return new ResponseModel("請輸入託運單號");
            }

            var matches = JetfDb.SeaShenzhenOriginals.AsNoTracking()
                .Where(x => x.JetfSerial == jetfSerial)
                .Take(2)
                .ToList();
            if (matches.Count == 0)
            {
                return new ResponseModel("查無此託運單號");
            }

            if (matches.Count > 1)
            {
                return new ResponseModel("託運單號重複，請先確認託運資料");
            }

            if (!matches[0].IsHct)
            {
                return new ResponseModel("此託運單非新竹物流配送，無法調整代收金額");
            }

            return new ResponseModel(new SeaShenzhenCodAdjustmentRow(matches[0]));
        }

        /// <summary>
        /// 驗證調整請求及登入帳號後先保存申請，再嘗試取得傳送鎖，確保失敗時也有調整紀錄。
        /// </summary>
        /// <param name="request">查詢時取得的原檔識別資訊、版本及本次輸入的代收金額。</param>
        /// <returns>調整結果。若同一筆資料正在傳送，立即提示使用者稍後重新查詢。</returns>
        public async Task<ResponseModel> UpdateAsync(SeaShenzhenCodAdjustmentRequest request)
        {
            if (request == null || request.Id <= 0 || string.IsNullOrWhiteSpace(request.JetfSerial)
                || request.JetfSerial.Trim().Length > 50
                || string.IsNullOrWhiteSpace(request.Version))
            {
                return new ResponseModel("請重新查詢託運資料");
            }

            int cc;
            if (!int.TryParse(request.CcText?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out cc))
            {
                return new ResponseModel("代收金額須為 0 或正整數");
            }

            var userId = _currentUser.UserId;
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new ResponseModel("請重新登入");
            }

            var adjustment = new SeaShenzhenCodAdjustmentLogEntity
            {
                JetfSerial = request.JetfSerial.Trim(),
                AdjustmentUser = userId,
                CreatedTime = DateTime.Now,
                RequestedCc = cc
            };
            JetfDb.SeaShenzhenCodAdjustmentLogs.Add(adjustment);
            await JetfDb.SaveChangesAsync();

            ResponseModel result = null;
            var acquired = await SeaShenzhenHctSendLock.TryRunAsync(JetfDb, request.Id, async () =>
            {
                result = await AdjustAsync(request, adjustment);
            });
            if (!acquired)
            {
                result = new ResponseModel("此託運單正在傳送新竹物流，請稍後重新查詢");
            }

            // 尚未建立傳送紀錄就遭拒時，僅在調整紀錄中註明原因。
            if (!adjustment.SeaShenzhenHctSendLogId.HasValue)
            {
                adjustment.RejectionReason = result.msg;
                await JetfDb.SaveChangesAsync();
            }

            return result;
        }

        /// <summary>
        /// 在持有傳送鎖期間核對原檔版本，將託運資料及新代收金額送交新竹物流。
        /// 先保存物流回應，確認成功後才以同一交易更新託運原檔、財務到付款及調整紀錄的套用時間。
        /// </summary>
        /// <param name="request">用於核對託運單號、主鍵及原檔版本的請求。</param>
        /// <param name="adjustment">已保存的調整申請，包含託運單號、操作帳號及申請金額。</param>
        /// <returns>原檔更新結果，或驗證、傳送及寫入失敗的原因。</returns>
        private async Task<ResponseModel> AdjustAsync(SeaShenzhenCodAdjustmentRequest request,
            SeaShenzhenCodAdjustmentLogEntity adjustment)
        {
            // 所有傳送欄位均在取得鎖後從原檔重讀，前端只提供新金額與查詢識別資料。
            var original = await JetfDb.SeaShenzhenOriginals.SingleOrDefaultAsync(x =>
                x.Id == request.Id && x.JetfSerial == adjustment.JetfSerial && x.IsHct);
            adjustment.OriginalCc = original?.Cc;
            if (original == null || Convert.ToBase64String(original.RowVersion) != request.Version)
            {
                return new ResponseModel("託運資料已變更，請重新查詢");
            }

            if (original.Cc == adjustment.RequestedCc)
            {
                return new ResponseModel("代收金額未變更");
            }

            var log = SeaShenzhenHctClient.CreateLog(original, adjustment.RequestedCc);
            JetfDb.SeaShenzhenHctSendLogs.Add(log);
            // EF 在同一交易新增傳送紀錄並將其主鍵回填至本次調整，兩者都寫入後才呼叫物流。
            adjustment.HctSendLog = log;
            await JetfDb.SaveChangesAsync();

            await _client.SendAsync(log);
            try
            {
                // 先單獨保存物流回應，即使後續原檔異動失敗也能查到傳送結果。
                await JetfDb.SaveChangesAsync();
                if (!SeaShenzhenHctClient.IsSuccess(log.Success))
                {
                    return new ResponseModel("未更新代收金額。" + log.ErrMsg);
                }

                // 物流回應已獨立保存，財務同步失敗時只回滾本次資料異動。
                using (var transaction = JetfDb.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var now = DateTime.Now;
                    original.Cc = adjustment.RequestedCc;
                    original.IsHctSuccess = true;
                    original.ModifiedUser = adjustment.AdjustmentUser;
                    original.ModifiedTime = adjustment.AppliedTime = now;
                    await JetfDb.SaveChangesAsync();

                    var row = SeaShenzhenCodTransfer.CreateOriginalRow(original, adjustment.RequestedCc);
                    SeaShenzhenCodTransfer.SyncOriginalRows(JetfDb, new[] { row }, now.Date);
                    transaction.Commit();
                }

                return new ResponseModel { msg = "新竹物流已確認，代收金額已更新" };
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"新遞代收金額調整寫入失敗，傳送紀錄 {log.Id}，HCT 回應代碼 {log.Success}");
                return new ResponseModel(SeaShenzhenHctClient.IsSuccess(log.Success)
                    ? $"新竹物流已確認，但代收金額寫入託運或財務資料時發生異常。請核對傳送紀錄 {log.Id}，請勿重複送出"
                    : $"物流回應寫入失敗，未更新代收金額。請核對傳送紀錄 {log.Id}");
            }
        }
    }
}
