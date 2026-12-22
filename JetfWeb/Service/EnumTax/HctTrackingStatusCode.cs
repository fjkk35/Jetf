using System.ComponentModel;

namespace Service.EnumTax
{
    /// <summary>
    /// 新竹物流貨況代碼，成員名稱即為 HCT 回傳的 status_code。
    /// </summary>
    /// <remarks>
    /// 依新竹物流「貨物配送狀況串接說明文件 Ver3.0」的貨況對應表建立，註解依序為貨況說明與文件的狀態分類。
    /// </remarks>
    public enum HctTrackingStatusCode
    {
        /// <summary>
        /// 已由xx取件完成。（集貨中）
        /// </summary>
        [Description("集貨")]
        A01,

        /// <summary>
        /// 貨件已抵達xx，貨件整理中。貨物件數共N件。（集貨中）
        /// </summary>
        [Description("卸集貨")]
        A02,

        /// <summary>
        /// 貨件已由xx發出，前往配送站途中。（集貨中）
        /// </summary>
        [Description("發送")]
        A03,

        /// <summary>
        /// 貨件已抵達xx，分貨中。（配送中）
        /// </summary>
        [Description("到著")]
        A04,

        /// <summary>
        /// 貨件由xx人員配送中。（配送中）
        /// </summary>
        [Description("配送")]
        A05,

        /// <summary>
        /// 貨件由xx保管中。（配送中）
        /// </summary>
        [Description("持回")]
        A06,

        /// <summary>
        /// 取貨通知處理中（集貨中）
        /// </summary>
        [Description("派遣")]
        R01,

        /// <summary>
        /// xx取件中。（集貨中）
        /// </summary>
        [Description("支援")]
        R02,

        /// <summary>
        /// 寄貨人不在無法收件。（配送中）
        /// </summary>
        [Description("客戶不在")]
        R03,

        /// <summary>
        /// xx已至客戶端取回貨件。（集貨中）
        /// </summary>
        [Description("已取")]
        R04,

        /// <summary>
        /// xx取件中。（集貨中）
        /// </summary>
        [Description("誤派")]
        R05,

        /// <summary>
        /// 取件異常地址錯誤，xx處理中。（異常）
        /// </summary>
        [Description("址誤")]
        R06,

        /// <summary>
        /// 取件異常，貨件由其他同業取走。（異常）
        /// </summary>
        [Description("同業收取")]
        R07,

        /// <summary>
        /// 取件異常，無貨件可收。（異常）
        /// </summary>
        [Description("無貨可退")]
        R08,

        /// <summary>
        /// 取件異常，專人處理中。（配送中）
        /// </summary>
        [Description("其他")]
        R09,

        /// <summary>
        /// xx取件中。（配送中）
        /// </summary>
        [Description("預計12點前到客戶端")]
        R10,

        /// <summary>
        /// xx取件中。（配送中）
        /// </summary>
        [Description("預計15點前到客戶端")]
        R11,

        /// <summary>
        /// xx取件中。（配送中）
        /// </summary>
        [Description("預計17點前到客戶端")]
        R12,

        /// <summary>
        /// xx取件中。（配送中）
        /// </summary>
        [Description("預計17點後到客戶端")]
        R13,

        /// <summary>
        /// 該地址查無此人，確認中。（異常）
        /// </summary>
        [Description("查無此人")]
        R14,

        /// <summary>
        /// 已電話聯繫，無人接聽。（異常）
        /// </summary>
        [Description("電聯異常")]
        R15,

        /// <summary>
        /// 收件人確定保留商品，取消退貨。（異常）
        /// </summary>
        [Description("商品保留不退")]
        R16,

        /// <summary>
        /// 另約時間再次取件。（集貨中）
        /// </summary>
        [Description("約定收件")]
        R17,

        /// <summary>
        /// 收件地址為公司行號，本日休假。（配送中）
        /// </summary>
        [Description("公司行號休息")]
        R18,

        /// <summary>
        /// 廠商通知取消取件。（異常）
        /// </summary>
        [Description("派遣取消")]
        R19,

        /// <summary>
        /// xx已派遣人員取件中。（集貨中）
        /// </summary>
        [Description("派遣確認")]
        R20,

        /// <summary>
        /// 貨件已由xx送達。貨物件數共N件。（配達）
        /// </summary>
        [Description("正常配交")]
        H01,

        /// <summary>
        /// xx缺件配交。（異常）
        /// </summary>
        [Description("缺件配達")]
        H02,

