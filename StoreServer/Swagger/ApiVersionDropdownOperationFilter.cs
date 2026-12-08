using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using StoreServer.Controllers;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace StoreServer.Swagger
{
    public sealed class ApiVersionDropdownOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (context.ApiDescription.ActionDescriptor is not ControllerActionDescriptor action ||
                action.ControllerTypeInfo.AsType() != typeof(ProductsController))
            {
                return;
            }

            operation.Parameters ??= new List<OpenApiParameter>();
            var versionParameter = operation.Parameters.FirstOrDefault(parameter =>
                parameter.Name.Equals("api-version", StringComparison.OrdinalIgnoreCase) &&
                parameter.In == ParameterLocation.Query);

            if (versionParameter == null)
            {
                versionParameter = new OpenApiParameter
                {
                    Name = "api-version",
                    In = ParameterLocation.Query
                };
                operation.Parameters.Insert(0, versionParameter);
            }

            versionParameter.Required = true;
            versionParameter.Description = "Выберите версию API 1.0 или 2.0.";
            versionParameter.Schema = new OpenApiSchema
            {
                Type = "string",
                Enum = new List<IOpenApiAny> { new OpenApiString("1.0"), new OpenApiString("2.0") },
                Default = new OpenApiString("1.0")
            };

            if (action.ActionName == nameof(ProductsController.GetAll))
            {
                operation.Description = (operation.Description ?? string.Empty) +
                    "\n\nВерсия 1.0 возвращает массив товаров. " +
                    "Версия 2.0 возвращает объект { items, total, page, pageSize }. " +
                    "В обеих версиях общее количество передаётся в X-Total-Count. " +
                    "Базовая схема ответа Swagger соответствует 1.0. " +
                    "Для просмотра ответа 2.0 выберите эту версию и выполните запрос.";
            }
        }
    }
}
