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
            builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
                options.InvalidModelStateResponseFactory = context => new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(
                    new { error = "Некорректные данные запроса. Проверьте обязательные поля, длину строк и диапазон чисел." }));
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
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

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
            app.UseRouting();
            app.UseCors("Frontend");
            app.Use(async (context, next) => {
                try { await next(); }
                catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
                catch (Exception ex) {
                    app.Logger.LogError(ex, "Ошибка обработки запроса");
                    if (context.Response.HasStarted) throw;
                    context.Response.Clear(); context.Response.StatusCode = 503;
                    await context.Response.WriteAsJsonAsync(new { error = "Сервис временно недоступен. Проверьте подключение к базе данных или повторите позже." });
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
