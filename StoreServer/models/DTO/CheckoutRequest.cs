using System.ComponentModel.DataAnnotations;

namespace StoreServer.models.DTO;

public sealed record CheckoutLine(
    [Range(1, int.MaxValue)] int IdProduct,
    [Range(1, 999)] int Quantity,
    [Range(typeof(decimal), "0", "9999999999.99")] decimal ExpectedPrice);

public sealed record CheckoutRequest(
    [Required, MinLength(1), MaxLength(100)] CheckoutLine[] Items);
