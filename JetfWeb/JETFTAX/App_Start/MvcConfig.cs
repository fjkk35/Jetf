using JETFTAX.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace JETFTAX
{
    /// <summary>MVC 的全站設定，維持升級前的 Action 名稱、資料接收規則與驗證訊息。</summary>
    internal static class MvcConfig
    {
        public static void Configure(MvcOptions options)
        {
            FilterConfig.RegisterGlobalFilters(options.Filters);

            // 網址使用完整的 Action 名稱，包含 Async 結尾。
            options.SuppressAsyncSuffixInActionNames = false;
            options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

            options.ValueProviderFactories.RemoveType<JQueryQueryStringValueProviderFactory>();
            options.ValueProviderFactories.Add(new CustomJsonValueProviderFactory());
            options.ModelBinderProviders.Insert(0, new JetfModelBinderProvider());
            options.ModelMetadataDetailsProviders.Add(new ChineseValidationMessages());
        }

        /// <summary>沒有自訂訊息的必填欄位使用中文訊息；.NET 10 只內建英文。</summary>
        private sealed class ChineseValidationMessages : IValidationMetadataProvider
        {
            public void CreateValidationMetadata(ValidationMetadataProviderContext context)
            {
                foreach (var required in context.ValidationMetadata.ValidatorMetadata.OfType<RequiredAttribute>())
                {
                    if (required.ErrorMessage == null && required.ErrorMessageResourceName == null) required.ErrorMessage = "{0} 欄位是必要項。";
                }
            }
        }
    }
}
