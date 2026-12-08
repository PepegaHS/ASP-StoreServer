namespace StoreServer.models.DTO
{
    public class PatchCartItemDTO
    {
        public int? IdCart
        {
            get; set;
        }

        public int? IdProduct
        {
            get; set;
        }

        public int? Quantity
        {
            get; set;
        }
    }
}
