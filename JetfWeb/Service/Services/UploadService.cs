using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Models;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Text;

namespace Service.Services
{
    public partial class UploadService : _BaseService
    {
        public UploadService(Service.Data.JetfDbContext jetfDbContext, Service.Data.DataCenterDbContext dataCenterDbContext)
            : base(jetfDbContext, dataCenterDbContext)
        {
        }

        /// <summary>
        /// 上傳檔案 海運-G類資料
        /// </summary>
        /// <param name="filePath"></param>
        /// <param name="fileType"></param>
        /// <param name="userId"></param>
        /// <returns></returns>
        public ResponseModel UploadFileG(string dataDate, string filePath, string userId)
        {
            ResponseModel resopnseModel = new ResponseModel();

            if (conn.State != ConnectionState.Open)
            {
                conn.Open();
            }
            DataTable dt_Upload = ReadExcelG(filePath);

            //新增
            if (dt_Upload.Rows.Count > 0)
            {
                //寫入Fee_Master
                resopnseModel = InsertFee_MasterG(dt_Upload, dataDate, userId);

                if (resopnseModel.status == Status.success)
                {
                    resopnseModel.msg = $"上傳檔案筆數：{dt_Upload.Rows.Count}";
                }
            }
            else
            {
                resopnseModel.status = Status.error;
                resopnseModel.msg = $"上傳檔案筆數：{dt_Upload.Rows.Count}";
            }

            conn.Close();
            return resopnseModel;
        }

        /// <summary>
        /// 上傳檔案 回倉重出貨明細表
        /// </summary>
        /// <param name="filePath"></param>
        /// <param name="fileType"></param>
        /// <param name="userId"></param>
        /// <returns></returns>
        public ResponseModel UploadFileAgainCargo(string filePath, string userId)
        {
            ResponseModel resopnseModel = new ResponseModel();

            if (conn.State != ConnectionState.Open)
            {
                conn.Open();
            }
            //讀取檔案
            DataTable dt_Upload = ReadExcelAgainCargo(filePath);

            //新增
            if (dt_Upload.Rows.Count > 0)
            {
                //寫入
                resopnseModel = InsertAgainCargo(dt_Upload, userId);

                if (resopnseModel.status == Status.success)
                {
                    resopnseModel.msg = $"上傳檔案筆數：{dt_Upload.Rows.Count}";
                }
            }
            else
            {
                resopnseModel.status = Status.error;
                resopnseModel.msg = $"上傳檔案筆數：{dt_Upload.Rows.Count}";
            }

            conn.Close();
            return resopnseModel;
        }

        /// <summary>
        /// 菜鳥包稅稅金方式修改上傳
        /// </summary>
        /// <param name="filePath"></param>
        /// <param name="userId"></param>
        /// <returns></returns>
        public ResponseModel CainiaoTaxEdit(string filePath, string fileName, string source, string column, string userId)
        {
            ResponseModel resopnseModel = new ResponseModel();

            if (conn.State != ConnectionState.Open)
            {
                conn.Open();
            }

            //讀取檔案
            DataTable dt_Upload = ReadExcelCainiaoTaxEdit(filePath);

            //新增
            if (dt_Upload.Rows.Count > 0)
            {
                //寫入資料
                string upload_time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                resopnseModel = InsertCainiaoTaxEdit(dt_Upload, source, upload_time, userId);

                if (resopnseModel.status == Status.success)
                {
                    //更新稅金方式
                    if (source == "Sea")
                    {
                        //海運-分提單號
                        if (column == "TrackingNo")
                        {
                            resopnseModel = UpdateCainiaoTaxEditSea(upload_time, userId);
                        }
                        else
                        {
                            //物流貨號
                            resopnseModel = UpdateCainiaoTaxEditSea_JetfSerial(upload_time, userId);
                        }
                    }
                    else
                    {
                        //空運
                        resopnseModel = UpdateCainiaoTaxEditEtl(upload_time, userId);
                    }

                    if (resopnseModel.status == Status.success)
                    {
                        resopnseModel.msg = $"{upload_time}︿{userId}︿{source}︿{column}";
                    }
                }
            }
            else
            {
                resopnseModel.status = Status.error;
                resopnseModel.msg = $"上傳檔案筆數：{dt_Upload.Rows.Count}";
            }

            conn.Close();
            return resopnseModel;
        }

        /// <summary>
        /// 讀取菜鳥包稅稅金方式修改上傳檔案
        /// </summary>
        /// <param name="filePath"></param>
        /// <returns></returns>
        DataTable ReadExcelCainiaoTaxEdit(string filePath)
        {
            DataRow dr;
            DataTable dt_Data = new DataTable();
            dt_Data.Columns.Add("TrackingNo", typeof(string));

            bool read = false;
            string trackingno;
            IWorkbook workBook;
            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite))
            {
                workBook = new XSSFWorkbook(fs);
            }

