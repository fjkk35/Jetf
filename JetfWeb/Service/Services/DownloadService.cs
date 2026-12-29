using NLog;
using Service.Models;
using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Text;

namespace Service.Services
{
    public partial class DownloadService : _BaseService
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly GlobalService _globalService;

        public DownloadService(Service.Data.JetfDbContext jetfDbContext, Service.Data.DataCenterDbContext dataCenterDbContext, GlobalService globalService)
            : base(jetfDbContext, dataCenterDbContext)
        {
            _globalService = globalService;
        }

        /// <summary>
        /// 更新菜鳥海運、空運，稅金方式P
        /// </summary>
        /// <returns></returns>
        public ResponseModel UpdateCainiaoTaxEdit() {

            ResponseModel resopnse = new ResponseModel();
            DataTable dt = new DataTable();
            using (SqlDataAdapter da = new SqlDataAdapter("[jetf].[dbo].[USP_Update_CainiaoTaxEdit]", conn))
            {
                da.SelectCommand.CommandType = CommandType.StoredProcedure;
                da.SelectCommand.CommandTimeout = 600;
                da.Fill(dt);
            }

            resopnse.status = dt.Rows[0]["Status"].ToString();
            resopnse.msg = dt.Rows[0]["Message"].ToString();

            return resopnse;
        }

        /// <summary>
        /// G類稅金調整明細表
        /// </summary>
        /// <param name="sdate"></param>
        /// <param name="edate"></param>
        /// <returns></returns>
        public DataTableModel SeaModifyGReport(string sdate, string edate)
        {
            DataTableModel dataTableModel = new DataTableModel();
            try
            {
                DataTable dt = new DataTable();
                StringBuilder sb = new StringBuilder();
                sb.Append("select MODIFY_DATADATE,DATADATE,a.SOURCE,isnull(b.CUST_NAME,a.CUSTOMER) as CUST_NAME,a.TRACKINGNO,a.DLV_INV,a.TAX1,a.TAX2,a.CCFEE,a.COD,a.FEE,a.TO_DLV_COD,a.RECIPIENT,a.RECPHONE,a.INCLUDE_TAX,a.COMBINE,a.TYPE,a.DLV_COM,a.MEMO from jetf.dbo.FEE_MASTER_MODIFY_G a ");
                sb.Append("left join Data_center.dbo.sys_cust b on a.CUSTOMER=b.CUST_CODE ");
                sb.Append("where MODIFY_DATADATE between @sdate and @edate ");
                using (SqlDataAdapter da = new SqlDataAdapter(sb.ToString(), conn))
                {
                    da.SelectCommand.Parameters.Add("@sdate", SqlDbType.NVarChar).Value = sdate;
                    da.SelectCommand.Parameters.Add("@edate", SqlDbType.NVarChar).Value = edate;
                    da.Fill(dt);
                }

                //排序
                DataView dv = dt.DefaultView;
                dv.Sort = "MODIFY_DATADATE,DLV_INV,MEMO";
                dt = dv.ToTable();

                dataTableModel.status = Status.success;
                dataTableModel.dt = dt;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "G類稅金調整明細表時發生錯誤");
                dataTableModel.status = Status.error;
                dataTableModel.msg = ex.Message;
            }
            return dataTableModel;
        }

        /// <summary>
        /// 海快TPCT及TIPC稅金調整明細表
        /// </summary>
        /// <param name="sdate"></param>
        /// <param name="edate"></param>
        /// <returns></returns>
        public DataTableModel SeaModifyReport(string sdate, string edate)
        {
            DataTableModel dataTableModel = new DataTableModel();
            try
            {
                DataTable dt = new DataTable();
                StringBuilder sb = new StringBuilder();
                sb.Append("select MODIFY_DATADATE, DATA_TYPE, MAIN_NUMBER, BAG_NUMBER, MERGE_NUMBER, TAX_NUMBER, TAX_BASE, TAX_AMOUNT, FREQ_SIGN, STATUS, MODIFY_SEQ, MODIFY_FILE, MODIFY_TIME,JETF_SERIAL from jetf.dbo.FEE_MASTER_MODIFY ");
                sb.Append("where MODIFY_DATADATE between @sdate and @edate ");
                using (SqlDataAdapter da = new SqlDataAdapter(sb.ToString(), conn))
                {
                    da.SelectCommand.Parameters.Add("@sdate", SqlDbType.NVarChar).Value = sdate;
                    da.SelectCommand.Parameters.Add("@edate", SqlDbType.NVarChar).Value = edate;
                    da.Fill(dt);
                }

                //排序
                DataView dv = dt.DefaultView;
                dv.Sort = "MODIFY_DATADATE,DATA_TYPE";
                dt = dv.ToTable();

                dataTableModel.status = Status.success;
                dataTableModel.dt = dt;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "海快TPCT及TIPC稅金調整明細表時發生錯誤");
                dataTableModel.status = Status.error;
                dataTableModel.msg = ex.Message;
            }
            return dataTableModel;
        }
    }
}
