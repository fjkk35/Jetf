using System.ComponentModel.DataAnnotations;

namespace JETFTAX.Models
{
    /// <summary>
    /// G 類資料上傳條件。
    /// </summary>
    public class SeataxViewModel
    {
        [Display(Name = "日　　期")]
        public string date { get; set; }
    }
}
