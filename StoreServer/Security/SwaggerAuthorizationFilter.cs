using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
namespace StoreServer.Security;

public class SwaggerAuthorizationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAllowAnonymous>().Any() || !metadata.OfType<IAuthorizeData>().Any())
            return;
        operation.Security = new List<OpenApiSecurityRequirement> { new() { [new OpenApiSecurityScheme { Reference = new() { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = Array.Empty<string>() } };
        operation.Responses.TryAdd("401", new()
        {
            Description = "Требуется действительный токен"
        });
        operation.Responses.TryAdd("403", new()
        {
            Description = "Недостаточно прав"
        });
    }
}
