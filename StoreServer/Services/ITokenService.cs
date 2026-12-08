using StoreServer.models;
namespace StoreServer.Services;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) Create(User user);
}
