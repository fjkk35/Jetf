using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.EnumTax;
using Service.Extensions;
using Service.Models;
using Service.Services.ShipmentInboundWarehouseProcess.Domain;
using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Linq;

namespace Service.Services.ShipmentInboundWarehouseProcess
{
    public class ShipmentInboundWarehouseProcessService : _BaseService
    {
        private readonly ICurrentUser _currentUser;

        public ShipmentInboundWarehouseProcessService(
            Service.Data.JetfDbContext jetfDbContext,
            Service.Data.DataCenterDbContext dataCenterDbContext,
            ICurrentUser currentUser)
            : base(jetfDbContext, dataCenterDbContext)
        {
            _currentUser = currentUser;
        }

        /// <summary>
        /// 查詢倉庫處理狀態資料
        /// </summary>
        public List<ShipmentInboundWarehouseProcessModel> GetData(ShipmentInboundWarehouseProcessRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.TrackingNo))
            {
                return new List<ShipmentInboundWarehouseProcessModel>();
            }

            {
                return JetfDb.ShipmentInbounds
                    .AsNoTracking()
                    .Where(x => x.TrackingNo == request.TrackingNo)
                    .OrderBy(x => x.OutboundDate.HasValue)
                    .ThenByDescending(x => x.Id)
                    .Select(x => new ShipmentInboundWarehouseProcessModel
                    {
                        Id = x.Id,
                        TrackingNo = x.TrackingNo,
                        WarehouseProcessType = x.WarehouseProcessType.HasValue
                            ? (WarehouseProcessType?)x.WarehouseProcessType.Value
                            : null,
                        WarehouseProcessTime = x.WarehouseProcessTime,
                        WarehouseProcessOpe = x.WarehouseProcessOpe,
                        OutboundDate = x.OutboundDate
                    })
                    .ToList();
            }
        }

        /// <summary>
        /// 更新處理狀態
        /// </summary>
        public void UpdateProcessType(ShipmentInboundWarehouseProcessUpdateRequest request)
        {
            var userId = _currentUser.UserId;

            {
                using (var tx = JetfDb.Database.BeginTransaction())
                {
                    try
                    {
                        var existing = JetfDb.ShipmentInbounds.FirstOrDefault(x => x.Id == request.Id);

                        if (existing == null)
                        {
                            throw new Exception("查無此資料");
                        }

                        if (existing.OutboundDate.HasValue)
                        {
                            throw new Exception("已有出庫日期，更新倉庫處理狀態失敗");
                        }

                        var oldWarehouseProcessType = existing.WarehouseProcessType;
                        existing.WarehouseProcessType = (byte)request.WarehouseProcessType;
                        existing.WarehouseProcessTime = DateTime.Now;
                        existing.WarehouseProcessOpe = userId;

                        InsertWarehouseProcessTypeHistory(
                            JetfDb,
                            request.Id,
                            oldWarehouseProcessType,
                            (byte)request.WarehouseProcessType,
                            userId);

                        JetfDb.SaveChanges();
                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// 刪除處理狀態，清空處理時間與人員並保留異動歷史
        /// </summary>
        public void DeleteProcessType(int id)
        {
            var userId = _currentUser.UserId;

            using (var tx = JetfDb.Database.BeginTransaction())
            {
                try
                {
                    var existing = JetfDb.ShipmentInbounds.FirstOrDefault(x => x.Id == id);

                    if (existing == null)
                    {
                        throw new Exception("查無此資料");
                    }

                    if (existing.OutboundDate.HasValue)
                    {
                        throw new Exception("已有出庫日期，刪除倉庫處理狀態失敗");
                    }

                    var oldWarehouseProcessType = existing.WarehouseProcessType;
                    existing.WarehouseProcessType = null;
                    existing.WarehouseProcessTime = null;
                    existing.WarehouseProcessOpe = null;

                    InsertWarehouseProcessTypeHistory(JetfDb, id, oldWarehouseProcessType, null, userId);

                    JetfDb.SaveChanges();
                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        /// <summary>
        /// 批量上傳更新倉庫處理狀態
        /// Excel 欄位：單號、處理狀態(中文)
        /// 整批驗證：任一筆驗證失敗則整批失敗，不更新任何資料。
        /// </summary>
        public ResponseModel BatchUpload(string filePath)
        {
            var res = new ResponseModel { status = Status.success, msg = "上傳成功" };

            var rows = ReadBatchUploadExcel(filePath);
            if (rows.Count == 0)
            {
                res.status = Status.error;
                res.msg = "Excel 無資料";
                return res;
            }

            var validationErrors = ValidateBatchUploadRows(rows);
            if (validationErrors.Any())
            {
                res.status = Status.error;
                res.msg = $"批量上傳失敗，共{validationErrors.Count}筆錯誤。";
                res.ReturnObject = validationErrors;
                return res;
            }

            var userId = _currentUser.UserId;

            var trackingNos = rows
                .Select(x => x.TrackingNo.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            {
                var existingData = JetfDb.ShipmentInbounds
                    .Where(x => trackingNos.Contains(x.TrackingNo) && !x.OutboundDate.HasValue)
                    .ToList()
                    .ToDictionary(x => x.TrackingNo, x => x, StringComparer.OrdinalIgnoreCase);

                using (var tx = JetfDb.Database.BeginTransaction())
                {
                    try
                    {
                        foreach (var row in rows)
                        {
                            var newProcessType = row.WarehouseProcessTypeText.ToEnumValueByDescription<WarehouseProcessType>();
                            var trackingNo = row.TrackingNo.Trim();

                            if (!existingData.ContainsKey(trackingNo))
                            {
                                throw new Exception($"單號 {trackingNo} 已有出庫日期，更新倉庫處理狀態失敗");
                            }

                            var existing = existingData[trackingNo];
                            var oldWarehouseProcessType = existing.WarehouseProcessType;
                            var shipmentInboundId = existing.Id;

                            existing.WarehouseProcessType = (byte)newProcessType.Value;
                            existing.WarehouseProcessTime = DateTime.Now;
                            existing.WarehouseProcessOpe = userId;

                            InsertWarehouseProcessTypeHistory(
                                JetfDb,
                                shipmentInboundId,
                                oldWarehouseProcessType,
                                (byte)newProcessType.Value,
                                userId);
                        }

                        JetfDb.SaveChanges();
                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }

            res.msg = $"成功{rows.Count}筆";
            return res;
        }

        /// <summary>
        /// 寫入倉庫處理狀態編輯歷史
        /// </summary>
        /// <param name="db">資料庫內容</param>
        /// <param name="shipmentInboundId">ShipmentInbound Id</param>
        /// <param name="oldValue">舊值</param>
        /// <param name="newValue">新值</param>
        /// <param name="userId">使用者Id</param>
        private void InsertWarehouseProcessTypeHistory(
            Data.JetfDbContext db,
            int shipmentInboundId,
            byte? oldValue,
            byte? newValue,
            string userId)
        {
            if (oldValue == newValue)
            {
                return;
            }

            var oldValueText = oldValue.HasValue
                ? ((WarehouseProcessType)oldValue.Value).ToDescription()
                : string.Empty;
            var newValueText = newValue.HasValue
                ? ((WarehouseProcessType)newValue.Value).ToDescription()
                : string.Empty;

            db.ShipmentInboundEditHistories.Add(new Data.ShipmentInboundEditHistoryEntity
            {
                ShipmentInboundId = shipmentInboundId,
                FieldName = "倉庫處理狀態",
                OldValue = oldValueText,
                NewValue = newValueText,
                EditTime = DateTime.Now,
                EditUser = userId
            });
        }

        private List<ShipmentInboundWarehouseProcessBatchUploadErrorModel> ValidateBatchUploadRows(List<ShipmentInboundWarehouseProcessBatchUploadRowModel> rows)
        {
            var errors = new List<ShipmentInboundWarehouseProcessBatchUploadErrorModel>();

            // 基本欄位檢核 + Enum 檢核
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.TrackingNo))
                {
                    errors.Add(new ShipmentInboundWarehouseProcessBatchUploadErrorModel
                    {
                        RowNo = row.RowNo,
                        TrackingNo = row.TrackingNo,
                        WarehouseProcessTypeText = row.WarehouseProcessTypeText,
                        Reason = "單號不可為空"
                    });
                }

                if (string.IsNullOrWhiteSpace(row.WarehouseProcessTypeText))
                {
                    errors.Add(new ShipmentInboundWarehouseProcessBatchUploadErrorModel
                    {
                        RowNo = row.RowNo,
                        TrackingNo = row.TrackingNo,
                        WarehouseProcessTypeText = row.WarehouseProcessTypeText,
                        Reason = "處理狀態不可為空"
                    });
                }
                else
                {
                    var processType = row.WarehouseProcessTypeText.ToEnumValueByDescription<WarehouseProcessType>();
                    if (!processType.HasValue)
                    {
                        errors.Add(new ShipmentInboundWarehouseProcessBatchUploadErrorModel
                        {
                            RowNo = row.RowNo,
                            TrackingNo = row.TrackingNo,
                            WarehouseProcessTypeText = row.WarehouseProcessTypeText,
                            Reason = $"處理狀態【{row.WarehouseProcessTypeText}】不存在"
                        });
                    }
                }
            }

            // 若基本欄位就已出錯，仍繼續收集錯誤，但避免 DB 查詢用空/重複單號
            var trackingNos = rows
                .Select(x => (x.TrackingNo ?? string.Empty).Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (trackingNos.Any())
            {
                {
                    var existing = JetfDb.ShipmentInbounds
                        .AsNoTracking()
                        .Where(x => trackingNos.Contains(x.TrackingNo))
                        .Select(x => new
                        {
                            x.TrackingNo,
                            x.OutboundDate
                        })
                        .ToList();
                    var existingGroups = existing
                        .GroupBy(x => x.TrackingNo, StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(x => x.Key, x => x.ToList(), StringComparer.OrdinalIgnoreCase);

                    foreach (var row in rows)
                    {
                        if (string.IsNullOrWhiteSpace(row.TrackingNo))
                        {
                            continue;
                        }

                        var trackingNo = row.TrackingNo.Trim();
                        if (!existingGroups.ContainsKey(trackingNo))
                        {
                            errors.Add(new ShipmentInboundWarehouseProcessBatchUploadErrorModel
                            {
                                RowNo = row.RowNo,
                                TrackingNo = row.TrackingNo,
                                WarehouseProcessTypeText = row.WarehouseProcessTypeText,
                                Reason = "單號查無資料"
                            });
                            continue;
                        }

                        var editableRows = existingGroups[trackingNo]
                            .Where(x => !x.OutboundDate.HasValue)
                            .ToList();

                        if (editableRows.Count == 0)
                        {
                            errors.Add(new ShipmentInboundWarehouseProcessBatchUploadErrorModel
                            {
                                RowNo = row.RowNo,
                                TrackingNo = row.TrackingNo,
                                WarehouseProcessTypeText = row.WarehouseProcessTypeText,
                                Reason = "單號已有出庫日期，不可修改倉庫處理狀態"
                            });
                            continue;
                        }

                        if (editableRows.Count > 1)
                        {
                            errors.Add(new ShipmentInboundWarehouseProcessBatchUploadErrorModel
                            {
                                RowNo = row.RowNo,
                                TrackingNo = row.TrackingNo,
                                WarehouseProcessTypeText = row.WarehouseProcessTypeText,
                                Reason = "單號有多筆未出庫資料，無法批量更新"
                            });
                        }
                    }
                }
            }

            return errors;
        }

        private List<ShipmentInboundWarehouseProcessBatchUploadRowModel> ReadBatchUploadExcel(string filePath)
        {
            var result = new List<ShipmentInboundWarehouseProcessBatchUploadRowModel>();

            IWorkbook workBook;
            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite))
            {
                workBook = new XSSFWorkbook(fs);
            }

            var sheet = workBook.GetSheetAt(0);
            if (sheet == null) return result;

            bool read = false;
            int trackingNoIndex = -1;
            int processTypeIndex = -1;

            for (int i = 0; i <= sheet.LastRowNum; i++)
            {
                var row = sheet.GetRow(i);
                if (row == null) continue;

                // 找表頭
                if (!read)
                {
                    for (int c = 0; c < row.LastCellNum; c++)
                    {
                        var header = row.GetCellData(c);
                        if (header == "單號") trackingNoIndex = c;
                        if (header == "處理狀態") processTypeIndex = c;
                    }

                    if (trackingNoIndex >= 0 && processTypeIndex >= 0)
                    {
                        read = true;
                    }
                    continue;
                }

                var trackingNo = row.GetCellData(trackingNoIndex);
                var processTypeText = row.GetCellData(processTypeIndex);

                if (string.IsNullOrWhiteSpace(trackingNo) && string.IsNullOrWhiteSpace(processTypeText))
                {
                    continue;
                }

                result.Add(new ShipmentInboundWarehouseProcessBatchUploadRowModel
                {
                    RowNo = i + 1,
                    TrackingNo = trackingNo,
                    WarehouseProcessTypeText = processTypeText
                });
            }

            return result;
        }
    }
}
