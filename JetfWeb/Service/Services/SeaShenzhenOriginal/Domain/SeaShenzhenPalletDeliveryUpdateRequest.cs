namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 修改轉棧板配送的輸入資料；欄位與新增相同，另需指定要修改的資料。
    /// </summary>
    public class SeaShenzhenPalletDeliveryUpdateRequest : SeaShenzhenPalletDeliveryCreateRequest
    {
        /// <summary>
        /// 要修改的轉棧板配送流水號。
        /// </summary>
        public int Id { get; set; }
    }
}
