using System.ComponentModel.DataAnnotations;
namespace StoreServer.models.DTO;

public class RegisterDTO
{
    [Required, StringLength(40, MinimumLength = 3)] public string Login { get; set; } = "";
    [Required, StringLength(128, MinimumLength = 8)] public string Password { get; set; } = "";
}
public class ProfilePatchDTO
{
    [StringLength(40, MinimumLength = 3)]
    public string? Login
    {
        get; set;
    }
    [StringLength(128, MinimumLength = 8)]
    public string? Password
    {
        get; set;
    }
}
