using Day35Practice.Models;

namespace Day35Practice.Services;

/// <summary>
/// [PRE-BUILT] In-memory shopping cart. Scoped lifetime — one cart per circuit.
/// This is intentionally simple: a List&lt;CartItem&gt; with add/remove/clear operations.
/// Not an EF entity, not Fluxor — just plain C# to keep focus on the checkout transaction.
/// </summary>
public class CartService
{
    private readonly List<CartItem> _items = [];

    /// <summary>
    /// Add a product to the cart. If already present, increments quantity.
    /// </summary>
    public void AddItem(int productId, string productName, decimal price, int quantity = 1)
    {
        var existing = _items.FirstOrDefault(i => i.ProductId == productId);
        if (existing is not null)
        {
            var index = _items.IndexOf(existing);
            _items[index] = existing with { Quantity = existing.Quantity + quantity };
        }
        else
        {
            _items.Add(new CartItem(productId, productName, price, quantity));
        }
    }

    /// <summary>
    /// Remove a product from the cart entirely.
    /// </summary>
    public void RemoveItem(int productId)
    {
        _items.RemoveAll(i => i.ProductId == productId);
    }

    /// <summary>
    /// Clear all items from the cart.
    /// </summary>
    public void Clear()
    {
        _items.Clear();
    }

    /// <summary>
    /// Get a read-only snapshot of current cart items.
    /// </summary>
    public IReadOnlyList<CartItem> GetItems() => _items.AsReadOnly();

    /// <summary>
    /// Calculate the total price of all items in the cart.
    /// </summary>
    public decimal GetTotal() => _items.Sum(i => i.Price * i.Quantity);

    /// <summary>
    /// Check whether the cart has any items.
    /// </summary>
    public bool HasItems => _items.Count > 0;
}
