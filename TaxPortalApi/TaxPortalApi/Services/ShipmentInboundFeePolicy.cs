namespace TaxPortalApi.Services;

/// <summary>
/// 貨件回倉的重出運費與手續費規則，需和 JetfWeb 的 ShipmentInboundFeePolicy 一致。
/// 只包含新竹物流重出與銷毀適用的規則，不含自提與 7-11。
/// </summary>
public static class ShipmentInboundFeePolicy
{
    /// <summary>
    /// 重出運費由收件人支付時的金額。
    /// </summary>
    public const int ConsigneeFreightFee = 120;

    private const int ProcessFee = 30;

    /// <summary>
    /// 只依重出運費判斷手續費的客戶：00043 ECMS(日本)、00041 ESMS(JP)。
    /// </summary>
    private static readonly HashSet<string> SpecialFeeCustomerCodes = ["00043", "00041"];

    /// <summary>
    /// 計算手續費：重出運費、稅金、報關費任一大於 0 收 30 元，特殊客戶只看重出運費。
    /// </summary>
    /// <param name="custCode">客戶代碼。</param>
    /// <param name="freightFee">重出運費。</param>
    /// <param name="tax">稅金。</param>
    /// <param name="ccfee">報關費。</param>
    /// <returns>手續費。</returns>
    public static int CalculateProcessFee(string? custCode, int? freightFee, int? tax, int? ccfee)
    {
        var hasFee = freightFee > 0;
        if (!SpecialFeeCustomerCodes.Contains(custCode?.Trim() ?? string.Empty))
        {
            hasFee = hasFee || tax > 0 || ccfee > 0;
        }

        return hasFee ? ProcessFee : 0;
    }
}
