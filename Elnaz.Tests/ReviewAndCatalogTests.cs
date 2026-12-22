using Elnaz.Web.Data;
using Elnaz.Web.Models.Entities;
using Elnaz.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace Elnaz.Tests;

public class ReviewAndCatalogTests
{
    [Fact]
    public async Task AddReview_AllowedOnlyAfterOrderIsDelivered()
    {
        using var db = TestDbFactory.CreateSqliteContext(out var conn);
        using var _ = conn;
        var (user, address, _, watch) = await TestDbFactory.SeedBasicAsync(db);

        var cartService = new CartService(db);
        var orderService = new OrderService(db, cartService, NullLogger<OrderService>.Instance);
        var reviewService = new ReviewService(db);

        // Before buying
        var beforeOrder = await reviewService.AddReviewAsync(user.Id, watch.Id, 5, "Nice!");
        Assert.False(beforeOrder.Success);

        // Order placed (Pending) - still not delivered
        await cartService.AddToCartAsync(user.Id, watch.Id, 1);
        var orderRes = await orderService.PlaceOrderAsync(user.Id, address.Id);
        var beforeDelivery = await reviewService.AddReviewAsync(user.Id, watch.Id, 5, "Still pending");
        Assert.False(beforeDelivery.Success);

        // Progress to Delivered
        await orderService.UpdateOrderStatusAsync(orderRes.Order!.Id, OrderStatus.Confirmed);
        await orderService.UpdateOrderStatusAsync(orderRes.Order.Id, OrderStatus.Processing);
        await orderService.UpdateOrderStatusAsync(orderRes.Order.Id, OrderStatus.Shipped);
        await orderService.UpdateOrderStatusAsync(orderRes.Order.Id, OrderStatus.Delivered);

        var afterDelivery = await reviewService.AddReviewAsync(user.Id, watch.Id, 5, "Love the rose-gold dial!");
        Assert.True(afterDelivery.Success);

        // Duplicate review blocked
        var duplicate = await reviewService.AddReviewAsync(user.Id, watch.Id, 4, "Second review");
        Assert.False(duplicate.Success);
    }

    [Fact]
    public async Task DeleteCategory_BlockedWhenProductsExist()
    {
        using var db = TestDbFactory.CreateSqliteContext(out var conn);
        using var _ = conn;
        var (_, _, category, _) = await TestDbFactory.SeedBasicAsync(db);

        var catalog = new CatalogService(db);
        var result = await catalog.DeleteCategoryAsync(category.Id);

        Assert.False(result.Success);
        Assert.NotNull(await db.Categories.FindAsync(category.Id));
    }

    [Fact]
    public async Task DeleteProduct_DeactivatesInsteadOfDeleting_WhenOrdered()
    {
        using var db = TestDbFactory.CreateSqliteContext(out var conn);
        using var _ = conn;
        var (user, address, _, watch) = await TestDbFactory.SeedBasicAsync(db);

        var cartService = new CartService(db);
        var orderService = new OrderService(db, cartService, NullLogger<OrderService>.Instance);
        var catalog = new CatalogService(db);

        await cartService.AddToCartAsync(user.Id, watch.Id, 1);
        await orderService.PlaceOrderAsync(user.Id, address.Id);

        var deleteResult = await catalog.DeleteOrDeactivateProductAsync(watch.Id);
        Assert.True(deleteResult.Success);

        var reloaded = await db.Products.FindAsync(watch.Id);
        Assert.NotNull(reloaded);
        Assert.False(reloaded!.IsActive);
    }

    [Fact]
    public void ImageValidation_DetectsPngAndRejectsFakeBytes()
    {
        var validPng = PlaceholderImageGenerator.CreateWatchPng(0, 32);
        Assert.Equal("image/png", ImageService.DetectImageContentType(validPng));

        var fakeExeBytes = "MZThisIsNotAnImage"u8.ToArray();
        Assert.Null(ImageService.DetectImageContentType(fakeExeBytes));
    }
}
