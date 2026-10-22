namespace StoreServer.models.DTO
{
    public class LoginDTO
    {
        [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(40)]
        public string Login { get; set; } = null!;

        [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(128)]
        public string Password { get; set; } = null!;
    }
}
