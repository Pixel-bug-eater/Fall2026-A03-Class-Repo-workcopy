using BYSResults;
using Microsoft.EntityFrameworkCore;
using Day35Practice.Data;
using Day35Practice.Models;

namespace Day35Practice.Services;

public class CheckoutService(StoreDbContext context)
{
    private readonly StoreDbContext _context = context;

    /// <summary>
    /// [PRE-BUILT] Get all products for the catalog display.
    /// </summary>
    public async Task<List<Product>> GetProductsAsync()
    {
        return await _context.Products.ToListAsync();
    }

    /// <summary>
    /// Practice 1: Multi-step checkout with fail-fast stock validation.
    /// Implement a 6-step checkout pipeline. If any single item fails validation,
    /// the entire checkout is rejected immediately.
    /// </summary>
    /// <remarks>
    /// SQLite Note: SQLite does not support SQL Server lock hints (UPDLOCK, ROWLOCK).
    /// In production SQL Server, per-item queries would use:
    ///   SELECT * FROM Products WITH (UPDLOCK, ROWLOCK) WHERE Id = @id
    /// For this SQLite exercise, use a SERIALIZABLE transaction with simple SELECT.
    /// </remarks>
    public async Task<Result<Order>> CheckoutAsync(IReadOnlyList<CartItem> cartItems)
    {
        throw new NotImplementedException("Complete this method. See the practice walkthrough.");
    }

    /// <summary>
    /// Practice 2: Checkout with partial error accumulation.
    /// Instead of failing on the first stock issue, check ALL items and collect
    /// every stock error before deciding whether to proceed. This gives the
    /// customer a complete picture of what is unavailable.
    /// </summary>
    public async Task<Result<Order>> CheckoutWithPartialHandlingAsync(IReadOnlyList<CartItem> cartItems)
    {
        throw new NotImplementedException("Complete this method. See the practice walkthrough.");
    }
}
