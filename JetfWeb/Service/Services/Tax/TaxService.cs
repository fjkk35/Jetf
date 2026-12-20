using Service.Models.Tax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Service.Services.Tax
{
    public class TaxService
    {
        /// <summary>
        /// 取得菜鳥P尊榮服務稅金
        /// </summary>
        /// <returns></returns>
        public TaxData GetTaxP(TaxCalculationInput input)
        {
            var taxData = new TaxData();
            var tax1 = input?.Tax1 ?? 0;
            var tax2 = input?.Tax2 ?? 0;
            var cod = input?.Cod ?? 0;
            var fee = input?.Fee ?? 0;

            //菜鳥只付1000，超過的請派件公司收
            if (tax1 + tax2 > 1000)
            {
                //跟派件收
                taxData.TransCod = (tax1 + tax2) - 1000;

                //跟客戶收
                taxData.CustomerCod = 1000;
                taxData.CustomerTax = 1000;

                taxData.ToDlvCod = taxData.TransCod + cod + fee;
            }
            else
            {
                //跟派件收
                taxData.TransCod = 0;

                //跟客戶收
                taxData.CustomerCod = tax1 + tax2;
                taxData.CustomerTax = tax1 + tax2;

                taxData.ToDlvCod = cod;
            }

            return taxData;
        }

        /// <summary>
        /// 取得稅金N
        /// </summary>
        /// <returns></returns>
        public TaxData GetTaxN(TaxCalculationInput input)
        {
            var taxData = new TaxData();
            var tax1 = input?.Tax1 ?? 0;
            var tax2 = input?.Tax2 ?? 0;
            var cod = input?.Cod ?? 0;
            var fee = input?.Fee ?? 0;

            //跟派件收
            taxData.TransCod = tax1 + tax2;

            //跟客戶收
            taxData.CustomerCod = 0;
            taxData.CustomerTax = 0;

            //不包稅：代收貨款+稅金+手續費
            taxData.ToDlvCod = tax1 + tax2 + cod + fee;

            return taxData;
        }

        /// <summary>
        /// 取得稅金C
        /// </summary>
        /// <returns></returns>
        public TaxData GetTaxC(TaxCalculationInput input)
        {
            var taxData = new TaxData();
            var tax1 = input?.Tax1 ?? 0;
            var tax2 = input?.Tax2 ?? 0;
            var cod = input?.Cod ?? 0;

            //跟派件收
            taxData.TransCod = 0;

            //跟客戶收
            taxData.CustomerCod = tax1 + tax2;
            taxData.CustomerTax = tax1 + tax2;

            taxData.ToDlvCod = cod;

            return taxData;
        }

        /// <summary>
        /// 取得稅金D
        /// </summary>
        /// <returns></returns>
        public TaxData GetTaxD(TaxCalculationInput input)
        {
            var taxData = new TaxData();
            var tax1 = input?.Tax1 ?? 0;
            var tax2 = input?.Tax2 ?? 0;
            var cod = input?.Cod ?? 0;

            //跟派件收
            taxData.TransCod = tax1 + tax2;

            //跟客戶收
            taxData.CustomerCod = 0;
            taxData.CustomerTax = 0;

            taxData.ToDlvCod = cod;

            return taxData;
        }

        /// <summary>
        /// 取得稅金Y
        /// </summary>
        /// <returns></returns>
        public TaxData GetTaxY(TaxCalculationInput input)
        {
            var taxData = new TaxData();
            var tax1 = input?.Tax1 ?? 0;
            var tax2 = input?.Tax2 ?? 0;
            var cod = input?.Cod ?? 0;

            //跟派件收
            taxData.TransCod = 0;

            //跟客戶收
            taxData.CustomerCod = tax1 + tax2;
            taxData.CustomerTax = tax1 + tax2;

            taxData.ToDlvCod = cod;

            return taxData;
        }

        /// <summary>
        /// 是否海運特殊客戶
        /// </summary>
        /// <returns></returns>
        public bool IsSeaSpecial(IEnumerable<string> customerSpecialPhones, string company, string phone)
        {
            var recphone = NormalizePhone(phone);
            if (string.IsNullOrEmpty(recphone))
            {
                return false;
            }

            var phones = customerSpecialPhones ?? Enumerable.Empty<string>();
            var hasMatchedPhone = phones.Any(x => !string.IsNullOrWhiteSpace(x) && x.IndexOf(recphone, StringComparison.OrdinalIgnoreCase) >= 0);
            return hasMatchedPhone && company == "新竹物流";
        }

        private static string NormalizePhone(string phone)
        {
            var recphone = Regex.Replace(phone ?? string.Empty, "[^0-9]", string.Empty);
            if (recphone.Length > 9)
            {
                recphone = recphone.Substring(recphone.Length - 9, 9);
            }

            return recphone;
        }
    }
}
