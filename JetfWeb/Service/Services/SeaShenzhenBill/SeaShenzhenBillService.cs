using Microsoft.EntityFrameworkCore;
using Service.Data;
using Service.EnumTax;
using Service.Extensions;
using Service.Models;
using Service.Services.SeaShenzhenBill.Domain;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;

namespace Service.Services.SeaShenzhenBill
{
    /// <summary>
    /// 新遞帳單：儲存新竹物流的請款明細，並產生向新遞請款的帳單 Excel。
    /// </summary>
    public sealed partial class SeaShenzhenBillService : _BaseService
    {
        /// <summary>計算運費使用的客戶運價代號。</summary>
        private const string FreightCustCode = "CN00132";

        private readonly ICurrentUser _currentUser;

        /// <summary>
        /// 建立新遞帳單服務。
        /// </summary>
        /// <param name="jetfDbContext">Jetf 資料庫內容。</param>
        /// <param name="dataCenterDbContext">DataCenter 資料庫內容。</param>
        /// <param name="currentUser">目前登入者。</param>
        public SeaShenzhenBillService(JetfDbContext jetfDbContext, DataCenterDbContext dataCenterDbContext, ICurrentUser currentUser)
            : base(jetfDbContext, dataCenterDbContext)
        {
            _currentUser = currentUser;
        }

        /// <summary>
        /// 儲存上傳的請款明細，並產生這份檔案的帳單。任何一列檢查未通過時，整份檔案都不寫入。
        /// </summary>
        /// <param name="filePath">xlsx 檔案路徑。</param>
        /// <param name="clearanceDateStart">櫃務費明細的清關日期起日。</param>
        /// <param name="clearanceDateEnd">櫃務費明細的清關日期迄日，包含當天。</param>
        /// <returns>成功時 ReturnObject 為 <see cref="SeaShenzhenBillResult"/>，檢查未通過時為失敗清單。</returns>
        public ResponseModel Upload(string filePath, DateTime clearanceDateStart, DateTime clearanceDateEnd)
        {
            SeaShenzhenBillUploadData upload;
            try
            {
                upload = SeaShenzhenBillReader.Read(filePath);
            }
            catch (InvalidDataException ex)
            {
                // 上傳的檔案缺少欄位，屬於預期中的檢查結果。
                return new ResponseModel(ex.Message);
            }

            if (upload.Errors.Count > 0)
            {
                var errorRowCount = upload.Errors.Select(x => x.RowNo).Distinct().Count();
                return new ResponseModel($"上傳失敗，共 {errorRowCount} 筆資料有錯誤，請修正後重新上傳")
                {
                    ReturnObject = new { upload.Errors }
                };
            }

            if (upload.Bills.Count == 0)
            {
                return new ResponseModel("Excel 檔案中沒有資料");
            }

            // 先儲存再產生帳單；請款明細只列出這次上傳的資料，清關日期只影響櫃務費明細。
            var result = Save(upload.Bills);
            var rows = CreateRows(upload.Bills);
            var clearances = GetClearances(clearanceDateStart.Date, clearanceDateEnd.Date);
            result.Warnings = SeaShenzhenBillCalculator.GetWarnings(rows);
            result.File = CreateFile(rows, clearances);
            return new ResponseModel(result);
        }

        /// <summary>
        /// 以明細表號比對，已存在的更新全部欄位並保留首次上傳的人員與時間，其餘新增。
        /// </summary>
        private SeaShenzhenBillResult Save(List<SeaShenzhenHctBillEntity> bills)
        {
            var now = DateTime.Now;
            var inserts = new List<SeaShenzhenHctBillEntity>();
            var updates = new List<SeaShenzhenHctBillEntity>();

            // 比對後到寫入前，不可有其他人新增相同的明細表號。
            using (var transaction = JetfDb.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                // 以這次上傳的明細表號整批查詢已存在的資料，只取回比對與保留建立資訊需要的欄位。
                var existing = JetfDb.SeaShenzhenHctBills
                    .AsNoTracking()
                    .WhereBulkContains(JetfDb, GetSerials(bills), x => x.JetfSerial, x => x,
                        x => new { x.Id, x.JetfSerial, x.CreatedUser, x.CreatedTime })
                    .ToDictionary(x => x.JetfSerial);

                foreach (var bill in bills)
                {
                    if (existing.TryGetValue(bill.JetfSerial, out var original))
                    {
                        // 已上傳過：沿用原本的 Id 與建立資訊，其餘欄位以這次上傳的內容覆蓋。
                        bill.Id = original.Id;
                        bill.CreatedUser = original.CreatedUser;
                        bill.CreatedTime = original.CreatedTime;
                        bill.UpdatedUser = _currentUser.UserId;
                        bill.UpdatedTime = now;
                        updates.Add(bill);
                    }
                    else
                    {
                        // 第一次上傳的明細表號。
                        bill.CreatedUser = _currentUser.UserId;
                        bill.CreatedTime = now;
                        inserts.Add(bill);
                    }
                }

                JetfDb.BulkUpdate(updates);
                JetfDb.BulkInsert(inserts);
                transaction.Commit();
            }

            return new SeaShenzhenBillResult { InsertCount = inserts.Count, UpdateCount = updates.Count };
        }

