namespace MyPracticeHub.Models.Entities;

public class ShoppingCart
{
    public int Id { get; set; }
    public string? UserId { get; set; }
    public string? GuestCartToken { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser? User { get; set; }
    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}

public class CartItem
{
    public int Id { get; set; }
    public int ShoppingCartId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ShoppingCart ShoppingCart { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
