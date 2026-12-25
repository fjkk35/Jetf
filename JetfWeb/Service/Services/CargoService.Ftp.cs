using FluentFTP;
using System;
using System.Collections.Generic;
using System.Data;
using System.Net;

namespace Service.Services
{
    /// <summary>從內部 FTP 取得稅單與簽收單檔案。</summary>
    public partial class CargoService
    {
        private const string FtpHost = "192.168.1.5";

        /// <summary>取得稅單 PDF；查無稅單時回傳 null。</summary>
        /// <param name="taxNumber">稅單號碼。</param>
        /// <returns>PDF 內容。</returns>
        public byte[] GetTaxPdf(string taxNumber)
        {
            using (var ftp = ConnectFtp("tax_user", "a5d+46b2j59"))
            {
                var filePath = GetClearance_Tax_Pdf(taxNumber);
                if (filePath == "") return null;

                ftp.DownloadBytes(out var content, filePath);
                return content ?? throw new InvalidOperationException("稅單檔案下載失敗");
            }
        }

        /// <summary>取得簽收單圖片；下載不到的檔案略過。</summary>
        /// <param name="cargoNumber">貨號。</param>
        /// <returns>圖片內容。</returns>
        public List<byte[]> GetSignReceipts(string cargoNumber)
        {
            var files = new List<byte[]>();
            using (var ftp = ConnectFtp("sign_user", "b9Q5-841ph66"))
            {
                foreach (DataRow row in GetCargo_Sign_Receipt(cargoNumber).Rows)
                {
                    ftp.DownloadBytes(out var content, row["FilePath"].ToString());
                    if (content != null) files.Add(content);
                }
            }
            return files;
        }

        private static FtpClient ConnectFtp(string user, string password)
        {
            var ftp = new FtpClient { Host = FtpHost, Credentials = new NetworkCredential(user, password) };
            ftp.Connect();
            return ftp;
        }
    }
}