        /// <summary>
        /// 帶入新遞託運資料、新遞同意棧板費與運價，計算每一筆請款明細；順序與上傳檔相同。
        /// </summary>
        private List<SeaShenzhenBillRow> CreateRows(List<SeaShenzhenHctBillEntity> bills)
        {
            var serials = GetSerials(bills);

            // 新遞託運資料（SeaShenzhenOriginal）：以「明細表號 = 託運單號」整批查詢，取得新遞重量與新遞材積。
            var shipments = JetfDb.SeaShenzhenOriginals
                .AsNoTracking()
                .WhereBulkContains(JetfDb, serials, x => x.JetfSerial, x => x,
                    x => new SeaShenzhenBillShipment { JetfSerial = x.JetfSerial, Gw = x.Gw, Volume = x.Volume })
                .ToDictionary(x => x.JetfSerial);

            // 轉棧板配送（SeaShenzhenPalletDelivery）：同樣以託運單號整批查詢，取得新遞同意棧板費。
            var palletFees = JetfDb.SeaShenzhenPalletDeliveries
                .AsNoTracking()
                .WhereBulkContains(JetfDb, serials, x => x.JetfSerial, x => x,
                    x => new { x.JetfSerial, x.ShenzhenAgreedPalletFee })
                .ToDictionary(x => x.JetfSerial, x => x.ShenzhenAgreedPalletFee);

            // 客戶運價：一次取回全部期間的運價，計算每一筆時再依發送日找適用的那一筆。
            var prices = GetFreightPrices();

            // 依上傳順序逐筆計算；查無託運資料時 shipment 為 null，沒有轉棧板配送時棧板費為 0。
            return bills
                .Select(bill => SeaShenzhenBillCalculator.CreateRow(
                    bill,
                    shipments.GetValueOrDefault(bill.JetfSerial),
                    palletFees.GetValueOrDefault(bill.JetfSerial),
                    prices))
                .ToList();
        }

        /// <summary>
        /// 取得海運客戶 CN00132、新竹物流、派送的全部運價；同一天只會有一筆適用。
        /// </summary>
        private List<CustomerFreightPriceEntity> GetFreightPrices()
        {
            // 連同運價明細（重量段、基本運費、續重加價）一起取回。
            var custType = CustomerType.SEA.ToString();
            return JetfDb.CustomerFreightPrices
                .AsNoTracking()
                .Include(x => x.Details)
                .Where(x => x.CustType == custType &&
                            x.CustCode == FreightCustCode &&
                            x.Supplier == FreightSupplier.Hct &&
                            x.JobType == FreightJobType.Delivery)
                .ToList();
        }

        /// <summary>
        /// 取得清關日期在區間內的主號，依清關日期、主號、報關行排序。
        /// </summary>
        private List<SeaShenzhenClearanceDateEntity> GetClearances(DateTime startDate, DateTime endDate)
        {
            // 每個主號一筆；尚未填寫清關日期的主號不會列出。
            return JetfDb.SeaShenzhenClearanceDates
                .AsNoTracking()
                .Where(x => x.ClearanceDate >= startDate && x.ClearanceDate <= endDate)
                .OrderBy(x => x.ClearanceDate)
                .ThenBy(x => x.MainNumber)
                .ThenBy(x => x.DataType)
                .ToList();
        }

        private static List<string> GetSerials(List<SeaShenzhenHctBillEntity> bills) => bills.Select(x => x.JetfSerial).ToList();
    }
}
