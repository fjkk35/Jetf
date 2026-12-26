using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using TaxPortalApi.Infrastructure.Security;

namespace TaxPortalApi.Infrastructure.OpenApi;

/// <summary>
/// 在需要捷利簽章的操作上標示時間戳與簽章 Header。
/// </summary>
public sealed class SjlSignatureOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (!context.ApiDescription.ActionDescriptor.EndpointMetadata.OfType<TypeFilterAttribute<SjlSignatureFilter>>().Any())
        {
            return;
        }

        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = SjlSignatureFilter.TimestampHeader,
            In = ParameterLocation.Header,
            Required = true,
            Description = "呼叫當下的 UTC Unix Timestamp，單位為秒，與伺服器時間相差 180 秒內有效",
            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
        });
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = SjlSignatureFilter.SignatureHeader,
            In = ParameterLocation.Header,
            Required = true,
            Description = "HMAC-SHA256 簽章，64 個十六進位字元",
            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
        });
    }
}
