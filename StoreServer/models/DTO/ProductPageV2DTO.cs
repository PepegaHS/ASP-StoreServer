namespace StoreServer.models.DTO
{
    public class ProductPageV2DTO
    {
        public List<ProductDTO> Items { get; set; } = new();
        public int Total
        {
            get; set;
        }
        public int Page
        {
            get; set;
        }
        public int PageSize
        {
            get; set;
        }
    }
}
