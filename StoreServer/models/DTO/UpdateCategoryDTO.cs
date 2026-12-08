namespace StoreServer.models.DTO
{
    public class UpdateCategoryDTO
    {

        public string CategoryName { get; set; } = null!;

        public string? CategoryDescription
        {
            get; set;
        }
    }
}
