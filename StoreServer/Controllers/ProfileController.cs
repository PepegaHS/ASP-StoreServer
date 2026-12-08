using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreServer.Services;
using StoreServer.Security;
using StoreServer.models.DTO;
namespace StoreServer.Controllers;

[ApiVersionNeutral]
[ApiController, Route("api/profile"), Authorize(Policy = "Profiles")]
public class ProfileController(IUserService service, IAuthorizationService authorization) : ControllerBase
{
    [HttpGet("me")]
    public Task<IActionResult> Me(CancellationToken ct) => Get(int.Parse(User.FindFirst("sub")!.Value), ct);
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        if (!(await authorization.AuthorizeAsync(User, new OwnedResource(id), "OwnResource")).Succeeded)
            return Forbid();
        var user = await service.GetByIdAsync(id, ct);
        return user == null ? NotFound(new
        {
            error = "Пользователь не найден."
        }) : Ok(user);
    }
    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Patch(int id, ProfilePatchDTO dto, CancellationToken ct)
    {
        if (!(await authorization.AuthorizeAsync(User, new OwnedResource(id), "OwnResource")).Succeeded)
            return Forbid();
        try
        {
            var result = await service.PatchAsync(id, new PatchUserDTO { Login = dto.Login, Password = dto.Password }, ct);
            return result == null ? NotFound(new
            {
                error = "Пользователь не найден."
            }) : NoContent();
        }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }
}
