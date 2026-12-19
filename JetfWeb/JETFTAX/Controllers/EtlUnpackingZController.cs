using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Models;
using Service.Models.EtlUnpackingZ;
using Service.Services;
using System;
using System.Threading.Tasks;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class EtlUnpackingZController : Controller
    {
        private readonly ICurrentUser _currentUser;
        private readonly EtlUnpackingZService _etlUnpackingZService;

        public EtlUnpackingZController(EtlUnpackingZService etlUnpackingZService, ICurrentUser currentUser)
        {
            _currentUser = currentUser;
            _etlUnpackingZService = etlUnpackingZService;
        }

        public ActionResult Upload()
        {
            return View();
        }

        /// <summary>
        /// 上傳
        /// </summary>
        /// <param name="file"></param>
        /// <param name="vm"></param>
        /// <returns></returns>
        [HttpPost]
        [UserAuthorize(Authority.UploadEtlMergeBagNo)]
        public JsonResult Upload(HttpPostedFileBase[] files)
        {
            ResponseModel resopnseModel = new ResponseModel();
            try
            {
                string fileName, filePath;
                if (files != null)
                {
                    if (files.Length > 0)
                    {
                        //查询副檔名是否都是 Csv
                        bool isCsv = files.All(file => IsCsv(file.FileName));

                        if (!isCsv)
                        {
                            resopnseModel.status = Status.error;
                            resopnseModel.msg = "副檔名需為csv";
                        }

                        if (resopnseModel.status != Status.error)
                        {
                            List<string> filePaths = new List<string>();
                            foreach (var file in files)
                            {
                                fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{DateTime.Now.ToString("yyyyMMddHHmmss")}{Path.GetExtension(file.FileName)}";
                                filePath = Path.Combine(Server.MapPath("~/UploadFIle"), fileName);
                                file.SaveAs(filePath);

                                filePaths.Add(filePath);
                            }
                            resopnseModel = _etlUnpackingZService.Upload(filePaths, _currentUser.UserId);
                        }
                    }
                }
                else
                {
                    resopnseModel.status = Status.error;
                    resopnseModel.msg = "未選擇檔案";
                }
            }
            catch (Exception ex)
            {
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel, JsonRequestBehavior.AllowGet);
        }


        /// <summary>
        /// 等待非同步艙單查詢完成後，建立 Excel 並回傳下載資訊。
        /// </summary>
        /// <param name="data">換行分隔的主提單號碼。</param>
        /// <returns>下載識別碼、檔名及錯誤訊息。</returns>
        [HttpPost]
        [UserAuthorize(Authority.UploadEtlMergeBagNo)]
        public async Task<JsonResult> Download(string data)
        {
            string handle = Guid.NewGuid().ToString();
            string fileName = $"{DateTime.Now.Date.ToString("yyyyMMdd")}空運進口貨物新艙單資料查詢.xlsx";
            string msg = "";
            try
            {
                List<string> list = data.Split('\n')
                                       .Select(line => line.Trim())
                                       .Where(line => !string.IsNullOrWhiteSpace(line))
                                       .ToList();

                IWorkbook workbook = await _etlUnpackingZService.DownloadAsync(list);

                using (MemoryStream fileStream = new MemoryStream())
                {
                    workbook.Write(fileStream);
                    TempData[handle] = fileStream.ToArray();
                }
            }
            catch (Exception ex)
            {
                msg = ex.Message;
            }

            return new JsonResult()
            {
                Data = new { fileGuid = handle, fileName = fileName, msg = msg }
            };
        }


        //判断副檔名是否Csv
        static bool IsCsv(string fileName)
        {
            return fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);
        }
    }
}
