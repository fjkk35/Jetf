using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Data;
using System.IO;
using System.Linq;

namespace Service.Services
{
    /// <summary>掃貨上車交接派件公司簽收單 PDF。</summary>
    public partial class CCLWorkService
    {
        Font font8, font9, font10, font11, font12, font14, font16, font18, font20, fontB18;

        /// <summary>
        /// 掃貨上車交接派件公司明細表-PDF
        /// </summary>
        /// <param name="dt"></param>
        /// <param name="dataDate"></param>
        /// <returns></returns>
        public byte[] GetPdf(DataTable dt, string dataDate)
        {
            string carNo;
            DataRow[] dr;
            FontFactory.Register(@"C:\windows\Fonts\msjh.ttc");
            font8 = FontFactory.GetFont("微軟正黑體", BaseFont.IDENTITY_H, 8f);
            font9 = FontFactory.GetFont("微軟正黑體", BaseFont.IDENTITY_H, 9f);
            font10 = FontFactory.GetFont("微軟正黑體", BaseFont.IDENTITY_H, 10f);
            font11 = FontFactory.GetFont("微軟正黑體", BaseFont.IDENTITY_H, 11f);
            font12 = FontFactory.GetFont("微軟正黑體", BaseFont.IDENTITY_H, 12f);
            font14 = FontFactory.GetFont("微軟正黑體", BaseFont.IDENTITY_H, 14f);
            font16 = FontFactory.GetFont("微軟正黑體", BaseFont.IDENTITY_H, 16f);
            font18 = FontFactory.GetFont("微軟正黑體", BaseFont.IDENTITY_H, 18f);
            font20 = FontFactory.GetFont("微軟正黑體", BaseFont.IDENTITY_H, 20f);
            fontB18 = FontFactory.GetFont("微軟正黑體", BaseFont.IDENTITY_H, 18f, Font.BOLD);

            using (MemoryStream stream = new MemoryStream())
            {
                Document pdfDoc = new Document(PageSize.A4, 0, 0, 20, 10);
                PdfWriter writer = PdfWriter.GetInstance(pdfDoc, stream);
                pdfDoc.Open();
                PdfPTable table;
                string transName;
                int page;
                int count = 100; //一頁筆數
                //派件公司分頁
                var dt_Group = from t in dt.AsEnumerable()
                               group t by new { TransName = t.Field<string>("TransName") } into g
                               orderby g.Key.TransName
                               select new
                               {
                                   TransName = g.Key.TransName,
                               };
                foreach (var item in dt_Group)
                {
                    transName = item.TransName ?? "";
                    if (transName != "")
                    {
                        dr = dt.Select($"TransName='{transName}'");
                    }
                    else
                    {
                        dr = dt.Select("TransName is null");
                    }

                    page = (int)Math.Ceiling(dr.Length / (count + 0.0));
                    for (int i = 0; i < page; i++)
                    {
                        if (i > 0)
                        {
                            pdfDoc.NewPage();
                        }
                        carNo = dr[0]["CarNo"].ToString();
                        table = new PdfPTable(new float[] { 1 });
                        table.TotalWidth = 550f;
                        table.LockedWidth = true;
                        table.AddCell(new PdfPCell(TabTitle(transName, dataDate)) { PaddingTop = 0, Border = 0 });
                        table.AddCell(new PdfPCell(TabBody(dr, i, count)) { PaddingTop = 0, Border = 0 });
                        table.AddCell(new PdfPCell(TabFooter(transName, carNo)) { PaddingTop = 0, Border = 0 });
                        pdfDoc.Add(table);
                    }
                    pdfDoc.NewPage();
                }

                pdfDoc.Close();
                return stream.ToArray();
            }
        }

        /// <summary>
        /// 掃貨上車交接派件公司明細表-PDF-標題
        /// </summary>
        /// <param name="transName"></param>
        /// <param name="dataDate"></param>
        /// <returns></returns>
        PdfPTable TabTitle(string transName, string dataDate)
        {
            PdfPTable table = new PdfPTable(new float[] { 1 });
            table.TotalWidth = 550f;
            table.LockedWidth = true;
            table.AddCell(new PdfPCell(new Phrase("捷豐 貨物轉交 簽收單", font16)) { Border = 0, MinimumHeight = 20, HorizontalAlignment = Element.ALIGN_CENTER });
            table.AddCell(new PdfPCell(new Phrase($"派件公司：{transName}", font12)) { Border = 0, MinimumHeight = 15, HorizontalAlignment = Element.ALIGN_LEFT });
            table.AddCell(new PdfPCell(new Phrase($"日期：{dataDate}", font12)) { Border = 0, MinimumHeight = 20, HorizontalAlignment = Element.ALIGN_LEFT });
            return table;
        }

