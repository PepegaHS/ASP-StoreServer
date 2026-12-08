using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using StoreServer.models.DTO;
using StoreServer.Services;
namespace StoreServer.Controllers;

[ApiVersionNeutral]
[ApiController, Route("api/auth"), AllowAnonymous]
public class AuthController(IAuthService service) : ControllerBase
{
    [HttpPost("register"), EnableRateLimiting("Login")]
    public async Task<IActionResult> Register(RegisterDTO dto, CancellationToken ct)
    {
        try
        {
            return StatusCode(201, await service.RegisterAsync(dto, ct));
        }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }
    [HttpPost("login"), HttpPost("/login"), EnableRateLimiting("Login")]
    public async Task<IActionResult> Login(LoginDTO dto, CancellationToken ct)
    {
        var result = await service.LoginAsync(dto, ct);
        return result == null ? Unauthorized(new
        {
            error = "Неверный логин или пароль либо учётная запись отключена."
        }) : Ok(result);
    }
}
