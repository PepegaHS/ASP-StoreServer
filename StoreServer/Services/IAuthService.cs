using StoreServer.models.DTO;

namespace StoreServer.Services
{
    public interface IAuthService
    {
        Task<LoginResponseDTO> RegisterAsync(RegisterDTO dto, CancellationToken ct);
        Task<LoginResponseDTO?> LoginAsync(LoginDTO dto, CancellationToken ct);
    }
}
