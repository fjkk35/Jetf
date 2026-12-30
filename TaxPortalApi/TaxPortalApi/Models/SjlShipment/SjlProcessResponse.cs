namespace TaxPortalApi.Models.SjlShipment;

/// <summary>
/// 開新單號重出或銷毀的處理結果。
/// </summary>
public sealed class SjlProcessResponse
{
    /// <summary>
    /// 倉租費，計算到更新當天；免費寄存期內為 0，超過期限但尺寸不明、無法計算時為 null。
    /// </summary>
    public int? StorageFee { get; init; }
}
