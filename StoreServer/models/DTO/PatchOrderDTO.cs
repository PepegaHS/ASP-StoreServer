namespace StoreServer.models.DTO
{
    public class PatchOrderDTO
    {
        public int? IdUser
        {
            get; set;
        }

        public DateTime? OrderDate
        {
            get; set;
        }

        public decimal? TotalAmount
        {
            get; set;
        }

        public string? OrderStatus
        {
            get; set;
        }
    }
}
