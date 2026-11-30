namespace Day35Practice.Models;

/// <summary>
/// Simple in-memory cart item. Not an EF entity — used only by CartService.
/// </summary>
public record CartItem(int ProductId, string ProductName, decimal Price, int Quantity);
