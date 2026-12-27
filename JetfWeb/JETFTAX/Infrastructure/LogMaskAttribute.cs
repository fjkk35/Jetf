using System;

namespace JETFTAX.Infrastructure
{
    /// <summary>標示不可寫入紀錄檔的參數或欄位。名稱可看出是密碼、金鑰或簽章的會自動遮蔽，不需要標示。</summary>
    [AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
    public sealed class LogMaskAttribute : Attribute
    {
    }
}
