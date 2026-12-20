using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NPOI.XSSF.UserModel;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Service.Services.Job.IncomeJob
{
    /// <summary>依營收排程產生的工作表版面，繪製供 Telegram 發送的 JPEG。</summary>
    internal static class IncomeReportRenderer
    {
        // 96 DPI 下的版面尺寸，保留報表四周的白邊。
        private const int MarginX = 68;
        private const int MarginY = 73;
        private const float PixelsPerPoint = 96f / 72f;
        private const int MaxPhotoDimensionSum = 10000;
        private const int MaxPhotoBytes = 10000000;

        /// <summary>
        /// 從第一個頁籤開始，依序將指定數量的工作表繪製成 JPEG。
        /// </summary>
        /// <param name="excelPath">營收報表的 Excel 檔案路徑。</param>
        /// <param name="imagePaths">每個輸出路徑對應一個頁籤，順序須與活頁簿一致。</param>
        internal static void SaveImages(string excelPath, params string[] imagePaths)
        {
            RenderWorkbook(excelPath, imagePaths, summaryOnly: false);
        }

        /// <summary>
        /// 繪製「營收總表 2」的精簡版圖片，僅在繪圖時隱藏第一個頁籤的 C 至 G 欄及 L 至 P 欄。
        /// </summary>
        /// <param name="excelPath">營收報表的 Excel 檔案路徑。</param>
        /// <param name="imagePath">輸出 JPEG 的檔案路徑。</param>
        internal static void SaveSummaryImage(string excelPath, string imagePath)
        {
            RenderWorkbook(excelPath, new[] { imagePath }, summaryOnly: true);
        }

        /// <summary>
        /// 以唯讀方式開啟活頁簿，讓各頁籤共用公式計算器，並在繪圖結束後關閉活頁簿。
        /// </summary>
        /// <param name="excelPath">營收報表的 Excel 檔案路徑。</param>
        /// <param name="imagePaths">依頁籤順序排列的 JPEG 輸出路徑。</param>
        /// <param name="summaryOnly">為 <see langword="true"/> 時，隱藏第一個頁籤的收入明細欄位。</param>
        /// <exception cref="InvalidDataException">輸出路徑數量超過活頁簿的頁籤數量，或指定的工作表沒有可繪製的儲存格。</exception>
        private static void RenderWorkbook(string excelPath, string[] imagePaths, bool summaryOnly)
        {
            using (var input = File.OpenRead(excelPath))
            {
                var workbook = new XSSFWorkbook(input);
                try
                {
                    if (imagePaths.Length > workbook.NumberOfSheets)
                        throw new InvalidDataException("營收報表缺少要輸出的工作表。");

                    if (summaryOnly)
                    {
                        var sheet = workbook.GetSheetAt(0);
                        foreach (var column in new[] { 2, 3, 4, 5, 6, 11, 12, 13, 14, 15 })
                        {
                            sheet.SetColumnHidden(column, true);
                        }
                    }

                    var evaluator = workbook.GetCreationHelper().CreateFormulaEvaluator();
                    for (int i = 0; i < imagePaths.Length; i++)
                    {
                        DrawSheet(workbook.GetSheetAt(i), evaluator, imagePaths[i]);
                    }
                }
                finally
                {
                    workbook.Close();
                }
            }
        }

        /// <summary>
        /// 依欄寬、列高和合併範圍繪製工作表，保留四周白邊，並依 Telegram 照片尺寸限制調整比例。
        /// </summary>
        /// <param name="sheet">要繪製的工作表。</param>
        /// <param name="evaluator">目前活頁簿共用的公式計算器。</param>
        /// <param name="imagePath">輸出 JPEG 的檔案路徑。</param>
        /// <exception cref="InvalidDataException">工作表沒有可繪製的儲存格。</exception>
        private static void DrawSheet(ISheet sheet, IFormulaEvaluator evaluator, string imagePath)
        {
            var merged = GetMergedCells(sheet);
            var rows = Enumerable.Range(0, sheet.LastRowNum + 1).Select(sheet.GetRow).ToArray();
            int columns = rows.Where(row => row != null).Select(row => (int)row.LastCellNum).DefaultIfEmpty().Max();
            if (columns <= 0) throw new InvalidDataException($"工作表「{sheet.SheetName}」沒有可繪製的儲存格。");
            var x = new int[columns + 1];
            var y = new int[rows.Length + 1];
            x[0] = MarginX;
            y[0] = MarginY;

            for (int c = 0; c < columns; c++)
            {
                // NPOI 欄寬以預設字型數字寬度的 1/256 為單位，Calibri 11 約為 7 px。
                int width = sheet.IsColumnHidden(c) ? 0 : (int)Math.Round(sheet.GetColumnWidth(c) * 7d / 256);
                x[c + 1] = x[c] + width;
            }

            for (int r = 0; r < rows.Length; r++)
            {
                float points = rows[r]?.HeightInPoints ?? sheet.DefaultRowHeightInPoints;
                y[r + 1] = y[r] + (rows[r]?.ZeroHeight == true ? 0 : (int)Math.Round(points * PixelsPerPoint));
            }

            int pageWidth = x[columns] + MarginX;
            int pageHeight = y[rows.Length] + MarginY;
            // 長表加寬白邊以符合 Telegram 照片 20:1 的限制，寬高無條件進位各預留 1 px。
            int canvasWidth = Math.Max(pageWidth, (int)Math.Ceiling(pageHeight / 20d));
            float scale = Math.Min(2f, (MaxPhotoDimensionSum - 2f) / (canvasWidth + pageHeight));
            var formatter = new DataFormatter(CultureInfo.InvariantCulture);
            using (var bitmap = new SKBitmap((int)Math.Ceiling(canvasWidth * scale), (int)Math.Ceiling(pageHeight * scale),
                SKColorType.Bgra8888, SKAlphaType.Opaque))
            using (var canvas = new SKCanvas(bitmap))
            using (var typeface = GetTypeface())
            using (var font = new SKFont(typeface, 24) { Edging = SKFontEdging.Antialias, Subpixel = true, LinearMetrics = true, Hinting = SKFontHinting.None })
            using (var ink = new SKPaint { IsAntialias = true })
            using (var border = new SKPaint { Color = SKColors.Black, IsStroke = true })
            {
                canvas.Clear(SKColors.White);
                canvas.Scale(scale);
                canvas.Translate((canvasWidth - pageWidth) / 2f, 0);
                for (int r = 0; r < rows.Length; r++)
                {
                    var row = rows[r];
                    if (row == null || row.ZeroHeight) continue;

                    foreach (var cell in row.Cells)
                    {
                        int c = cell.ColumnIndex;
                        merged.TryGetValue((r, c), out var range);
                        if (range != null && (range.FirstRow != r || range.FirstColumn != c)) continue;

                        // 合併標題的首欄可能隱藏，須依整個合併範圍決定是否繪製。
                        var bounds = new SKRect(x[c], y[r], x[(range?.LastColumn ?? c) + 1], y[(range?.LastRow ?? r) + 1]);
                        if (bounds.Width <= 0 || bounds.Height <= 0) continue;

                        var style = cell.CellStyle;
                        border.StrokeWidth = Math.Max(1f / scale, style.BorderTop == BorderStyle.Thick ? 3f : 1f);
                        canvas.DrawRect(bounds, border);

                        var value = FormatCell(cell, formatter, evaluator);
                        if (value.Length == 0) continue;
                        var cellFont = sheet.Workbook.GetFontAt(style.FontIndex);
                        ink.Color = cellFont.Color == IndexedColors.Blue.Index ? SKColors.Blue : SKColors.Black;
                        font.Size = (float)cellFont.FontHeightInPoints * PixelsPerPoint;
                        DrawText(canvas, font, ink, bounds, cell, value);
                    }
                }

                canvas.Flush();
                SaveJpeg(bitmap, imagePath);
            }
        }

        /// <summary>
        /// 計算公式並套用儲存格的數字格式，取得圖片要顯示的文字。
        /// </summary>
        /// <param name="cell">要取得顯示值的儲存格。</param>
        /// <param name="formatter">依 Excel 儲存格格式處理千分位、小數與百分比的格式化工具。</param>
        /// <param name="evaluator">目前活頁簿共用的公式計算器。</param>
        /// <returns>去除尾端空白的顯示文字。公式除以零，或第六列為末列且小計循環參照時，顯示「－」。</returns>
        private static string FormatCell(ICell cell, DataFormatter formatter, IFormulaEvaluator evaluator)
        {
            // 原始公式可能沒有快取值，先算出結果，再依儲存格格式顯示。
            string value = formatter.FormatCellValue(cell, evaluator).TrimEnd();
            if (cell.CellType != CellType.Formula) return value;

            // 無明細時第 6 列的小計會引用自己。這種情形和分母為零的比率只在圖片中標示為不可用。
            if (value == FormulaError.DIV0.String ||
                (value == FormulaError.CIRCULAR_REF.String && cell.RowIndex == 5 && cell.Sheet.LastRowNum == 5))
                return "－";

            return value;
        }

        /// <summary>
        /// 將報表編碼為 JPEG。檔案過大時逐步降低品質，符合大小限制後才寫入檔案。
        /// </summary>
        /// <param name="bitmap">已完成繪製的報表點陣圖。</param>
        /// <param name="imagePath">JPEG 儲存路徑。若檔案已存在，會覆寫原檔。</param>
        /// <exception cref="InvalidOperationException">JPEG 編碼失敗，或降至最低設定品質後仍超過檔案大小限制。</exception>
        private static void SaveJpeg(SKBitmap bitmap, string imagePath)
        {
            using (var pixels = bitmap.PeekPixels())
            {
                for (int quality = 95; quality >= 65; quality -= 10)
                {
                    using (var jpeg = pixels.Encode(SKEncodedImageFormat.Jpeg, quality))
                    {
                        if (jpeg == null) throw new InvalidOperationException("營收報表 JPEG 編碼失敗。");
                        if (jpeg.Size > MaxPhotoBytes) continue;

                        using (var file = File.Create(imagePath))
                        {
                            jpeg.SaveTo(file);
                        }
                        return;
                    }
                }
            }
            throw new InvalidOperationException("營收報表超過 Telegram 照片的檔案大小限制。");
        }

        /// <summary>
        /// 建立合併儲存格的座標索引，讓繪圖時只需在每個合併範圍的左上角繪製一次。
        /// </summary>
        /// <param name="sheet">要讀取合併範圍的工作表。</param>
        /// <returns>以從零起算的（列、欄）座標為鍵，對應至該儲存格所屬的合併範圍。</returns>
        private static Dictionary<(int, int), CellRangeAddress> GetMergedCells(ISheet sheet)
        {
            var merged = new Dictionary<(int, int), CellRangeAddress>();
            for (int i = 0; i < sheet.NumMergedRegions; i++)
            {
                var range = sheet.GetMergedRegion(i);
                for (int r = range.FirstRow; r <= range.LastRow; r++)
                {
                    for (int c = range.FirstColumn; c <= range.LastColumn; c++)
                    {
                        merged.Add((r, c), range);
                    }
                }
            }
            return merged;
        }

        /// <summary>
        /// 優先使用微軟正黑體，若無法顯示報表標題的中文字，則改由系統尋找替代字型。
        /// </summary>
        /// <returns>供報表繪圖使用的字型，使用完畢後由呼叫端釋放。</returns>
        /// <exception cref="InvalidOperationException">系統找不到可用的中文字型。</exception>
        private static SKTypeface GetTypeface()
        {
            var face = SKTypeface.FromFamilyName("Microsoft JhengHei");
            if (face != null && face.ContainsGlyphs("日倉儲營收")) return face;

            face?.Dispose();
            return SKFontManager.Default.MatchCharacter('倉')
                ?? throw new InvalidOperationException("找不到可繪製營收報表的中文字型，請安裝微軟正黑體。");
        }

        /// <summary>
        /// 依儲存格的對齊方式與換行符號排版，必要時縮小字級，避免文字超出儲存格。
        /// </summary>
        /// <param name="canvas">目前工作表的繪圖畫布。</param>
        /// <param name="font">已設定儲存格字級的字型，繪製時可能調整其大小。</param>
        /// <param name="ink">已設定文字顏色的畫筆。</param>
        /// <param name="bounds">儲存格或合併範圍在畫布上的繪製區域。</param>
        /// <param name="cell">提供資料型別與對齊設定的來源儲存格。</param>
        /// <param name="value">已套用儲存格格式的顯示文字。</param>
        private static void DrawText(SKCanvas canvas, SKFont font, SKPaint ink, SKRect bounds, ICell cell, string value)
        {
            const float padding = 4;
            var lines = value.Replace("\r", "").Split('\n');
            var style = cell.CellStyle;
            bool numeric = cell.CellType == CellType.Numeric || cell.CellType == CellType.Formula;
            var align = style.Alignment == HorizontalAlignment.Center ? SKTextAlign.Center
                : style.Alignment == HorizontalAlignment.Right || (style.Alignment == HorizontalAlignment.General && numeric)
                    ? SKTextAlign.Right : SKTextAlign.Left;

            float x = align == SKTextAlign.Center ? bounds.MidX
                : align == SKTextAlign.Right ? bounds.Right - padding : bounds.Left + padding;
            float maxWidth = lines.Max(line => font.MeasureText(line));
            float available = Math.Max(1, bounds.Width - 2 * padding);
            if (maxWidth > available) font.Size *= available / maxWidth;
            font.Size = Math.Min(font.Size, bounds.Height / (1.25f * lines.Length));

            float lineHeight = font.Size * 1.25f;
            float y = style.VerticalAlignment == VerticalAlignment.Center
                ? bounds.MidY + font.Size * 0.375f - (lines.Length - 1) * lineHeight / 2
                : bounds.Bottom - font.Size / 3 - (lines.Length - 1) * lineHeight;

            canvas.Save();
            canvas.ClipRect(bounds);
            foreach (var line in lines)
            {
                canvas.DrawText(line, x, y, align, font, ink);
                y += lineHeight;
            }
            canvas.Restore();
        }
    }
}
