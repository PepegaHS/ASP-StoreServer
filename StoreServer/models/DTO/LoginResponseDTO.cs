namespace StoreServer.models.DTO
{
    public class LoginResponseDTO
    {
        public string AccessToken { get; set; } = "";
        public DateTime ExpiresAt
        {
            get; set;
        }
        public string Role { get; set; } = "";
        public int IdUser
        {
            get; set;
        }
        public string Login { get; set; } = null!;
        public int IdRole
        {
            get; set;
        }
    }
}