        /// <summary>
        /// xx破損配交。（異常）
        /// </summary>
        [Description("破損配達")]
        H03,

        /// <summary>
        /// 送達客戶不在。（配送中）
        /// </summary>
        [Description("客戶不在")]
        H04,

        /// <summary>
        /// 收貨人地址異常。（異常）
        /// </summary>
        [Description("地址錯誤")]
        H05,

        /// <summary>
        /// 該地址查無此人。（異常）
        /// </summary>
        [Description("查無此人")]
        H06,

        /// <summary>
        /// xx短少配交。（異常）
        /// </summary>
        [Description("短少配達")]
        H07,

        /// <summary>
        /// 貨件已由xx送達。（配達）
        /// </summary>
        [Description("簽單留置")]
        H08,

        /// <summary>
        /// 與客戶另約時間配送。（配送中）
        /// </summary>
        [Description("約定再配")]
        H09,

        /// <summary>
        /// 貨件已由xx送至oo，請撥空領取。（配送中）
        /// </summary>
        [Description("店取")]
        H10,

        /// <summary>
        /// 貨件由xx店取收回。（集貨中）
        /// </summary>
        [Description("店取收回")]
        H11,

        /// <summary>
        /// 貨件由xx保管中。（異常）
        /// </summary>
        [Description("店取收回異常")]
        H12,

        /// <summary>
        /// 收貨人拒絕收件。（異常）
        /// </summary>
        [Description("拒收")]
        H13,

        /// <summary>
        /// 收件地址為公司行號，本日休假。（配送中）
        /// </summary>
        [Description("公司行號休假")]
        H14,

        /// <summary>
        /// 已電話聯繫，無人接聽。（配送中）
        /// </summary>
        [Description("電聯異常")]
        H15,

        /// <summary>
        /// 與客戶另約時間到站自領，xx保管中。（配送中）
        /// </summary>
        [Description("到站自領")]
        H16,

        /// <summary>
        /// 貨件已退回，退貨號碼為xx。（異常）
        /// </summary>
        [Description("拒收退回")]
        H17,

        /// <summary>
        /// 貨件由xx委外金門協力商人員配送中。（配送中）
        /// </summary>
        [Description("委外配送中")]
        O01,

        /// <summary>
        /// 貨件由xx委外澎湖協力商人員配送中。（配送中）
        /// </summary>
        [Description("委外配送中")]
        O02,

        /// <summary>
        /// 貨件由xx委外金門協力商人員配送中。（配送中）
        /// </summary>
        [Description("委外配送中")]
        O03,

        /// <summary>
        /// 貨件已由xx委外協力商人員配送中。（配送中）
        /// </summary>
        [Description("委外配送中")]
        O04,

        /// <summary>
        /// 貨件由xx轉運中。（配送中）
        /// </summary>
        [Description("委外配送中")]
        O05,

        /// <summary>
        /// 正常配交（已結案）
        /// </summary>
        [Description("正常配交")]
        C01,

        /// <summary>
        /// 短少配交（已結案）
        /// </summary>
        [Description("短少配交")]
        C04,

        /// <summary>
        /// 破損配交（已結案）
        /// </summary>
        [Description("破損配交")]
        C05,

        /// <summary>
        /// 查無此人（已結案）
        /// </summary>
        [Description("查無此人")]
        C06,

        /// <summary>
        /// 轉出（已結案）
        /// </summary>
        [Description("轉出")]
        C10,

        /// <summary>
        /// 不計津貼（已結案）
        /// </summary>
        [Description("不計津貼")]
        C11,

        /// <summary>
        /// 未到補銷（已結案）
        /// </summary>
        [Description("未到補銷")]
        C12,

        /// <summary>
        /// 喪失（已結案）
        /// </summary>
        [Description("喪失")]
        C13,

        /// <summary>
        /// 轉郵寄（已結案）
        /// </summary>
        [Description("轉郵寄")]
        C14,

        /// <summary>
        /// 轉加達（已結案）
        /// </summary>
        [Description("轉加達")]
        C15,

        /// <summary>
        /// 留置貨件（已結案）
        /// </summary>
        [Description("留置貨件")]
        C19,

        /// <summary>
        /// 超商店取（已結案）
        /// </summary>
        [Description("超商店取")]
        C22,

        /// <summary>
        /// 店取收回異常（已結案）
        /// </summary>
        [Description("店取收回異常")]
        C24,

        /// <summary>
        /// 店配異常（已結案）
        /// </summary>
        [Description("店配異常")]
        C25,
    }
}
