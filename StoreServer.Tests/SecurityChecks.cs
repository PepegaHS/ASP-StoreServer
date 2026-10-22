using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using StoreServer.models;
using StoreServer.models.DTO;
using StoreServer.Services;

internal static class SecurityChecks
{
    public static async Task Run(IConfiguration config)
    {
        await using var db = new WebStoreContext(new DbContextOptionsBuilder<WebStoreContext>().UseSqlServer(config.GetConnectionString("con")).Options);
        var hasher = new PasswordHasher<User>();
        var password = "Check_" + Guid.NewGuid().ToString("N");
        var roles = await db.Roles.Where(x => new[] { "Admin", "User", "Operator" }.Contains(x.RoleName)).ToDictionaryAsync(x => x.RoleName);
        var users = new[] { "Admin", "User", "Operator" }.Select(role => new User { Login = "jwt_" + Guid.NewGuid().ToString("N")[..15], Role = roles[role], IsActive = true }).ToArray();
        foreach (var user in users) user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.AddRange(users); await db.SaveChangesAsync();
        using var client = new HttpClient { BaseAddress = new Uri("http://localhost:5192") };
        var tokens = new TokenService(config);
        string Token(User u) => tokens.Create(u).Token;
        async Task<HttpResponseMessage> Call(string path, int expected, string? token = null, HttpMethod? method = null, object? body = null, string? origin = null)
        {
            using var request = new HttpRequestMessage(method ?? HttpMethod.Get, path);
            if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (origin != null) request.Headers.Add("Origin", origin);
            if (body != null) request.Content = JsonContent.Create(body);
            var result = await client.SendAsync(request);
            if ((int)result.StatusCode != expected) throw new Exception($"{path}: expected {expected}, got {(int)result.StatusCode}: {await result.Content.ReadAsStringAsync()}");
            Console.WriteLine($"PASS {expected}: {method ?? HttpMethod.Get} {path}");
            return result;
        }
        try
        {
            var admin = Token(users[0]); var user = Token(users[1]); var op = Token(users[2]);
            await Call("/api/Products", 401);
            await Call("/api/Products", 200, user);
            await Call("/api/Users", 403, user);
            await Call("/api/Users", 403, op);
            await Call("/api/Users", 200, admin);
            await Call($"/api/profile/{users[1].IdUser}", 200, user);
            await Call($"/api/profile/{users[0].IdUser}", 403, user);
            await Call($"/api/profile/{users[1].IdUser}", 403, op);
            await Call($"/api/profile/{users[1].IdUser}", 200, admin);
            await Call($"/api/profile/{users[1].IdUser}", 204, user, HttpMethod.Patch, new { login = users[1].Login, idRole = users[0].IdRole });
            db.ChangeTracker.Clear();
            if ((await db.Users.FindAsync(users[1].IdUser))!.IdRole != users[1].IdRole) throw new Exception("Profile privilege escalation");
            await Call("/api/Products/2147483647", 403, user, HttpMethod.Patch, new { price = 1 });
            await Call("/api/Products/2147483647", 404, op, HttpMethod.Patch, new { price = 1 });
            var segments = user.Split('.'); segments[2] = (segments[2][0] == 'a' ? 'b' : 'a') + segments[2][1..];
            await Call("/api/Products", 401, string.Join('.', segments));
            string InvalidToken(string issuer, string audience, DateTime expires) => new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(issuer, audience, new[] { new Claim("sub", users[1].IdUser.ToString()), new Claim("role", "User") }, expires.AddMinutes(-15), expires, new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)), SecurityAlgorithms.HmacSha256)));
            await Call("/api/Products", 401, InvalidToken(config["Jwt:Issuer"]!, config["Jwt:Audience"]!, DateTime.UtcNow.AddMinutes(-1)));
            await Call("/api/Products", 401, InvalidToken("wrong", config["Jwt:Audience"]!, DateTime.UtcNow.AddMinutes(5)));
            await Call("/api/Products", 401, InvalidToken(config["Jwt:Issuer"]!, "wrong", DateTime.UtcNow.AddMinutes(5)));
            await db.Users.Where(x => x.IdUser == users[1].IdUser).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
            await Call("/api/Products", 401, user);
            await db.Users.Where(x => x.IdUser == users[1].IdUser).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, true));
            using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/Products");
            preflight.Headers.Add("Origin", "http://localhost:5173"); preflight.Headers.Add("Access-Control-Request-Method", "GET"); preflight.Headers.Add("Access-Control-Request-Headers", "authorization");
            using var cors = await client.SendAsync(preflight);
            if (!cors.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins) || origins.Single() != "http://localhost:5173") throw new Exception("Allowed origin failed");
            using var forbidden = await Call("/api/Products", 200, user, origin: "http://127.0.0.1:5173");
            if (forbidden.Headers.Contains("Access-Control-Allow-Origin")) throw new Exception("Forbidden CORS origin allowed");
            var swagger = await client.GetStringAsync("/swagger/v1/swagger.json");
            using var document = System.Text.Json.JsonDocument.Parse(swagger);
            var paths = document.RootElement.GetProperty("paths");
            if (paths.GetProperty("/api/auth/login").GetProperty("post").TryGetProperty("security", out var security) && security.GetArrayLength() > 0) throw new Exception("Anonymous endpoint locked in Swagger");
            if (!paths.GetProperty("/api/Products").GetProperty("get").TryGetProperty("security", out _)) throw new Exception("Protected endpoint unlocked in Swagger");
            using var login = await Call("/api/auth/login", 200, method: HttpMethod.Post, body: new { login = users[1].Login, password });
            var response = await login.Content.ReadFromJsonAsync<LoginResponseDTO>();
            if (string.IsNullOrEmpty(response?.AccessToken)) throw new Exception("No JWT from login");
            await Call("/api/Products", 200, response.AccessToken);
            // The last check intentionally exhausts the configured IP partition.
            bool limited = false;
            for (var i = 0; i < 6; i++)
            {
                using var attempt = await client.PostAsJsonAsync("/api/auth/login", new { login = users[1].Login, password = "incorrect" });
                if (attempt.StatusCode == HttpStatusCode.TooManyRequests) { limited = true; if (!attempt.Headers.Contains("Retry-After")) throw new Exception("No Retry-After"); break; }
                if (attempt.StatusCode != HttpStatusCode.Unauthorized) throw new Exception("Wrong credentials did not return 401");
            }
            if (!limited) throw new Exception("Login rate limit failed");
            Console.WriteLine("PASS: JWT signature/issuer/audience/expiry, active flag, roles, owner handler, privilege escalation, CORS, Swagger and 429");
        }
        finally
        {
            db.ChangeTracker.Clear();
            var ids = users.Select(x => x.IdUser).ToArray();
            await db.Users.Where(x => ids.Contains(x.IdUser)).ExecuteDeleteAsync();
            Console.WriteLine("Security test accounts removed.");
        }
    }
}