        /// <summary>
        /// 掃貨上車交接派件公司明細表-PDF-內容
        /// </summary>
        /// <param name="dr"></param>
        /// <param name="page"></param>
        /// <param name="count"></param>
        /// <returns></returns>
        PdfPTable TabBody(DataRow[] dr, int page, int count)
        {
            int start = (page * count);
            int end = start + 50;
            string data, data2,field, field2;
            PdfPTable table = new PdfPTable(new float[] { 20, 90, 100, 20, 90, 100 });
            table.TotalWidth = 550;
            //table.LockedWidth = true;
            table.AddCell(new PdfPCell(new Phrase("編號", font12)) { MinimumHeight = 18, HorizontalAlignment = Element.ALIGN_CENTER });
            table.AddCell(new PdfPCell(new Phrase("交接單號", font12)) { MinimumHeight = 18, HorizontalAlignment = Element.ALIGN_CENTER });
            table.AddCell(new PdfPCell(new Phrase("外箱條碼", font12)) { MinimumHeight = 18, HorizontalAlignment = Element.ALIGN_CENTER });
            table.AddCell(new PdfPCell(new Phrase("編號", font12)) { MinimumHeight = 18, HorizontalAlignment = Element.ALIGN_CENTER });
            table.AddCell(new PdfPCell(new Phrase("交接單號", font12)) { MinimumHeight = 18, HorizontalAlignment = Element.ALIGN_CENTER });
            table.AddCell(new PdfPCell(new Phrase("外箱條碼", font12)) { MinimumHeight = 18, HorizontalAlignment = Element.ALIGN_CENTER });
            for (int i = start; i < end; i++)
            {
                data = "";
                data2 = "";
                field = "";
                field2 = "";
                if (dr.Length > i)
                {
                    data = dr[i]["Data"].ToString().Trim();
                    field = dr[i]["FIELD_X"].ToString().Trim();
                }
                if (dr.Length > i + 50)
                {
                    data2 = dr[i + 50]["Data"].ToString().Trim();
                    field2 = dr[i + 50]["FIELD_X"].ToString().Trim();
                }

                table.AddCell(new PdfPCell(new Phrase((i + 1).ToString(), font9)) { MinimumHeight = 10, HorizontalAlignment = Element.ALIGN_RIGHT });
                table.AddCell(new PdfPCell(new Phrase(data, font9)) { MinimumHeight = 10, HorizontalAlignment = Element.ALIGN_LEFT });
                table.AddCell(new PdfPCell(new Phrase(field, font9)) { MinimumHeight = 10, HorizontalAlignment = Element.ALIGN_LEFT });
                table.AddCell(new PdfPCell(new Phrase((i + 51).ToString(), font9)) { MinimumHeight = 10,HorizontalAlignment = Element.ALIGN_RIGHT });
                table.AddCell(new PdfPCell(new Phrase(data2, font9)) { MinimumHeight = 10, HorizontalAlignment = Element.ALIGN_LEFT });
                table.AddCell(new PdfPCell(new Phrase(field2, font9)) { MinimumHeight = 10, HorizontalAlignment = Element.ALIGN_LEFT });
            }
            table.AddCell(new PdfPCell(new Phrase("備註：交貨時請務必給司機簽收,並寫上交貨時間!! 謝謝", font10)) { MinimumHeight = 25, HorizontalAlignment = Element.ALIGN_LEFT, Colspan = 6 });
            return table;
        }

        /// <summary>
        /// 掃貨上車交接派件公司明細表-PDF-頁尾
        /// </summary>
        /// <param name="transName"></param>
        /// <returns></returns>
        PdfPTable TabFooter(string transName,string carNo)
        {
            PdfPTable table = new PdfPTable(new float[] { 1, 1, 1, 1});
            table.TotalWidth = 550f;
            table.LockedWidth = true;
            //table.AddCell(new PdfPCell(new Phrase("*交貨時請務必給司機簽收,並寫上交貨時間!! 謝謝", font14)) { Border = 0, PaddingTop = 10, MinimumHeight = 40, HorizontalAlignment = Element.ALIGN_LEFT, Colspan = 6 });
            //table.AddCell(new PdfPCell(new Phrase("捷豐人員\n交接簽名：", font12)) { Border = 0, MinimumHeight = 15, PaddingTop = 5, HorizontalAlignment = Element.ALIGN_LEFT, Colspan = 3 });
            //table.AddCell(new PdfPCell(new Phrase("接駁人員\n簽名：", font12)) { Border = 0, MinimumHeight = 15, PaddingTop = 5, HorizontalAlignment = Element.ALIGN_LEFT, Colspan = 3 });
            //table.AddCell(new PdfPCell(new Phrase($"{transName}\n派件人員簽收：", font12)) { Border = 0, MinimumHeight = 15, PaddingTop = 15, HorizontalAlignment = Element.ALIGN_LEFT, Colspan = 3 });
            //table.AddCell(new PdfPCell(new Phrase($"車號\n櫃號：{carNo}", font12)) { Border = 0, MinimumHeight = 15, PaddingTop = 15, HorizontalAlignment = Element.ALIGN_LEFT, Colspan = 3 });
            table.AddCell(new PdfPCell(new Phrase("捷豐人員\n交接簽名：", font10)) { Border = 0, MinimumHeight = 15, PaddingTop = 10, HorizontalAlignment = Element.ALIGN_LEFT });
            table.AddCell(new PdfPCell(new Phrase("接駁人員\n簽名：", font10)) { Border = 0, MinimumHeight = 15, PaddingTop = 10, HorizontalAlignment = Element.ALIGN_LEFT });
            table.AddCell(new PdfPCell(new Phrase($"{transName} 派件人員\n簽收：", font10)) { Border = 0, MinimumHeight = 15, PaddingTop = 10, HorizontalAlignment = Element.ALIGN_LEFT });
            table.AddCell(new PdfPCell(new Phrase($"車號\n櫃號：{carNo}", font10)) { Border = 0, MinimumHeight = 15, PaddingTop = 10, HorizontalAlignment = Element.ALIGN_LEFT });
            return table;
        }
    }
}
