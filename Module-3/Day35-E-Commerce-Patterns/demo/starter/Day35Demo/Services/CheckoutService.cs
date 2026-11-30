using BYSResults;
using Microsoft.EntityFrameworkCore;
using Day35Demo.Data;
using Day35Demo.Models;

namespace Day35Demo.Services;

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
    /// [CODE LIVE] Multi-step checkout: validate cart, lock inventory, create order,
    /// decrement stock — all inside a single transaction.
    /// Instructor implements during Exploring demo.
    ///
    /// LAB 3 NOTE: this checkout protects concurrent buyers with SERIALIZABLE isolation.
    /// Lab 3 requires the OTHER strategy — optimistic concurrency with RowVersion tokens
    /// (Day 32). They are different strategies, not two spellings of the same one; reusing
    /// the approach below will not satisfy Lab 3's concurrency requirement or its tests.
    /// </summary>
    /// <remarks>
    /// SQLite Note: SQLite does not support SQL Server lock hints (UPDLOCK, ROWLOCK).
    /// In production SQL Server, per-item queries would use:
    ///   SELECT * FROM Products WITH (UPDLOCK, ROWLOCK) WHERE Id = @id
    /// For this SQLite demo, use a SERIALIZABLE transaction with simple SELECT.
    /// </remarks>
    public async Task<Result<Order>> CheckoutAsync(IReadOnlyList<CartItem> cartItems)
    {
        throw new NotImplementedException("Instructor will implement during demo");
    }
}
