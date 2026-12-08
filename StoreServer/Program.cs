using Asp.Versioning;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.OpenApi.Models;
using StoreServer.Controllers;
using StoreServer.Swagger;
using StoreServer.Security;
using StoreServer.Mapping;
using StoreServer.Repositories;
using StoreServer.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace StoreServer
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllers();
            builder.Services.AddApiVersioning(options =>
            {
                options.DefaultApiVersion = new ApiVersion(1, 0);
                options.AssumeDefaultVersionWhenUnspecified = false;
                options.ReportApiVersions = true;
                options.ApiVersionReader = new QueryStringApiVersionReader("api-version");
            })
            .AddMvc()
            .AddApiExplorer(options =>
            {
                options.GroupNameFormat = "'v'VVV";
                options.SubstituteApiVersionInUrl = false;
            });
            builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
                options.InvalidModelStateResponseFactory = context => new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(
                    new
                    {
                        error = "Некорректные данные запроса. Проверьте обязательные поля, длину строк и диапазон чисел."
                    }));
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("all", new OpenApiInfo
                {
                    Title = "StoreServer API — выбор версии в методе",
                    Version = "all",
                    Description = "Для товаров выберите api-version 1.0 или 2.0 в параметрах операции."
                });
                options.DocInclusionPredicate((documentName, description) => documentName == "all");
                options.ResolveConflictingActions(descriptions =>
                {
                    var candidates = descriptions.ToArray();
                    var actions = candidates
                        .Select(description => description.ActionDescriptor as ControllerActionDescriptor)
                        .ToArray();
                    var methods = actions.Select(action => action?.MethodInfo).Distinct().ToArray();
                    bool isSameAction = methods.Length == 1 && methods[0] != null;
                    bool isProductsGetVersions = candidates.All(description =>
                            description.HttpMethod == "GET" &&
                            string.Equals(description.RelativePath, "api/Products", StringComparison.OrdinalIgnoreCase)) &&
                        actions.All(action => action?.ControllerTypeInfo.AsType() == typeof(ProductsController) &&
                            (action.ActionName == nameof(ProductsController.GetAll) ||
                             action.ActionName == nameof(ProductsController.GetAllV2))) &&
                        methods.Length == 2;

                    if (isProductsGetVersions)
                    {
                        return candidates.First(description =>
                            ((ControllerActionDescriptor)description.ActionDescriptor).ActionName ==
                            nameof(ProductsController.GetAll));
                    }

                    if (isSameAction)
                    {
                        return candidates[0];
                    }

                    throw new InvalidOperationException(
                        "Swagger: неожиданный конфликт маршрутов: " +
                        string.Join(", ", candidates.Select(description => description.ActionDescriptor.DisplayName)));
                });
                options.OperationFilter<ApiVersionDropdownOperationFilter>();
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Вставьте access-токен"
                });
                options.OperationFilter<SwaggerAuthorizationFilter>();
            });
            builder.Services.AddDbContext<StoreServer.models.WebStoreContext>(opt =>
                opt.UseSqlServer(builder.Configuration.GetConnectionString("con")));

            builder.Services.AddScoped<ICartRepository, CartRepository>();
            builder.Services.AddScoped<ICartService, CartService>();
            builder.Services.AddScoped<ICartItemRepository, CartItemRepository>();
            builder.Services.AddScoped<ICartItemService, CartItemService>();
            builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
            builder.Services.AddScoped<ICategoryService, CategoryService>();
            builder.Services.AddScoped<IOrderRepository, OrderRepository>();
            builder.Services.AddScoped<IOrderService, OrderService>();
            builder.Services.AddScoped<IOrderItemRepository, OrderItemRepository>();
            builder.Services.AddScoped<IOrderItemService, OrderItemService>();
            builder.Services.AddScoped<IProductRepository, ProductRepository>();
            builder.Services.AddScoped<IProductService, ProductService>();
            builder.Services.AddScoped<IRoleRepository, RoleRepository>();
            builder.Services.AddScoped<IRoleService, RoleService>();
            builder.Services.AddScoped<IUserRepository, UserRepository>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<IProductReservationRepository, ProductReservationRepository>();
            builder.Services.AddScoped<IProductReservationService, ProductReservationService>();
            builder.Services.AddAutoMapper(cfg =>
            {
                var licenseKey = builder.Configuration["AutoMapper:LicenseKey"];
                if (!string.IsNullOrWhiteSpace(licenseKey))
                {
                    cfg.LicenseKey = licenseKey;
                }
            }, typeof(MappingProfile));

            builder.Services.AddStoreSecurity(builder.Configuration);
            var app = builder.Build();

            if (args.Contains("--initialize-security"))
            {
                using var scope = app.Services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<StoreServer.models.WebStoreContext>();
                new SecuritySchemaInitializer(context).InitializeAsync().GetAwaiter().GetResult();
                Console.WriteLine("Схема безопасности MSSQL обновлена.");
                return;
            }

            if (args.Contains("--create-admin"))
            {
                using var scope = app.Services.CreateScope();
                var login = builder.Configuration["Bootstrap:Login"]?.Trim();
                var password = builder.Configuration["Bootstrap:Password"];
                if (string.IsNullOrWhiteSpace(login) || login.Length < 3 || login.Length > 40 || password == null || password.Length < 8 || password.Length > 128)
                    throw new InvalidOperationException("Задайте Bootstrap:Login (3–40 символов) и Bootstrap:Password (8–128 символов) через user-secrets.");
                var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
                if (repository.FindByLoginAsync(login, default).GetAwaiter().GetResult() != null)
                    throw new InvalidOperationException("Логин занят. Существующий пользователь не изменён.");
                var role = repository.FindRoleAsync("Admin", default).GetAwaiter().GetResult()
                    ?? throw new InvalidOperationException("Сначала выполните --initialize-security.");
                scope.ServiceProvider.GetRequiredService<IUserService>().CreateAsync(
                    new StoreServer.models.DTO.CreateUserDTO { Login = login, Password = password, IdRole = role.IdRole }, default).GetAwaiter().GetResult();
                Console.WriteLine("Администратор создан. Удалите Bootstrap:Password из локальных секретов.");
                return;
            }

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("/swagger/all/swagger.json", "StoreServer API — все версии");
                });
            }

            if (!app.Environment.IsDevelopment())
                app.UseHttpsRedirection();
            app.UseRouting();
            app.UseCors("Frontend");
            app.Use(async (context, next) =>
            {
                try
                {
                    await next();
                }
                catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
                catch (Exception ex)
                {
                    app.Logger.LogError(ex, "Ошибка обработки запроса");
                    if (context.Response.HasStarted)
                        throw;
                    context.Response.Clear();
                    context.Response.StatusCode = 503;
                    await context.Response.WriteAsJsonAsync(new
                    {
                        error = "Сервис временно недоступен. Проверьте подключение к базе данных или повторите позже."
                    });
                }
            });
            app.UseAuthentication();

            app.UseAuthorization();
            app.UseRateLimiter();

            app.MapGet("/", () => Results.Text("StoreServer is running. Open /swagger for the UI.", "text/plain"));

            app.MapControllers();

            app.Run();
        }
    }
}
