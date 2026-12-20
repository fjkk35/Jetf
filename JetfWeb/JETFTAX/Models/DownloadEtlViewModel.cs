using System.ComponentModel.DataAnnotations;

namespace JETFTAX.Models
{
    /// <summary>
    /// 空運物流代收檔下載及轉檔條件。
    /// </summary>
    public class DownloadEtlViewModel
    {
        [Display(Name = "日　　期")]
        public string date { get; set; }
        public string timeBetween { get; set; }
        public string company { get; set; }
        public string sTime { get; set; }
        public string eTime { get; set; }
    }
}
