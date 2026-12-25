using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Service.Models.SeaClearanceCustomer
{
    /// <summary>
    /// 海快後段客戶模型
    /// </summary>
    public class SeaClearanceCustomerModel
    {
        public string Cust_Code { get; set; }
        public string Cust_Name { get; set; }
    }

    /// <summary>
    /// 可用客戶模型（來源自 DATA_CENTER）
    /// </summary>
    public class AvailableCustomerModel
    {
        public string Cust_Code { get; set; }
        public string Cust_Name { get; set; }
        public bool IsSelected { get; set; }
    }

    /// <summary>
    /// 批量操作請求模型
    /// </summary>
    public class CustomerBatchOperationModel
    {
        public List<string> CustomerCodes { get; set; }
        public string Operation { get; set; } // "Add" 或 "Delete"
    }
}