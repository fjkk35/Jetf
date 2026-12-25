using System;

namespace Service.Services.SearchCargo.Domain
{
    /// <summary>
    /// 配送狀態明細模型
    /// </summary>
    internal class CargoStatusDetailModel
    {
        public DateTime? TRANS_MODIFY_TIME { get; set; }
     public string TRANS_STATUS_DESC { get; set; }
    }
}
