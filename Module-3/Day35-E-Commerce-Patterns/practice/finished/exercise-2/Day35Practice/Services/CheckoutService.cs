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
    /// [COMPLETED] Practice 1: Multi-step checkout with fail-fast stock validation.
    /// If any single item fails validation, the entire checkout is rejected immediately.
    /// </summary>
    /// <remarks>
    /// SQLite Note: SQLite does not support SQL Server lock hints (UPDLOCK, ROWLOCK).
    /// In production SQL Server, per-item queries would use:
    ///   SELECT * FROM Products WITH (UPDLOCK, ROWLOCK) WHERE Id = @id
    /// For this SQLite exercise the isolation comes from the transaction's write lock,
    /// taken at BeginTransactionAsync and database-scoped — NOT from a row lock on the SELECT.
    /// WITH (UPDLOCK, ROWLOCK) is the SQL Server mechanism that locks at SELECT time;
    /// SQLite has no per-row SELECT lock, so do not expect lock-on-SELECT behaviour here.
    /// </remarks>
    public async Task<Result<Order>> CheckoutAsync(IReadOnlyList<CartItem> cartItems)
    {
        var result = new Result<Order>();

        // Validate the cart before starting the transaction.
        if (cartItems.Count == 0)
        {
            result.AddError(new Error("EmptyCart", "Cannot checkout with an empty cart."));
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

        if (result.IsFailure)
            return result;

        // Begin a SERIALIZABLE transaction — highest isolation level.
        using var transaction = await _context.Database
            .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        try
        {
            // Per-item inventory read + stock check (fail-fast).
            // In SQL Server, you would add WITH (UPDLOCK, ROWLOCK) to each SELECT.
            var products = new Dictionary<int, Product>();

            foreach (var item in cartItems)
            {
                var product = await _context.Products
                    .FromSqlRaw("SELECT * FROM Products WHERE Id = {0}", item.ProductId)
                    .FirstOrDefaultAsync();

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

            // Create the Order + OrderItems.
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

            _context.Orders.Add(order);

            // Decrement inventory for each item.
            foreach (var item in cartItems)
            {
                // Reuse tracked entities from Step 3 — avoids redundant DB roundtrip
                var product = products[item.ProductId];
                product.StockQuantity -= item.Quantity;
            }

            // Single SaveChangesAsync — writes order creation + stock decrements.
            await _context.SaveChangesAsync();

            // Commit — all steps succeeded.
            await transaction.CommitAsync();

            return result.WithValue(order);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _context.ChangeTracker.Clear();
            result.AddError(new Error("CheckoutFailed",
                $"Checkout failed: {ex.Message}"));
            return result;
        }
    }

    /// <summary>
    /// [COMPLETED] Practice 2: Checkout with partial error accumulation.
    /// Instead of failing on the first stock issue, this method checks ALL items
    /// and collects every stock error before deciding whether to proceed.
    /// This gives the customer a complete picture of what is unavailable.
    /// </summary>
    public async Task<Result<Order>> CheckoutWithPartialHandlingAsync(IReadOnlyList<CartItem> cartItems)
    {
        var result = new Result<Order>();

        // Validate the cart before starting the transaction.
        if (cartItems.Count == 0)
        {
            result.AddError(new Error("EmptyCart", "Cannot checkout with an empty cart."));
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

        if (result.IsFailure)
            return result;

        // Begin a SERIALIZABLE transaction.
        using var transaction = await _context.Database
            .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        try
        {
            // Check ALL items — accumulate every stock error instead of failing fast.
            // This is a better user experience: the customer sees everything that
            // needs fixing in one response, not one error at a time.
            var products = new Dictionary<int, Product>();

            foreach (var item in cartItems)
            {
                var product = await _context.Products
                    .FromSqlRaw("SELECT * FROM Products WHERE Id = {0}", item.ProductId)
                    .FirstOrDefaultAsync();

                if (product is null)
                {
                    result.AddError(new Error("ProductNotFound",
                        $"Product \"{item.ProductName}\" (ID: {item.ProductId}) no longer exists."));
                    continue; // Keep checking remaining items
                }

                if (product.StockQuantity < item.Quantity)
                {
                    result.AddError(new Error("InsufficientStock",
                        $"Only {product.StockQuantity} units of \"{product.Name}\" available, " +
                        $"but {item.Quantity} requested."));
                    continue; // Keep checking remaining items
                }

                products[item.ProductId] = product;
            }

            // If ANY stock errors were found, abort the entire checkout.
            // The transaction rolls back and no inventory is modified.
            if (result.IsFailure)
                return result;

            // All items passed validation — create the order.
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

            _context.Orders.Add(order);

            // Decrement inventory for each item.
            foreach (var item in cartItems)
            {
                // Reuse tracked entities from validation — avoids redundant DB roundtrip
                var product = products[item.ProductId];
                product.StockQuantity -= item.Quantity;
            }

            // Single SaveChangesAsync — writes order creation + stock decrements.
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return result.WithValue(order);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _context.ChangeTracker.Clear();
            result.AddError(new Error("CheckoutFailed",
                $"Checkout failed: {ex.Message}"));
            return result;
        }
    }
}
