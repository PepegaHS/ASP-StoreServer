namespace StoreServer.models.DTO
{
    public class CartSummaryDTO
    {
        public int IdCart
        {
            get; set;
        }
        public int IdUser
        {
            get; set;
        }
        public DateTime CreatedAt
        {
            get; set;
        }
    }
}
