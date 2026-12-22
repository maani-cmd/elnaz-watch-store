using Elnaz.Web.Models.Entities;
using Elnaz.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace Elnaz.Tests;

public class CartAndOrderTests
{
    [Fact]
    public void CalculateTotals_AppliesDeliveryFeeBelowThreshold_AndFreeAbove()
    {
        using var db = TestDbFactory.CreateSqliteContext(out var conn);
        using var _ = conn;
        var cartService = new CartService(db);

        var below = cartService.CalculateTotals(new[]
        {
            new CartItem { Quantity = 1, Product = new Product { Price = 10000m } }
        });
        Assert.Equal(10000m, below.Subtotal);
        Assert.Equal(250m, below.DeliveryFee);
        Assert.Equal(10250m, below.Total);

        var above = cartService.CalculateTotals(new[]
        {
            new CartItem { Quantity = 2, Product = new Product { Price = 15000m } }
        });
        Assert.Equal(30000m, above.Subtotal);
        Assert.Equal(0m, above.DeliveryFee);
        Assert.Equal(30000m, above.Total);
    }

    [Fact]
    public async Task PlaceOrder_ReducesStock_AndClearsCart()
    {
        using var db = TestDbFactory.CreateSqliteContext(out var conn);
        using var _ = conn;
        var (user, address, _, watch) = await TestDbFactory.SeedBasicAsync(db, price: 15000m, stock: 10);

        var cartService = new CartService(db);
        var orderService = new OrderService(db, cartService, NullLogger<OrderService>.Instance);

        await cartService.AddToCartAsync(user.Id, watch.Id, 3);
        var result = await orderService.PlaceOrderAsync(user.Id, address.Id);

        Assert.True(result.Success);
        Assert.NotNull(result.Order);
        Assert.Equal(45000m, result.Order!.TotalAmount);
        Assert.Equal(7, (await db.Products.FindAsync(watch.Id))!.Stock);
        Assert.Empty(db.CartItems.Where(ci => ci.Cart.UserId == user.Id));
    }

    [Fact]
    public async Task PlaceOrder_BlocksOverselling_WhenStockIsInsufficient()
    {
        using var db = TestDbFactory.CreateSqliteContext(out var conn);
        using var _ = conn;
        var (user, address, _, watch) = await TestDbFactory.SeedBasicAsync(db, price: 12000m, stock: 2);

        var cartService = new CartService(db);
        var orderService = new OrderService(db, cartService, NullLogger<OrderService>.Instance);

        var addTooMany = await cartService.AddToCartAsync(user.Id, watch.Id, 5);
        Assert.False(addTooMany.Success);

        // Even if cart item was manually pushed above stock, PlaceOrderAsync blocks it
        var cart = await cartService.GetOrCreateCartAsync(user.Id);
        db.CartItems.Add(new CartItem { CartId = cart.Id, ProductId = watch.Id, Quantity = 5 });
        await db.SaveChangesAsync();

        var orderResult = await orderService.PlaceOrderAsync(user.Id, address.Id);
        Assert.False(orderResult.Success);
        Assert.Equal(2, (await db.Products.FindAsync(watch.Id))!.Stock);
    }

    [Fact]
    public async Task CancelOrder_RestoresStockOnlyOnce()
    {
        using var db = TestDbFactory.CreateSqliteContext(out var conn);
        using var _ = conn;
        var (user, address, _, watch) = await TestDbFactory.SeedBasicAsync(db, price: 12000m, stock: 10);

        var cartService = new CartService(db);
        var orderService = new OrderService(db, cartService, NullLogger<OrderService>.Instance);

        await cartService.AddToCartAsync(user.Id, watch.Id, 4);
        var placed = await orderService.PlaceOrderAsync(user.Id, address.Id);
        Assert.Equal(6, (await db.Products.FindAsync(watch.Id))!.Stock);

        var cancel1 = await orderService.CancelOrderByCustomerAsync(placed.Order!.Id, user.Id);
        Assert.True(cancel1.Success);
        Assert.Equal(10, (await db.Products.FindAsync(watch.Id))!.Stock);

        // Second cancel attempt is blocked and stock stays 10
        var cancel2 = await orderService.CancelOrderByCustomerAsync(placed.Order.Id, user.Id);
        Assert.False(cancel2.Success);
        Assert.Equal(10, (await db.Products.FindAsync(watch.Id))!.Stock);
    }

    [Fact]
    public void StatusTransitions_EnforceSensibleLifecycle()
    {
        Assert.True(OrderService.IsValidStatusTransition(OrderStatus.Pending, OrderStatus.Confirmed));
        Assert.True(OrderService.IsValidStatusTransition(OrderStatus.Confirmed, OrderStatus.Processing));
        Assert.True(OrderService.IsValidStatusTransition(OrderStatus.Processing, OrderStatus.Shipped));
        Assert.True(OrderService.IsValidStatusTransition(OrderStatus.Shipped, OrderStatus.Delivered));

        // Invalid jumps / backwards / post-ship cancellation
        Assert.False(OrderService.IsValidStatusTransition(OrderStatus.Pending, OrderStatus.Delivered));
        Assert.False(OrderService.IsValidStatusTransition(OrderStatus.Shipped, OrderStatus.Cancelled));
        Assert.False(OrderService.IsValidStatusTransition(OrderStatus.Delivered, OrderStatus.Cancelled));
        Assert.False(OrderService.IsValidStatusTransition(OrderStatus.Cancelled, OrderStatus.Confirmed));
    }
}