            var sheet = workBook.GetSheetAt(0);
            for (int i = 0; i < sheet.LastRowNum + 1; i++)
            {
                if (sheet.GetRow(i) != null)
                {
                    //分提單號
                    trackingno = sheet.GetRow(i).GetCell(0) == null ? "" : sheet.GetRow(i).GetCell(0).ToString().Trim();
                    //讀到表頭 下一行開始讀取資料
                    if (sheet.GetRow(i).GetCell(0) != null && sheet.GetRow(i).GetCell(0).ToString().Trim() == "分提單號")
                    {
                        read = true;
                        continue;
                    }
                    if (read && trackingno != "")
                    {
                        dr = dt_Data.NewRow();
                        dr["TrackingNo"] = trackingno;
                        dt_Data.Rows.Add(dr);
                    }
                }
            }
            return dt_Data;
        }

        /// <summary>
        /// 新增菜鳥包稅稅金方式修改
        /// </summary>
        /// <param name="dt_Upload"></param>
        /// <param name="upload_time"></param>
        /// <param name="user_Id"></param>
        /// <returns></returns>
        public ResponseModel InsertCainiaoTaxEdit(DataTable dt_Upload, string source, string upload_time, string user_Id)
        {
            ResponseModel resopnseModel = new ResponseModel();
            resopnseModel.status = Status.success;
            resopnseModel.msg = "新增成功";

            DateTime date = DateTime.Now;
            string dataDate = date.ToString("yyyyMMdd");
            StringBuilder sb = new StringBuilder();
            sb.Append("insert [jetf].[dbo].[CainiaoTaxEdit]([Source],TrackingNo, Upload_Time, Upload_Ope) ");
            sb.Append("values(@Source,@TrackingNo, @Upload_Time, @Upload_Ope) ");

            using (SqlTransaction tran = conn.BeginTransaction())
            {
                using (SqlCommand cmd = new SqlCommand(sb.ToString(), conn))
                {
                    cmd.Transaction = tran;
                    try
                    {
                        for (int i = 0; i < dt_Upload.Rows.Count; i++)
                        {
                            cmd.Parameters.Clear();
                            cmd.Parameters.Add("@Source", SqlDbType.NVarChar).Value = source;
                            cmd.Parameters.Add("@TrackingNo", SqlDbType.NVarChar).Value = dt_Upload.Rows[i]["TrackingNo"].ToString();
                            cmd.Parameters.Add("@Upload_Time", SqlDbType.NVarChar).Value = upload_time;
                            cmd.Parameters.Add("@Upload_Ope", SqlDbType.NVarChar).Value = user_Id;
                            cmd.ExecuteNonQuery();
                        }
                        //確認寫入
                        tran.Commit();
                        resopnseModel.status = Status.success;
                    }
                    catch (Exception ex)
                    {
                        resopnseModel.status = Status.error;
                        resopnseModel.msg = ex.Message;
                        //取消寫入
                        tran.Rollback();
                    }
                }
            }

            return resopnseModel;
        }

        /// <summary>
        /// 修改菜鳥包稅稅金方式-海運-分提單號
        /// </summary>
        /// <param name="source"></param>
        /// <param name="upload_time"></param>
        /// <param name="user_Id"></param>
        /// <returns></returns>
        public ResponseModel UpdateCainiaoTaxEditSea(string upload_time, string user_Id)
        {
            ResponseModel resopnseModel = new ResponseModel();
            resopnseModel.status = Status.success;
            resopnseModel.msg = "更新成功";

            StringBuilder sb = new StringBuilder();
            sb.Append("update DATA_CENTER.dbo.SEA_ORDER_ORIGINAL set TAX_PAYMENT='P',TRANS_TAXPAYMENT=rtrim(TRANS_NAME)+'P' ");
            sb.Append("from [jetf].[dbo].[CainiaoTaxEdit] a,[DATA_CENTER].[dbo].[SEA_ORDER_ORIGINAL] b ");
            sb.Append("where a.TrackingNo=b.BL_NO and a.Upload_Ope=@Upload_Ope and a.Upload_Time=@Upload_Time ");

            using (SqlTransaction tran = conn.BeginTransaction())
            {
                using (SqlCommand cmd = new SqlCommand(sb.ToString(), conn))
                {
                    cmd.Transaction = tran;
                    try
                    {
                        cmd.Parameters.Clear();
                        cmd.CommandTimeout = 1200;
                        cmd.Parameters.Add("@Upload_Time", SqlDbType.NVarChar).Value = upload_time;
                        cmd.Parameters.Add("@Upload_Ope", SqlDbType.NVarChar).Value = user_Id;
                        cmd.ExecuteNonQuery();
                        //確認寫入
                        tran.Commit();
                        resopnseModel.status = Status.success;
                    }
                    catch (Exception ex)
                    {
                        resopnseModel.status = Status.error;
                        resopnseModel.msg = ex.Message;
                        //取消寫入
                        tran.Rollback();
                    }
                }
            }
            return resopnseModel;
        }

        /// <summary>
        /// 修改菜鳥包稅稅金方式-海運-物流貨號
        /// </summary>
        /// <param name="source"></param>
        /// <param name="upload_time"></param>
        /// <param name="user_Id"></param>
        /// <returns></returns>
        public ResponseModel UpdateCainiaoTaxEditSea_JetfSerial(string upload_time, string user_Id)
        {
            ResponseModel resopnseModel = new ResponseModel();
            resopnseModel.status = Status.success;
            resopnseModel.msg = "更新成功";

            StringBuilder sb = new StringBuilder();
            sb.Append("update DATA_CENTER.dbo.SEA_ORDER_ORIGINAL set TAX_PAYMENT='P',TRANS_TAXPAYMENT=rtrim(TRANS_NAME)+'P' ");
            sb.Append("from [jetf].[dbo].[CainiaoTaxEdit] a,[DATA_CENTER].[dbo].[SEA_ORDER_ORIGINAL] b ");
            sb.Append("where a.TrackingNo=b.JETF_SERIAL and a.Upload_Ope=@Upload_Ope and a.Upload_Time=@Upload_Time ");

            using (SqlTransaction tran = conn.BeginTransaction())
            {
                using (SqlCommand cmd = new SqlCommand(sb.ToString(), conn))
                {
                    cmd.Transaction = tran;
                    try
                    {
                        cmd.Parameters.Clear();
                        cmd.CommandTimeout = 600;
                        cmd.Parameters.Add("@Upload_Time", SqlDbType.NVarChar).Value = upload_time;
                        cmd.Parameters.Add("@Upload_Ope", SqlDbType.NVarChar).Value = user_Id;
                        cmd.ExecuteNonQuery();
                        //確認寫入
                        tran.Commit();
                        resopnseModel.status = Status.success;
                    }
                    catch (Exception ex)
                    {
                        resopnseModel.status = Status.error;
                        resopnseModel.msg = ex.Message;
                        //取消寫入
                        tran.Rollback();
                    }
                }
            }
            return resopnseModel;
        }

        /// <summary>
        /// 修改菜鳥包稅稅金方式-空運
        /// </summary>
        /// <param name="source"></param>
        /// <param name="upload_time"></param>
        /// <param name="user_Id"></param>
        /// <returns></returns>
        public ResponseModel UpdateCainiaoTaxEditEtl(string upload_time, string user_Id)
        {
            ResponseModel resopnseModel = new ResponseModel();
            resopnseModel.status = Status.success;
            resopnseModel.msg = "更新成功";

            StringBuilder sb = new StringBuilder();
            sb.Append("update DATA_CENTER.dbo.ORIGINALLIST set TAX_PAYMENT='P',TRANS_TAXPAYMENT=rtrim(CLEARANCEWAREHOUSING)+'P' ");
            sb.Append("from [jetf].[dbo].[CainiaoTaxEdit] a,[DATA_CENTER].[dbo].[ORIGINALLIST] b ");
            sb.Append("where a.TrackingNo=b.TrackingNo and a.Upload_Ope=@Upload_Ope and a.Upload_Time=@Upload_Time ");

            using (SqlTransaction tran = conn.BeginTransaction())
            {
                using (SqlCommand cmd = new SqlCommand(sb.ToString(), conn))
                {
                    cmd.Transaction = tran;
                    try
                    {
                        cmd.Parameters.Clear();
                        cmd.CommandTimeout = 600;
                        cmd.Parameters.Add("@Upload_Time", SqlDbType.NVarChar).Value = upload_time;
                        cmd.Parameters.Add("@Upload_Ope", SqlDbType.NVarChar).Value = user_Id;
                        cmd.ExecuteNonQuery();
                        //確認寫入
                        tran.Commit();
                        resopnseModel.status = Status.success;
                    }
                    catch (Exception ex)
                    {
                        resopnseModel.status = Status.error;
                        resopnseModel.msg = ex.Message;
                        //取消寫入
                        tran.Rollback();
                    }
                }
            }
            return resopnseModel;
        }


        /// <summary>
        /// 取得菜鳥包稅稅金方式修改
        /// </summary>
        /// <param name="upload_time"></param>
        /// <param name="user_Id"></param>
        /// <returns></returns>
        public DataTableModel GetCainiaoTaxEdit(string source, string column, string upload_time, string user_Id)
        {
            DataTable dt = new DataTable();
            DataTableModel dataTableModel = new DataTableModel();
            dataTableModel.status = Status.success;
            dataTableModel.msg = "成功";
            try
            {
                StringBuilder sb = new StringBuilder();
                if (source == "Sea")
                {
                    //海運-分提單號
                    if (column == "TrackingNo")
                    {
                        sb.Append("SELECT a.TrackingNo,b.TRANS_NAME,b.TAX_PAYMENT,b.TRANS_TAXPAYMENT FROM [jetf].[dbo].[CainiaoTaxEdit] a ");
                        sb.Append("left join DATA_CENTER.dbo.SEA_ORDER_ORIGINAL b on a.TrackingNo=b.BL_NO ");
                        sb.Append("where a.Upload_Ope=@Upload_Ope and a.Upload_Time=@Upload_Time ");
                        sb.Append("group by a.Id,a.TrackingNo,b.TRANS_NAME,b.TAX_PAYMENT,b.TRANS_TAXPAYMENT ");
                        sb.Append("order by a.Id ");
                    }
                    else
                    {
                        //海運-物流貨號
                        sb.Append("SELECT a.TrackingNo,b.TRANS_NAME,b.TAX_PAYMENT,b.TRANS_TAXPAYMENT FROM [jetf].[dbo].[CainiaoTaxEdit] a ");
                        sb.Append("left join DATA_CENTER.dbo.SEA_ORDER_ORIGINAL b on a.TrackingNo=b.JETF_SERIAL ");
                        sb.Append("where a.Upload_Ope=@Upload_Ope and a.Upload_Time=@Upload_Time ");
                        sb.Append("group by a.Id,a.TrackingNo,b.TRANS_NAME,b.TAX_PAYMENT,b.TRANS_TAXPAYMENT ");
                        sb.Append("order by a.Id ");
                    }

                }
                else
                {
                    //空運
                    sb.Append("SELECT a.TrackingNo,b.TAX_PAYMENT,b.TRANS_TAXPAYMENT FROM [jetf].[dbo].[CainiaoTaxEdit] a ");
                    sb.Append("left join DATA_CENTER.dbo.ORIGINALLIST b on a.TrackingNo=b.TrackingNo ");
                    sb.Append("where a.Upload_Ope=@Upload_Ope and a.Upload_Time=@Upload_Time ");
                    sb.Append("order by a.Id ");
                }
                using (SqlDataAdapter da = new SqlDataAdapter(sb.ToString(), conn))
                {
                    da.SelectCommand.CommandTimeout = 600;
                    da.SelectCommand.Parameters.Add("@Upload_Ope", SqlDbType.NVarChar).Value = user_Id;
                    da.SelectCommand.Parameters.Add("@Upload_Time", SqlDbType.NVarChar).Value = upload_time;
                    da.Fill(dt);
                }
                dataTableModel.dt = dt;
            }
            catch (Exception ex)
            {
                dataTableModel.status = Status.error;
                dataTableModel.msg = ex.Message;
            }

            return dataTableModel;
        }

        /// <summary>
        /// 寫入上傳檔案 G類資料
        /// </summary>
        /// <param name="dt_Fee_Master"></param>
        /// <param name="userId"></param>
        ResponseModel InsertFee_MasterG(DataTable dt_Fee_Master, string dataDate, string userId)
        {
            ResponseModel resopnseModel = new ResponseModel();

            using (SqlTransaction tran = conn.BeginTransaction())
            {
                //新增FEE_MASTER
                StringBuilder sb = new StringBuilder();
                sb.Append("declare @Select_DLV_REMIT_CODE nvarchar(2) ");
                sb.Append("declare @Select_SOURCE_TYPE nvarchar(2) ");
                sb.Append("declare @Select_DATADATE nvarchar(8) ");
                sb.Append("select * from [jetf].[dbo].[FEE_MASTER] where SOURCE_TYPE='2' and DLV_INV=@DLV_INV ");
                sb.Append("if @@ROWCOUNT>0 ");
                sb.Append("begin ");
                //sb.Append(" 	insert jetf.dbo.FEE_MASTER_LOG([ID], [DATADATE], [SOURCE], [SOURCE_TYPE], [TYPE], [CUSTOMER], [MAIN_NUMBER], [TRACKINGNO], [CLEARANCE_NUMBER], [BAG_NUMBER], [TAX_NUMBER], [DLV_INV], [IN_DATE], [IN_DATETIME], [OUT_DATETIME], [COMBINE], [TAX_BASE], [TAX1], [TAX2], [CCFEE], [COD], [FEE], [INCLUDE_TAX], [RECIPIENT], [RECPHONE], [RECADDRESS], [RECID], [TO_DLV_COD], [DLV_COM], [DLV_COM_STN], [DLV_COD], [DLV_COD_CODE], [DLV_COD_TIME], [DLV_COD_OPE], [DLV_REMIT_DATE], [DLV_REMIT_AMOUT], [DLV_REMIT_AMOUT_FEE], [DLV_REMIT_CODE], [DLV_REMIT_TIME], [DLV_REMIT_OPE], [UPDATEDATE], [MODIFTYDATE], [Download], [RECORD_FEE_MASTER], [TAX_PAYER], [INS_TIME],[ARRIVAL],[CUSTOMER_COD],[TRANS_COD]) ");
                //sb.Append(" 	select [ID], [DATADATE], [SOURCE], [SOURCE_TYPE], [TYPE], [CUSTOMER], [MAIN_NUMBER], [TRACKINGNO], [CLEARANCE_NUMBER], [BAG_NUMBER], [TAX_NUMBER], [DLV_INV], [IN_DATE], [IN_DATETIME], [OUT_DATETIME], [COMBINE], [TAX_BASE], [TAX1], [TAX2], [CCFEE], [COD], [FEE], [INCLUDE_TAX], [RECIPIENT], [RECPHONE], [RECADDRESS], [RECID], [TO_DLV_COD], [DLV_COM], [DLV_COM_STN], [DLV_COD], [DLV_COD_CODE], [DLV_COD_TIME], [DLV_COD_OPE], [DLV_REMIT_DATE], [DLV_REMIT_AMOUT], [DLV_REMIT_AMOUT_FEE], [DLV_REMIT_CODE], [DLV_REMIT_TIME], [DLV_REMIT_OPE], [UPDATEDATE], [MODIFTYDATE], [Download], [RECORD_FEE_MASTER], [TAX_PAYER],getdate() as [INS_TIME],[ARRIVAL],[CUSTOMER_COD],[TRANS_COD] from jetf.dbo.FEE_MASTER where SOURCE_TYPE='2' and DLV_INV=@DLV_INV ");
                sb.Append("        delete detail from [jetf].[dbo].[FEE_MASTER_DETAIL] detail ");
                sb.Append("        inner join [jetf].[dbo].[FEE_MASTER] master on master.ID=detail.FEE_MASTER_ID ");
                sb.Append("        where master.SOURCE_TYPE='2' and master.DLV_INV=@DLV_INV ");
                sb.Append("	    delete from [jetf].[dbo].[FEE_MASTER] where SOURCE_TYPE='2' and DLV_INV=@DLV_INV ");
                sb.Append("end ");
                sb.Append("select @Select_DATADATE=DATADATE,@Select_SOURCE_TYPE=SOURCE_TYPE,@Select_DLV_REMIT_CODE=DLV_REMIT_CODE from [jetf].[dbo].[FEE_MASTER] where SOURCE_TYPE='1' and DLV_INV=@DLV_INV ");
                sb.Append("if @@ROWCOUNT>0 ");
                sb.Append("begin ");
                sb.Append("     insert FEE_MASTER_MODIFY_G([MODIFY_DATADATE], [ID], [DATADATE], [SOURCE], [SOURCE_TYPE], [TYPE], [CUSTOMER], [MAIN_NUMBER], [TRACKINGNO], [CLEARANCE_NUMBER], [BAG_NUMBER], [TAX_NUMBER], [DLV_INV], [IN_DATE], [IN_DATETIME], [OUT_DATETIME], [COMBINE], [TAX_BASE], [TAX1], [TAX2], [CCFEE], [COD], [FEE], [INCLUDE_TAX], [RECIPIENT], [RECPHONE], [RECADDRESS], [RECID], [TO_DLV_COD], [DLV_COM], [DLV_COM_STN], [DLV_COD], [DLV_COD_CODE], [DLV_COD_TIME], [DLV_COD_OPE], [DLV_REMIT_DATE], [DLV_REMIT_AMOUT], [DLV_REMIT_AMOUT_FEE], [DLV_REMIT_CODE], [DLV_REMIT_TIME], [DLV_REMIT_OPE], [UPDATEDATE], [MODIFTYDATE], [Download], [RECORD_FEE_MASTER], [TAX_PAYER], [MEMO], [INS_TIME],[ARRIVAL],[CUSTOMER_COD],[TRANS_COD]) ");
                sb.Append("     select @MODIFY_DATADATE,[ID], [DATADATE], [SOURCE], [SOURCE_TYPE], [TYPE], [CUSTOMER], [MAIN_NUMBER], [TRACKINGNO], [CLEARANCE_NUMBER], [BAG_NUMBER], [TAX_NUMBER], [DLV_INV], [IN_DATE], [IN_DATETIME], [OUT_DATETIME], [COMBINE], [TAX_BASE], [TAX1], [TAX2], [CCFEE], [COD], [FEE], [INCLUDE_TAX], [RECIPIENT], [RECPHONE], [RECADDRESS], [RECID], [TO_DLV_COD], [DLV_COM], [DLV_COM_STN], [DLV_COD], [DLV_COD_CODE], [DLV_COD_TIME], [DLV_COD_OPE], [DLV_REMIT_DATE], [DLV_REMIT_AMOUT], [DLV_REMIT_AMOUT_FEE], [DLV_REMIT_CODE], [DLV_REMIT_TIME], [DLV_REMIT_OPE], [UPDATEDATE], [MODIFTYDATE], [Download], [RECORD_FEE_MASTER], [TAX_PAYER],'刪除' as [MEMO],getdate() as [INS_TIME],[ARRIVAL],[CUSTOMER_COD],[TRANS_COD] from jetf.dbo.FEE_MASTER where SOURCE_TYPE='1' and DLV_INV=@DLV_INV ");
                sb.Append("     update [jetf].[dbo].[FEE_MASTER] set Download='0' where SOURCE_TYPE='1' and DLV_INV=@DLV_INV ");
                sb.Append("end ");
                sb.Append("     insert [jetf].[dbo].[FEE_MASTER](DATADATE,SOURCE,SOURCE_TYPE,CUSTOMER,TRACKINGNO,TYPE,DLV_INV,OUT_DATETIME,TAX1,FEE,CCFEE,COD,INCLUDE_TAX,TO_DLV_COD,RECIPIENT,TRANS_COD) ");
                sb.Append("     values(@DATADATE,@SOURCE,@SOURCE_TYPE,@CUSTOMER,@TRACKINGNO,@TYPE,@DLV_INV,@OUT_DATETIME,@TAX1,@FEE,@CCFEE,@COD,@INCLUDE_TAX,@TO_DLV_COD,@RECIPIENT,@TRANS_COD) ");
                sb.Append("     declare @FeeMasterId int=cast(scope_identity() as int) ");
                sb.Append("     insert [jetf].[dbo].[FEE_MASTER_DETAIL](FEE_MASTER_ID,MAIN_NUMBER,TRACKINGNO,CLEARANCE_NUMBER,BAG_NUMBER,TAX_NUMBER,TAX_PAYER,TAX_RECID,DLV_INV,TAX_BASE,TAX,CCFEE,COD,FEE,RECIPIENT,RECPHONE,RECADDRESS,TO_DLV_COD,TRANS_COD,CUSTOMER_COD) ");
                sb.Append("     select ID,MAIN_NUMBER,TRACKINGNO,CLEARANCE_NUMBER,BAG_NUMBER,TAX_NUMBER,TAX_PAYER,TAX_RECID,DLV_INV,TAX_BASE,TAX1,CCFEE,COD,FEE,RECIPIENT,RECPHONE,RECADDRESS,TO_DLV_COD,TRANS_COD,CUSTOMER_COD ");
                sb.Append("     from [jetf].[dbo].[FEE_MASTER] where ID=@FeeMasterId ");
                sb.Append("     insert FEE_MASTER_MODIFY_G([MODIFY_DATADATE], [ID], [DATADATE], [SOURCE], [SOURCE_TYPE], [TYPE], [CUSTOMER], [MAIN_NUMBER], [TRACKINGNO], [CLEARANCE_NUMBER], [BAG_NUMBER], [TAX_NUMBER], [DLV_INV], [IN_DATE], [IN_DATETIME], [OUT_DATETIME], [COMBINE], [TAX_BASE], [TAX1], [TAX2], [CCFEE], [COD], [FEE], [INCLUDE_TAX], [RECIPIENT], [RECPHONE], [RECADDRESS], [RECID], [TO_DLV_COD], [DLV_COM], [DLV_COM_STN], [DLV_COD], [DLV_COD_CODE], [DLV_COD_TIME], [DLV_COD_OPE], [DLV_REMIT_DATE], [DLV_REMIT_AMOUT], [DLV_REMIT_AMOUT_FEE], [DLV_REMIT_CODE], [DLV_REMIT_TIME], [DLV_REMIT_OPE], [UPDATEDATE], [MODIFTYDATE], [Download], [RECORD_FEE_MASTER], [TAX_PAYER], [MEMO], [INS_TIME],[ARRIVAL],[CUSTOMER_COD],[TRANS_COD]) ");
                sb.Append("     select @MODIFY_DATADATE,[ID], [DATADATE], [SOURCE], [SOURCE_TYPE], [TYPE], [CUSTOMER], [MAIN_NUMBER], [TRACKINGNO], [CLEARANCE_NUMBER], [BAG_NUMBER], [TAX_NUMBER], [DLV_INV], [IN_DATE], [IN_DATETIME], [OUT_DATETIME], [COMBINE], [TAX_BASE], [TAX1], [TAX2], [CCFEE], [COD], [FEE], [INCLUDE_TAX], [RECIPIENT], [RECPHONE], [RECADDRESS], [RECID], [TO_DLV_COD], [DLV_COM], [DLV_COM_STN], [DLV_COD], [DLV_COD_CODE], [DLV_COD_TIME], [DLV_COD_OPE], [DLV_REMIT_DATE], [DLV_REMIT_AMOUT], [DLV_REMIT_AMOUT_FEE], [DLV_REMIT_CODE], [DLV_REMIT_TIME], [DLV_REMIT_OPE], [UPDATEDATE], [MODIFTYDATE], [Download], [RECORD_FEE_MASTER], [TAX_PAYER],'新增' as [MEMO] ,getdate() as [INS_TIME],[ARRIVAL],[CUSTOMER_COD],[TRANS_COD] from jetf.dbo.FEE_MASTER where SOURCE_TYPE='2' and DLV_INV=@DLV_INV ");

                try
                {
                    if (dt_Fee_Master.Rows.Count > 0)
                    {
                        StringBuilder sb_Delete = new StringBuilder();
                        sb_Delete.Append("delete from [jetf].[dbo].[FEE_MASTER_MODIFY_G] where MODIFY_DATADATE=@MODIFY_DATADATE  ");
                        //刪除調整表資料
                        using (SqlCommand cmd = new SqlCommand(sb_Delete.ToString(), conn))
                        {
                            cmd.Transaction = tran;
                            cmd.Parameters.Add("@MODIFY_DATADATE", SqlDbType.NVarChar).Value = dataDate;
                            cmd.ExecuteNonQuery();
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(sb.ToString(), conn))
                    {
                        cmd.Transaction = tran;
                        for (int i = 0; i < dt_Fee_Master.Rows.Count; i++)
                        {
                            cmd.Parameters.Clear();
                            cmd.Parameters.Add("@MODIFY_DATADATE", SqlDbType.NVarChar).Value = dataDate;
                            cmd.Parameters.Add("@DATADATE", SqlDbType.NVarChar).Value = dataDate;
                            cmd.Parameters.Add("@SOURCE", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["source"].ToString();
                            cmd.Parameters.Add("@SOURCE_TYPE", SqlDbType.NVarChar).Value = "2";
                            cmd.Parameters.Add("@CUSTOMER", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["customer"].ToString();
                            cmd.Parameters.Add("@TRACKINGNO", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["trackingno"].ToString();
                            cmd.Parameters.Add("@TYPE", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["type"].ToString();
                            cmd.Parameters.Add("@DLV_INV", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["dlv_inv"].ToString();
                            cmd.Parameters.Add("@OUT_DATETIME", SqlDbType.DateTime).Value = DateTime.ParseExact(dataDate, "yyyyMMdd", CultureInfo.InvariantCulture);
                            cmd.Parameters.Add("@TAX1", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["tax1"].ToString();
                            cmd.Parameters.Add("@TAX2", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["tax2"].ToString();
                            cmd.Parameters.Add("@FEE", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["fee"].ToString();
                            cmd.Parameters.Add("@CCFEE", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["ccfee"].ToString();
                            cmd.Parameters.Add("@COD", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["cod"].ToString();
                            cmd.Parameters.Add("@INCLUDE_TAX", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["include_tax"].ToString();
                            cmd.Parameters.Add("@TO_DLV_COD", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["to_dlv_cod"].ToString();
                            cmd.Parameters.Add("@RECIPIENT", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["recipient"].ToString();
                            //G類都是跟派件收
                            cmd.Parameters.Add("@TRANS_COD", SqlDbType.NVarChar).Value = dt_Fee_Master.Rows[i]["tax1"].ToString();
                            cmd.ExecuteNonQuery();
                        }
                        //確認寫入  
                        tran.Commit();
                        resopnseModel.status = Status.success;
                    }
                }
                catch (Exception ex)
                {
                    resopnseModel.status = Status.error;
                    resopnseModel.msg = ex.Message;
                    //取消寫入
                    tran.Rollback();
                }
            }
            return resopnseModel;
        }

        /// <summary>
        /// 寫入上傳檔案 回倉重出貨明細表
        /// </summary>
        /// <param name="dt_Fee_Master"></param>
        /// <param name="userId"></param>
        ResponseModel InsertAgainCargo(DataTable dt_AgainCargo, string userId)
        {
            ResponseModel resopnseModel = new ResponseModel();

            using (SqlTransaction tran = conn.BeginTransaction())
            {
                //新增FEE_MASTER
                StringBuilder sb = new StringBuilder();

                try
                {
                    using (SqlCommand cmd = new SqlCommand(sb.ToString(), conn))
                    {
                        cmd.Transaction = tran;
                        for (int i = 0; i < dt_AgainCargo.Rows.Count; i++)
                        {
                            cmd.Parameters.Clear();
                            cmd.Parameters.Add("@RECIPIENT", SqlDbType.NVarChar).Value = dt_AgainCargo.Rows[i]["recipient"].ToString();
                            cmd.ExecuteNonQuery();
                        }
                        //確認寫入  
                        tran.Commit();
                        resopnseModel.status = Status.success;
                    }
                }
                catch (Exception ex)
                {
                    resopnseModel.status = Status.error;
                    resopnseModel.msg = ex.Message;
                    //取消寫入
                    tran.Rollback();
                }
            }
            return resopnseModel;
        }

        /// <summary>
        /// 讀取G類資料
        /// </summary>
        /// <param name="filePath"></param>
        /// <returns></returns>
        DataTable ReadExcelG(string filePath)
        {
            DataRow dr;
            DataTable dt_Data = GetDataTableG();

            bool read = false;
            string source, customer, trackingno, dlv_inv, tax, fee, cod, type, ccfee, include_tax, recipient;
            IWorkbook workBook;
            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite))
            {
                workBook = new XSSFWorkbook(fs);
            }

            var sheet = workBook.GetSheetAt(0);
            for (int i = 0; i < sheet.LastRowNum + 1; i++)
            {
                if (sheet.GetRow(i) != null)
                {
                    //倉儲
                    source = sheet.GetRow(i).GetCell(1) == null ? "" : sheet.GetRow(i).GetCell(1).ToString().Trim();
                    //客戶
                    customer = sheet.GetRow(i).GetCell(1) == null ? "" : sheet.GetRow(i).GetCell(1).ToString().Trim();
                    //分提單號  
                    trackingno = sheet.GetRow(i).GetCell(2) == null ? "" : sheet.GetRow(i).GetCell(2).ToString().Trim();
                    //派送單號
                    dlv_inv = sheet.GetRow(i).GetCell(3) == null ? "" : sheet.GetRow(i).GetCell(3).ToString().Trim();
                    //稅金
                    tax = sheet.GetRow(i).GetCell(4) == null || sheet.GetRow(i).GetCell(4).ToString().Trim() == "" ? "0" : sheet.GetRow(i).GetCell(4).ToString().Trim();
                    //報關費
                    ccfee = sheet.GetRow(i).GetCell(5) == null || sheet.GetRow(i).GetCell(5).ToString().Trim() == "" ? "0" : sheet.GetRow(i).GetCell(5).ToString().Trim();
                    //到付款
                    cod = sheet.GetRow(i).GetCell(6) == null || sheet.GetRow(i).GetCell(6).ToString().Trim() == "" ? "0" : sheet.GetRow(i).GetCell(6).ToString().Trim();
                    //代收手續
                    fee = sheet.GetRow(i).GetCell(7) == null || sheet.GetRow(i).GetCell(7).ToString().Trim() == "" ? "0" : sheet.GetRow(i).GetCell(7).ToString().Trim();
                    //if (sheet.GetRow(i).GetCell(8).CellType == CellType.Formula)
                    //{
                    //    sheet.GetRow(i).GetCell(8).SetCellType(CellType.String);
                    //}
                    //稅金類別
                    include_tax = sheet.GetRow(i).GetCell(9) == null ? "" : sheet.GetRow(i).GetCell(9).ToString().Trim();
                    //收件人
                    recipient = sheet.GetRow(i).GetCell(11) == null ? "" : sheet.GetRow(i).GetCell(11).ToString().Trim();
                    //讀到表頭 下一行開始讀取資料
                    if (sheet.GetRow(i).GetCell(2) != null && sheet.GetRow(i).GetCell(2).ToString().Trim() == "分提單號")
                    {
                        read = true;
                        continue;
                    }
                    if (read && source != "" && trackingno != "" && dlv_inv != "" && tax != "" && ccfee != "" && fee != "" && cod != "")
                    {
                        if (source == "G類")
                        {
                            source = "TPCT";
                            //type = "G";
                        }
                        //else
                        //{
                        //    type = "";
                        //}
                        type = "G";
                        dr = dt_Data.NewRow();
                        dr["source"] = source;
                        //dr["main_number"] = trackingno;
                        dr["trackingno"] = trackingno;
                        dr["type"] = type;
                        dr["dlv_inv"] = dlv_inv;
                        dr["tax1"] = tax;
                        dr["tax2"] = "0";
                        dr["ccfee"] = ccfee;
                        dr["fee"] = fee;
                        dr["cod"] = cod;
                        dr["include_tax"] = include_tax;
                        dr["recipient"] = recipient;
                        dr["to_dlv_cod"] = Convert.ToInt32(dr["tax1"]) + Convert.ToInt32(dr["cod"]) + Convert.ToInt32(dr["ccfee"]) + Convert.ToInt32(dr["fee"]);
                        dr["customer"] = customer;
                        //if (include_tax == "N")
                        //{
                        //    //dr["customer"] = "新竹物流";
                        //    //不包稅：代收貨款+稅金+手續費
                        //    //dr["to_dlv_cod"] = Convert.ToInt32(dr["tax1"]) + Convert.ToInt32(dr["cod"]) + Convert.ToInt32(dr["fee"]);
                        //}
                        //else {
                        //    //包稅：純代收貨款金額
                        //    //dr["to_dlv_cod"] = dr["cod"].ToString();
                        //}
                        dt_Data.Rows.Add(dr);
                    }
                }
            }
            return dt_Data;
        }

        /// <summary>
        /// 讀取回倉重出貨明細表
        /// </summary>
        /// <param name="filePath"></param>
        /// <returns></returns>
        DataTable ReadExcelAgainCargo(string filePath)
        {
            DataRow dr;
            DataTable dt_Data = GetDataTableG();

            bool read = false;
            string source, customer, trackingno, dlv_inv, tax, fee, cod, type, ccfee, include_tax, recipient;
            IWorkbook workBook;
            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite))
            {
                workBook = new XSSFWorkbook(fs);
            }

            var sheet = workBook.GetSheetAt(0);
            for (int i = 0; i < sheet.LastRowNum + 1; i++)
            {
                if (sheet.GetRow(i) != null)
                {
                    //倉儲
                    source = sheet.GetRow(i).GetCell(1) == null ? "" : sheet.GetRow(i).GetCell(1).ToString().Trim();
                    //客戶
                    customer = sheet.GetRow(i).GetCell(1) == null ? "" : sheet.GetRow(i).GetCell(1).ToString().Trim();
                    //分提單號  
                    trackingno = sheet.GetRow(i).GetCell(2) == null ? "" : sheet.GetRow(i).GetCell(2).ToString().Trim();
                    //派送單號
                    dlv_inv = sheet.GetRow(i).GetCell(3) == null ? "" : sheet.GetRow(i).GetCell(3).ToString().Trim();
                    //稅金
                    tax = sheet.GetRow(i).GetCell(4) == null || sheet.GetRow(i).GetCell(4).ToString().Trim() == "" ? "0" : sheet.GetRow(i).GetCell(4).ToString().Trim();
                    //報關費
                    ccfee = sheet.GetRow(i).GetCell(5) == null || sheet.GetRow(i).GetCell(5).ToString().Trim() == "" ? "0" : sheet.GetRow(i).GetCell(5).ToString().Trim();
                    //到付款
                    cod = sheet.GetRow(i).GetCell(6) == null || sheet.GetRow(i).GetCell(6).ToString().Trim() == "" ? "0" : sheet.GetRow(i).GetCell(6).ToString().Trim();
                    //代收手續
                    fee = sheet.GetRow(i).GetCell(7) == null || sheet.GetRow(i).GetCell(7).ToString().Trim() == "" ? "0" : sheet.GetRow(i).GetCell(7).ToString().Trim();
                    //if (sheet.GetRow(i).GetCell(8).CellType == CellType.Formula)
                    //{
                    //    sheet.GetRow(i).GetCell(8).SetCellType(CellType.String);
                    //}
                    //稅金類別
                    include_tax = sheet.GetRow(i).GetCell(9) == null ? "" : sheet.GetRow(i).GetCell(9).ToString().Trim();
                    //收件人
                    recipient = sheet.GetRow(i).GetCell(11) == null ? "" : sheet.GetRow(i).GetCell(11).ToString().Trim();
                    //讀到表頭 下一行開始讀取資料
                    if (sheet.GetRow(i).GetCell(2) != null && sheet.GetRow(i).GetCell(2).ToString().Trim() == "分提單號")
                    {
                        read = true;
                        continue;
                    }
                    if (read && source != "" && trackingno != "" && dlv_inv != "" && tax != "" && ccfee != "" && fee != "" && cod != "")
                    {
                        if (source == "G類")
                        {
                            source = "TPCT";
                            //type = "G";
                        }
                        //else
                        //{
                        //    type = "";
                        //}
                        type = "G";
                        dr = dt_Data.NewRow();
                        dr["source"] = source;
                        //dr["main_number"] = trackingno;
                        dr["trackingno"] = trackingno;
                        dr["type"] = type;
                        dr["dlv_inv"] = dlv_inv;
                        dr["tax1"] = tax;
                        dr["tax2"] = "0";
                        dr["ccfee"] = ccfee;
                        dr["fee"] = fee;
                        dr["cod"] = cod;
                        dr["include_tax"] = include_tax;
                        dr["recipient"] = recipient;
                        dr["to_dlv_cod"] = Convert.ToInt32(dr["tax1"]) + Convert.ToInt32(dr["cod"]) + Convert.ToInt32(dr["ccfee"]) + Convert.ToInt32(dr["fee"]);
                        dr["customer"] = customer;
                        //if (include_tax == "N")
                        //{
                        //    //dr["customer"] = "新竹物流";
                        //    //不包稅：代收貨款+稅金+手續費
                        //    //dr["to_dlv_cod"] = Convert.ToInt32(dr["tax1"]) + Convert.ToInt32(dr["cod"]) + Convert.ToInt32(dr["fee"]);
                        //}
                        //else {
                        //    //包稅：純代收貨款金額
                        //    //dr["to_dlv_cod"] = dr["cod"].ToString();
                        //}
                        dt_Data.Rows.Add(dr);
                    }
                }
            }
            return dt_Data;
        }

        DataTable GetDataTableG()
        {
            DataTable dt_Data = new DataTable();
            dt_Data.Columns.Add("source", typeof(string));//倉儲
            dt_Data.Columns.Add("customer", typeof(string));//客戶名稱
            dt_Data.Columns.Add("main_number", typeof(string));//分提單號
            dt_Data.Columns.Add("trackingno", typeof(string));//分提單號
            dt_Data.Columns.Add("type", typeof(string));//報關類型
            dt_Data.Columns.Add("dlv_inv", typeof(string));//派送單號
            dt_Data.Columns.Add("tax1", typeof(string)); //稅金1
            dt_Data.Columns.Add("tax2", typeof(string)); //稅金2
            dt_Data.Columns.Add("ccfee", typeof(string)); //報關費
            dt_Data.Columns.Add("fee", typeof(string));//手續費
            dt_Data.Columns.Add("cod", typeof(string));//代收貨款
            dt_Data.Columns.Add("include_tax", typeof(string));//是否包稅
            dt_Data.Columns.Add("to_dlv_cod", typeof(string));//總金額
            dt_Data.Columns.Add("recipient", typeof(string));//收件人
            return dt_Data;
        }
    }
}
