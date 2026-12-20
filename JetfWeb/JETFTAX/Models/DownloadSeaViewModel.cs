using System.ComponentModel.DataAnnotations;

namespace JETFTAX.Models
{
    /// <summary>
    /// 海運物流代收檔下載條件。
    /// </summary>
    public class DownloadSeaViewModel
    {
        [Display(Name = "日　　期")]
        public string date { get; set; }
        public string taxType { get; set; }
    }
}
