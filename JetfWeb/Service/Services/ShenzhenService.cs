using NLog;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Extensions;
using Service.Models;
using Service.Models.Shenzhen;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Service.Services
{
    public class ShenzhenService
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly SqlConnection conn;
        public ShenzhenService(SqlConnection connection)
        {
            conn = connection ?? throw new ArgumentNullException(nameof(connection));
        }

        public ResponseModel Upload(string filePath, string userId)
        {
            ResponseModel resopnseModel = new ResponseModel();
            resopnseModel.status = Status.success;

            try
            {
                if (conn.State != ConnectionState.Open)
                {
                    conn.Open();
                }
            //讀取Excel 
            List<ShenzhenCargoModel> modelList = ReadExcel(filePath);
            //新增
            if (modelList.Count > 0)
            {
                //寫入資料
                string uploadTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                resopnseModel = InsertShenzhenCargo(modelList, uploadTime, userId);
                resopnseModel.msg = $"上傳檔案筆數：{modelList.Count}";

            }
            else
            {
                resopnseModel.status = Status.error;
                resopnseModel.msg = "上傳檔案筆數：0";
            }
            }
            finally
            {
                conn.Close();
            }
            return resopnseModel;
        }

        public ResponseModel InsertShenzhenCargo(List<ShenzhenCargoModel> list, string uploadTime, string userId)
        {
            ResponseModel resopnseModel = new ResponseModel();

            string sql = @"
                            insert [jetf].[dbo].[ShenzhenCargo](TrackingNo, DeliveryNo, UploadOpe, UploadTime)
                            values (@TrackingNo, @DeliveryNo, @UploadOpe, @UploadTime)";

            using (SqlTransaction tran = conn.BeginTransaction())
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Transaction = tran;
                    try
                    {
                        list.ForEach(r =>
                        {
                            cmd.Parameters.Clear();
                            cmd.Parameters.Add("@TrackingNo", SqlDbType.NVarChar).Value = r.TrackingNo;
                            cmd.Parameters.Add("@DeliveryNo", SqlDbType.NVarChar).Value = r.DeliveryNo;
                            cmd.Parameters.Add("@UploadTime", SqlDbType.NVarChar).Value = uploadTime;
                            cmd.Parameters.Add("@UploadOpe", SqlDbType.NVarChar).Value = userId;
                            cmd.ExecuteNonQuery();
                        });

                        //確認寫入
                        tran.Commit();
                        resopnseModel.status = Status.success;
                        resopnseModel.msg = "新增成功";
                    }
                    catch (Exception ex)
                    {
                        Logger.Error(ex, "ShenzhenService.InsertShenzhenCargo 發生錯誤");
                        resopnseModel.status = Status.error;
                        resopnseModel.msg = ex.Message;
                        //取消寫入
                        tran.Rollback();
                    }
                }
            }

            return resopnseModel;
        }

        List<ShenzhenCargoModel> ReadExcel(string filePath)
        {
            bool read = false;

            IWorkbook workbook;
            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite))
            {
                workbook = new XSSFWorkbook(fs);
            }


            var list = new List<ShenzhenCargoModel>();
            var sheet = workbook.GetSheetAt(0);
            for (int i = 0; i < sheet.LastRowNum + 1; i++)
            {
                if (sheet.GetRow(i) != null)
                {
                    var item = new ShenzhenCargoModel();
                    item.TrackingNo = sheet.GetRow(i).GetCell(0) == null ? "" : sheet.GetRow(i).GetCell(0).ToCellText().Trim();
                    item.DeliveryNo = sheet.GetRow(i).GetCell(1) == null ? "" : sheet.GetRow(i).GetCell(1).ToCellText().Trim();


                    //讀到表頭 下一行開始讀取資料
                    if ((sheet.GetRow(i).GetCell(0) != null && sheet.GetRow(i).GetCell(0).ToCellText().Trim() == "分提單號") &&
                        (sheet.GetRow(i).GetCell(1) != null && sheet.GetRow(i).GetCell(1).ToCellText().Trim() == "物流貨號"))
                    {
                        read = true;
                        continue;
                    }
                    if (read && !string.IsNullOrEmpty(item.TrackingNo))
                    {
                        list.Add(item);
                    }
                }
            }
            return list;
        }
    }
}
