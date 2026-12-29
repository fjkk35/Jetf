using NLog;
using Dapper;
using Org.BouncyCastle.Asn1.Mozilla;
using Service.Models;
using Service.Models.ErrorOrderSend;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Service.Services.ErrorOrderSendCustomer
{
    public class ErrorOrderSendCustomerService :_BaseService
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public ErrorOrderSendCustomerService(Service.Data.JetfDbContext jetfDbContext, Service.Data.DataCenterDbContext dataCenterDbContext)
            : base(jetfDbContext, dataCenterDbContext)
        {
        }


        /// <summary>
        /// 取得客戶平台對應
        /// </summary>
        /// <returns></returns>
        public List<CustomerPlatformMapping> GetCustomerPlatformMapping()
        {
            var sqlQuery = "SELECT * FROM jetf.dbo.CustomerPlatformMapping";

            return conn.Query<CustomerPlatformMapping>(sqlQuery).ToList();
        }

        /// <summary>
        /// 新增資料
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public ResponseModel Create(CustomerPlatformMapping data)
        {
            try
            {
                var isCustomerExists = IsCustomerExists(data.Customer);

                if(isCustomerExists)
                    return new ResponseModel("客戶已存在");

                var sqlQuery = "INSERT INTO jetf.dbo.CustomerPlatformMapping (Customer, Platform) VALUES (@Customer, @Platform)";

                conn.Execute(sqlQuery, new { Customer = data.Customer, Platform = data.Platform });

                return new ResponseModel() { };
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新增資料時發生錯誤");
                return new ResponseModel(ex.Message);
            }
        }

        public ResponseModel Delete(int id)
        {
            try
            {
                var sqlQuery = "DELETE FROM jetf.dbo.CustomerPlatformMapping WHERE Id = @Id";

                conn.Execute(sqlQuery, new { Id = id });

                return new ResponseModel() { };
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "ErrorOrderSendCustomerService.Delete 發生錯誤"); 
                return new ResponseModel(ex.Message);
            }
        }

        private bool IsCustomerExists(string customer) 
        { 
            var sqlQuery = "SELECT * FROM jetf.dbo.CustomerPlatformMapping WHERE Customer = @Customer";

            var result = conn.Query<CustomerPlatformMapping>(sqlQuery, new { Customer = customer }).ToList();

            return result.Any();
        }

    }
}
