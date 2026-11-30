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
    /// [COMPLETED] The module's SYNTHESIS: validate cart, lock inventory, create the order, and
    /// decrement stock — all inside one explicit transaction (Day 27), at SERIALIZABLE isolation for
    /// pessimistic protection (Day 34), returning a typed Result at every failure (Day 29).
    /// Instructor implements this live during the Exploring demo.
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
    /// For this SQLite demo the isolation comes from the transaction's write lock,
    /// taken at BeginTransactionAsync and database-scoped — NOT from a row lock on the SELECT.
    /// WITH (UPDLOCK, ROWLOCK) is the SQL Server mechanism that locks at SELECT time;
    /// SQLite has no per-row SELECT lock, so do not expect lock-on-SELECT behaviour here.
    /// </remarks>
    public async Task<Result<Order>> CheckoutAsync(IReadOnlyList<CartItem> cartItems)
    {
        // One result object collects every error (AddError) or the finished order (WithValue).
        var result = new Result<Order>();

        // Step 1: Validate the cart BEFORE starting the transaction.
        if (cartItems.Count == 0)
        {
            result.AddError(new Error("EmptyCart",
                "Cannot checkout with an empty cart."));
            return result;
        }

        foreach (var item in cartItems)
        {
            if (item.Quantity <= 0)
            {
                result.AddError(new Error("InvalidQuantity",
                    $"Item \"{item.ProductName}\" has invalid quantity: {item.Quantity}."));
            }
        }

        // Any validation error stops here, before a transaction is opened.
        if (result.IsFailure)
            return result;

        // Step 2: Begin a SERIALIZABLE transaction — the strictest isolation level. Checkout reads
        // stock and then writes it; Serializable stops any other transaction from changing those rows
        // (or inserting phantoms) between the read and the commit, so two buyers can't both pass the
        // stock check on the last unit. The cost is more blocking — acceptable for a checkout that runs briefly.
        using var transaction = await _context.Database
            .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        try
        {
            // Step 3: Per-item inventory read + stock check (fail-fast).
            var products = new Dictionary<int, Product>();

            foreach (var item in cartItems)
            {
                // Read this item's product by Id. EF Core hands back the tracked entity that Step 5 decrements.
                var product = await _context.Products.FirstAsync(p => p.Id == item.ProductId);

                if (product is null)
                {
                    result.AddError(new Error("ProductNotFound",
                        $"Product \"{item.ProductName}\" (ID: {item.ProductId}) no longer exists."));
                    return result;
                }

                if (product.StockQuantity < item.Quantity)
                {
                    result.AddError(new Error("InsufficientStock",
                        $"Only {product.StockQuantity} units of \"{product.Name}\" available, " +
                        $"but {item.Quantity} requested."));
                    return result;
                }

                products[item.ProductId] = product;
            }

            // Step 4: Create the Order + OrderItems.
            var order = new Order
            {
                OrderDate = DateTime.UtcNow,
                Total = cartItems.Sum(i => i.Price * i.Quantity),
                Items = cartItems.Select(i => new OrderItem
                {
                    ProductId = i.ProductId,
                    Quantity = i.Quantity,
                    UnitPrice = i.Price
                }).ToList()
            };

            // One Add tracks the Order and every OrderItem in its Items list; nothing is saved yet.
            _context.Orders.Add(order);

            // Step 5: Decrement inventory for each item.
            foreach (var item in cartItems)
            {
                // Reuse the tracked entities from Step 3 — avoids a redundant DB roundtrip.
                var product = products[item.ProductId];
                product.StockQuantity -= item.Quantity;
            }

            // Step 6: Single SaveChangesAsync — writes order creation + stock decrements.
            await _context.SaveChangesAsync();

            // Commit — all steps succeeded.
            await transaction.CommitAsync();

            // Success: attach the saved order (now carrying its database Id) to the result.
            return result.WithValue(order);
        }
        catch (Exception ex)
        {
            // Step 7: Single catch block. Rollback first, then clear tracked entities.
            await transaction.RollbackAsync();
            // Forget the failed changes so this DbContext does not try to save them again.
            _context.ChangeTracker.Clear();
            result.AddError(new Error("CheckoutFailed",
                $"Checkout failed: {ex.Message}"));
            return result;
        }
    }
}
