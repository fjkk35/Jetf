using Microsoft.EntityFrameworkCore;
using Service.Data;
using Service.Extensions;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Services.SeaShenzhenOriginal
{
    /// <summary>
    /// 新遞託運資料上傳、代收金額調整、物流代收檔下載與轉棧板配送共用的到付款轉入邏輯。
    /// </summary>
    internal static class SeaShenzhenCodTransfer
    {
        /// <summary>
        /// 依原始託運資料建立物流代收資料，僅收取原始代收金額。
        /// </summary>
        public static SeaShenzhenFeeDownloadRow CreateOriginalRow(SeaShenzhenOriginalEntity original, int cod)
        {
            return new SeaShenzhenFeeDownloadRow
            {
                TrackingNo = original.TrackingNo,
                DlvInv = original.JetfSerial,
                Cod = cod,
                Fee = 0,
                ToDlvCod = cod,
                Recipient = original.Importer,
                RecPhone = original.ImporterPhone,
                DlvCom = original.TransName,
                IncludeTax = original.TaxPayment
            };
        }

        /// <summary>
        /// 託運上傳、代收金額調整與轉棧板配送共用的財務同步規則。正額新增或更新應收款，零元移除未銷帳的新遞應收款。
        /// </summary>
        /// <param name="db">與託運原檔共用同一筆 Serializable 交易的資料庫連線。</param>
        /// <param name="rows">由託運原檔及本次到付款建立的代收資料。</param>
        /// <param name="dataDate">新增應收款的出倉日期。託運上傳及轉棧板配送採用託運日期，代收金額調整採用調整當日。</param>
        /// <returns>因到付款為零而刪除的應收款筆數。</returns>
        public static int SyncOriginalRows(JetfDbContext db, IReadOnlyCollection<SeaShenzhenFeeDownloadRow> rows, DateTime dataDate)
        {
            SaveCollectibleRows(db, rows.Where(x => x.ToDlvCod > 0), dataDate.Date);
            return DeleteUnreceivedRows(db, rows.Where(x => x.ToDlvCod == 0).Select(x => x.DlvInv));
        }

        /// <summary>
        /// 在呼叫端的 Serializable 交易內，依物流貨號新增到付款資料或更新尚未銷帳的金額。
        /// </summary>
        public static void SaveCollectibleRows(JetfDbContext db, IEnumerable<SeaShenzhenFeeDownloadRow> feeRows, DateTime dataDate)
        {
            var rows = feeRows.Where(x => !string.IsNullOrWhiteSpace(x.DlvInv)).ToList();
            if (rows.Count == 0)
            {
                return;
            }

            var dlvInvs = rows.Select(x => x.DlvInv).ToList();
            var existingRows = db.FeeMasterCods
                .AsNoTracking()
                .WhereBulkContains(db, dlvInvs, x => x.DlvInv, x => x)
                .ToLookup(x => x.DlvInv.TrimEnd(), StringComparer.OrdinalIgnoreCase);
            var inserts = new List<FeeMasterCodEntity>();
            var updates = new List<FeeMasterCodEntity>();
            var now = DateTime.Now;

            foreach (var row in rows)
            {
                var key = row.DlvInv.TrimEnd();
                if (!existingRows.Contains(key))
                {
                    if (row.ToDlvCod == 0)
                    {
                        continue;
                    }

                    inserts.Add(new FeeMasterCodEntity
                    {
                        DataType = "新遞",
                        MainNumber = string.Empty,
                        Customer = row.Customer,
                        BagNumber = row.TrackingNo,
                        TrackingNo = row.TrackingNo,
                        DlvInv = row.DlvInv,
                        OriginalImporter = row.Recipient,
                        Cc = row.ToDlvCod,
                        ToDlvCod = row.ToDlvCod,
                        SignOutTime = dataDate,
                        CreatedTime = now
                    });
                    continue;
                }

                foreach (var target in existingRows[key])
                {
                    if (target.ReceivedCcTime.HasValue || target.ReconciliationLogisticsId.HasValue ||
                        (target.Cc == row.ToDlvCod && target.ToDlvCod == row.ToDlvCod))
                    {
                        continue;
                    }

                    target.Cc = row.ToDlvCod;
                    target.ToDlvCod = row.ToDlvCod;
                    updates.Add(target);
                }
            }

            db.BulkUpdate(updates);
            db.BulkInsert(inserts);
        }

        /// <summary>
        /// 在呼叫端的交易內，刪除指定物流貨號尚未銷帳的新遞到付款資料。
        /// 已銷帳或已對應物流銷帳紀錄的資料不刪除。
        /// </summary>
        /// <returns>實際刪除筆數。</returns>
        private static int DeleteUnreceivedRows(JetfDbContext db, IEnumerable<string> dlvInvs)
        {
            var keys = (dlvInvs ?? Enumerable.Empty<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (keys.Count == 0)
            {
                return 0;
            }

            var targets = db.FeeMasterCods
                .Where(x => x.DataType == "新遞" &&
                            keys.Contains(x.DlvInv) &&
                            !x.ReceivedCcTime.HasValue &&
                            !x.ReconciliationLogisticsId.HasValue)
                .ToList();
            if (targets.Count == 0)
            {
                return 0;
            }

            db.FeeMasterCods.RemoveRange(targets);
            db.SaveChanges();
            return targets.Count;
        }
    }
}
