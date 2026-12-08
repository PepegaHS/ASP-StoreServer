using AutoMapper;
using Microsoft.AspNetCore.Identity;
using StoreServer.models;
using StoreServer.models.DTO;
using StoreServer.Repositories;
namespace StoreServer.Services;

public class AuthService(IUserRepository repository, IMapper mapper, IPasswordHasher<User> hasher, ITokenService tokens) : IAuthService
{
    public async Task<LoginResponseDTO> RegisterAsync(RegisterDTO dto, CancellationToken ct)
    {
        if (await repository.FindByLoginAsync(dto.Login.Trim(), ct) != null)
            throw new InvalidOperationException("Этот логин уже занят.");
        var role = await repository.FindRoleAsync("User", ct) ?? throw new InvalidOperationException("Роль User не настроена в базе данных.");
        var user = new User { Login = dto.Login.Trim(), IdRole = role.IdRole, Role = role, IsActive = true };
        user.PasswordHash = hasher.HashPassword(user, dto.Password);
        await repository.AddAsync(user, ct);
        await repository.SaveChangesAsync(ct);
        return Response(user);
    }
    public async Task<LoginResponseDTO?> LoginAsync(LoginDTO dto, CancellationToken ct)
    {
        var user = await repository.FindByLoginAsync(dto.Login.Trim(), ct);
        if (user == null || !user.IsActive)
            return null;

        bool legacy = user.PasswordHash.StartsWith("$2");
        PasswordVerificationResult result;
        try
        {
            result = legacy ? (BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash) ? PasswordVerificationResult.SuccessRehashNeeded : PasswordVerificationResult.Failed)
                : hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            return null;
        }
        if (result == PasswordVerificationResult.Failed)
            return null;
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, dto.Password);
            await repository.SaveChangesAsync(ct);
        }
        return Response(user);
    }
    private LoginResponseDTO Response(User user)
    {
        var response = mapper.Map<LoginResponseDTO>(user);
        (response.AccessToken, response.ExpiresAt) = tokens.Create(user);
        return response;
    }
}
