using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using NLog;
using Service.Data;
using Service.Extensions;

namespace Service
{
    public class _BaseService : IDisposable
    {
        private readonly string key= "JETFJETFJETFJETFJETFJETFJETFJETF";
        private readonly JetfDbContext _jetfDbContext;
        private readonly DataCenterDbContext _dataCenterDbContext;
        private bool _disposed;
        private readonly Lazy<SqlConnection> _connection;

        /// <summary>每個服務各自持有連線，僅使用 EF 時不建立額外連線。</summary>
        protected SqlConnection conn => _connection.Value;

        /// <summary>需要獨立交易或並行查詢時使用，由呼叫端負責釋放。</summary>
        protected SqlConnection CreateConnection()
        {
            if (_disposed) throw new ObjectDisposedException(GetType().Name);
            return new SqlConnection(_jetfDbContext.Database.GetConnectionString());
        }

        /// <summary>
        /// 建構式
        /// </summary>
        protected _BaseService(JetfDbContext jetfDbContext, DataCenterDbContext dataCenterDbContext)
        {
            _jetfDbContext = jetfDbContext ?? throw new ArgumentNullException(nameof(jetfDbContext));
            _dataCenterDbContext = dataCenterDbContext ?? throw new ArgumentNullException(nameof(dataCenterDbContext));
            _connection = new Lazy<SqlConnection>(CreateConnection);
        }

        /// <summary>
        /// 取得目前服務所使用的 jetf DbContext。
        /// </summary>
        protected JetfDbContext JetfDb => _jetfDbContext;

        /// <summary>
        /// 取得目前服務所使用的 DATA_CENTER DbContext。
        /// </summary>
        protected DataCenterDbContext DataCenterDb => _dataCenterDbContext;

        protected Dictionary<string, string> GetAirCustomerNames(IEnumerable<string> custCodes)
        {
            var codes = (custCodes ?? Enumerable.Empty<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct()
                .ToList();

            if (!codes.Any())
            {
                return new Dictionary<string, string>();
            }

            return DataCenterDb.SysCusts
                .AsNoTracking()
                .Where(x => x.CustType == "AIR" && !string.IsNullOrEmpty(x.OldCode) && codes.Contains(x.OldCode))
                // EF Core 不會像 EF6 在資料庫內分組，因此取回後以相同規則分組，避免只有大小寫不同的代碼重複出現。
                .Select(x => new { x.OldCode, x.CustName })
                .AsEnumerable()
                .GroupBy(x => x.OldCode, DatabaseTextComparer.Instance)
                .ToDictionary(g => g.Key, g => g.Select(x => x.CustName).FirstOrDefault() ?? string.Empty, DatabaseTextComparer.Instance);
        }

        protected Dictionary<string, string> GetSeaCustomerNames(IEnumerable<string> custCodes)
        {
            var codes = (custCodes ?? Enumerable.Empty<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct()
                .ToList();

            if (!codes.Any())
            {
                return new Dictionary<string, string>();
            }

            return DataCenterDb.SysCusts
                .AsNoTracking()
                .Where(x => x.CustType == "SEA" && codes.Contains(x.CustCode))
                .Select(x => new { x.CustCode, x.CustName })
                .AsEnumerable()
                .GroupBy(x => x.CustCode, DatabaseTextComparer.Instance)
                .ToDictionary(g => g.Key, g => g.Select(x => x.CustName).FirstOrDefault() ?? string.Empty, DatabaseTextComparer.Instance);
        }

        /// <summary>
        /// 取得全部空運派件公司代號與名稱對照表。
        /// </summary>
        /// <returns>以派件公司代號為鍵、中文名稱為值的對照表。</returns>
        protected Dictionary<string, string> GetAllAirTransNames()
        {
            return JetfDb.CustomerMasters
                .AsNoTracking()
                .Where(x => x.TranType == "空運" && !string.IsNullOrEmpty(x.TransNo))
                .Select(x => new { x.TransNo, x.TransName })
                .AsEnumerable()
                .GroupBy(x => x.TransNo, DatabaseTextComparer.Instance)
                .ToDictionary(g => g.Key, g => g.Select(x => x.TransName).FirstOrDefault() ?? string.Empty, DatabaseTextComparer.Instance);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed || !disposing)
            {
                return;
            }

            // DbContext 由 Autofac 於要求或背景工作結束時統一釋放。
            if (_connection.IsValueCreated)
                _connection.Value.Dispose();
            _disposed = true;
        }


        /// <summary>
        ///  AES 加密
        /// </summary>
        /// <param name="str">明文（待加密）</param>
        /// <param name="key">密文</param>
        /// <returns></returns>
        public string AesEncrypt(string str)
        {
            if (string.IsNullOrEmpty(str)) return null;
            byte[] toEncryptArray = Encoding.UTF8.GetBytes(str);

            RijndaelManaged rm = new RijndaelManaged
            {
                Key = Encoding.UTF8.GetBytes(key),
                Mode = CipherMode.ECB,
                Padding = PaddingMode.PKCS7
            };

            ICryptoTransform cTransform = rm.CreateEncryptor();
            byte[] resultArray = cTransform.TransformFinalBlock(toEncryptArray, 0, toEncryptArray.Length);
            return Convert.ToBase64String(resultArray);
        }

        /// <summary>
        ///  AES 解密
        /// </summary>
        /// <param name="str">明文（待解密）</param>
        /// <param name="key">密文</param>
        /// <returns></returns>
        public string AesDecrypt(string str)
        {
            if (string.IsNullOrEmpty(str)) return null;
            byte[] toEncryptArray = Convert.FromBase64String(str);

            RijndaelManaged rm = new RijndaelManaged
            {
                Key = Encoding.UTF8.GetBytes(key),
                Mode = CipherMode.ECB,
                Padding = PaddingMode.PKCS7
            };

            ICryptoTransform cTransform = rm.CreateDecryptor();
            byte[] resultArray = cTransform.TransformFinalBlock(toEncryptArray, 0, toEncryptArray.Length);

            return Encoding.UTF8.GetString(resultArray);
        }

        public string ToMD5(string str)
        {
            using (var cryptoMD5 = System.Security.Cryptography.MD5.Create())
            {
                //將字串編碼成 UTF8 位元組陣列
                var bytes = Encoding.UTF8.GetBytes(str);

                //取得雜湊值位元組陣列
                var hash = cryptoMD5.ComputeHash(bytes);

                //取得 MD5
                var md5 = BitConverter.ToString(hash)
                  .Replace("-", String.Empty)
                  .ToUpper();
                return md5;
            }
        }

        /// <summary>
        /// 將排程例外寫入 LOG。
        /// </summary>
        /// <param name="jobName">排程名稱。</param>
        /// <param name="ex">例外資訊。</param>
        protected void WriteJobErrorLog(string jobName, Exception ex)
        {
            LogManager.GetLogger(GetType().FullName).Error(ex, $"排程「{jobName}」執行時發生錯誤");
        }



    }
}
