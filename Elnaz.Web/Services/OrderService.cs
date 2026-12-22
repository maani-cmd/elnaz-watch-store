using Elnaz.Web.Data;
using Elnaz.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Elnaz.Web.Services;

public record OrderPlaceResult(bool Success, string Message, Order? Order = null);

public interface IOrderService
{
    Task<OrderPlaceResult> PlaceOrderAsync(string userId, int addressId);
    Task<List<Order>> GetUserOrdersAsync(string userId);
    Task<Order?> GetOrderDetailsForUserAsync(int orderId, string userId);
    Task<Order?> GetOrderDetailsForAdminAsync(int orderId);
    Task<List<Order>> GetAllOrdersForAdminAsync(OrderStatus? status = null, string? search = null);
    Task<ServiceResult> UpdateOrderStatusAsync(int orderId, OrderStatus newStatus);
    Task<ServiceResult> UpdatePaymentStatusAsync(int orderId, PaymentStatus newStatus);
    Task<ServiceResult> CancelOrderByCustomerAsync(int orderId, string userId);
}

public class OrderService : IOrderService
{
    private readonly ApplicationDbContext _context;
    private readonly ICartService _cartService;
    private readonly ILogger<OrderService> _logger;

    public OrderService(ApplicationDbContext context, ICartService cartService, ILogger<OrderService> logger)
    {
        _context = context;
        _cartService = cartService;
        _logger = logger;
    }

    public static bool IsValidStatusTransition(OrderStatus current, OrderStatus next)
    {
        if (current == next) return false;

        return current switch
        {
            OrderStatus.Pending => next is OrderStatus.Confirmed or OrderStatus.Cancelled,
            OrderStatus.Confirmed => next is OrderStatus.Processing or OrderStatus.Cancelled,
            OrderStatus.Processing => next is OrderStatus.Shipped or OrderStatus.Cancelled,
            OrderStatus.Shipped => next is OrderStatus.Delivered,
            OrderStatus.Delivered => false,
            OrderStatus.Cancelled => false,
            _ => false
        };
    }

    public static IReadOnlyList<OrderStatus> GetAllowedNextStatuses(OrderStatus current)
    {
        return Enum.GetValues<OrderStatus>()
            .Where(s => IsValidStatusTransition(current, s))
            .ToList();
    }

    public async Task<OrderPlaceResult> PlaceOrderAsync(string userId, int addressId)
    {
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var address = await _context.Addresses
                    .FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId);

                if (address == null)
                    return new OrderPlaceResult(false, "Selected delivery address was not found.");

                var cart = await _context.Carts
                    .Include(c => c.Items)
                        .ThenInclude(i => i.Product)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null || !cart.Items.Any())
                    return new OrderPlaceResult(false, "Your shopping bag is empty.");

                foreach (var item in cart.Items)
                {
                    if (!item.Product.IsActive)
                        return new OrderPlaceResult(false, $"{item.Product.Name} is no longer available.");

                    if (item.Quantity <= 0 || item.Quantity > item.Product.Stock)
                        return new OrderPlaceResult(false,
                            $"Insufficient stock for {item.Product.Name}. Available: {item.Product.Stock}.");
                }

                var totals = _cartService.CalculateTotals(cart.Items);

                // Deduct inventory
                foreach (var item in cart.Items)
                {
                    item.Product.Stock -= item.Quantity;
                }

                var orderNumber = GenerateOrderNumber();
                var order = new Order
                {
                    OrderNumber = orderNumber,
                    UserId = userId,
                    Status = OrderStatus.Pending,
                    Subtotal = totals.Subtotal,
                    DeliveryFee = totals.DeliveryFee,
                    TotalAmount = totals.Total,
                    RecipientName = address.RecipientName,
                    ShippingPhone = address.Phone,
                    ShippingAddressLine1 = address.AddressLine1,
                    ShippingAddressLine2 = address.AddressLine2,
                    ShippingCity = address.City,
                    ShippingProvince = address.Province,
                    ShippingPostalCode = address.PostalCode,
                    StockRestored = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    Items = cart.Items.Select(ci => new OrderItem
                    {
                        ProductId = ci.ProductId,
                        ProductName = ci.Product.Name,
                        ProductSKU = ci.Product.SKU,
                        UnitPrice = ci.Product.Price,
                        Quantity = ci.Quantity,
                        LineTotal = ci.Product.Price * ci.Quantity
                    }).ToList(),
                    Payment = new Payment
                    {
                        Method = PaymentMethod.CashOnDelivery,
                        Status = PaymentStatus.Pending,
                        Amount = totals.Total,
                        CreatedAt = DateTime.UtcNow
                    }
                };

                _context.Orders.Add(order);
                _context.CartItems.RemoveRange(cart.Items);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation("Order {OrderNumber} placed by user {UserId} for PKR {Total}.",
                    order.OrderNumber, userId, order.TotalAmount);

                return new OrderPlaceResult(true, "Order placed successfully!", order);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                await transaction.RollbackAsync();
                _logger.LogWarning(ex, "Concurrency conflict while placing order for user {UserId}.", userId);
                return new OrderPlaceResult(false, "Stock changed while placing your order. Please review your bag and try again.");
            }
        });
    }

    public Task<List<Order>> GetUserOrdersAsync(string userId) =>
        _context.Orders
            .Include(o => o.Items)
            .Include(o => o.Payment)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

    public Task<Order?> GetOrderDetailsForUserAsync(int orderId, string userId) =>
        _context.Orders
            .Include(o => o.Items)
                .ThenInclude(oi => oi.Product)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

    public Task<Order?> GetOrderDetailsForAdminAsync(int orderId) =>
        _context.Orders
            .Include(o => o.User)
                .ThenInclude(u => u.Profile)
            .Include(o => o.Items)
                .ThenInclude(oi => oi.Product)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == orderId);

    public async Task<List<Order>> GetAllOrdersForAdminAsync(OrderStatus? status = null, string? search = null)
    {
        var query = _context.Orders
            .Include(o => o.User)
                .ThenInclude(u => u.Profile)
            .Include(o => o.Payment)
            .Include(o => o.Items)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(o =>
                o.OrderNumber.ToLower().Contains(term) ||
                o.RecipientName.ToLower().Contains(term) ||
                (o.User.Email != null && o.User.Email.ToLower().Contains(term)));
        }

        return await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
    }

    public async Task<ServiceResult> UpdateOrderStatusAsync(int orderId, OrderStatus newStatus)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var order = await _context.Orders
                .Include(o => o.Items)
                    .ThenInclude(oi => oi.Product)
                .Include(o => o.Payment)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return new ServiceResult(false, "Order not found.");

            if (!IsValidStatusTransition(order.Status, newStatus))
                return new ServiceResult(false, $"Cannot change order status from {order.Status} to {newStatus}.");

            if (newStatus == OrderStatus.Cancelled && !order.StockRestored)
            {
                foreach (var item in order.Items)
                {
                    item.Product.Stock += item.Quantity;
                }
                order.StockRestored = true;

                if (order.Payment != null && order.Payment.Status == PaymentStatus.Pending)
                    order.Payment.Status = PaymentStatus.Cancelled;
            }
            else if (newStatus == OrderStatus.Delivered && order.Payment != null && order.Payment.Status == PaymentStatus.Pending)
            {
                order.Payment.Status = PaymentStatus.Paid;
                order.Payment.PaidAt = DateTime.UtcNow;
            }

            order.Status = newStatus;
            order.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Order {OrderNumber} status updated to {Status}.", order.OrderNumber, newStatus);
            return new ServiceResult(true, $"Order {order.OrderNumber} updated to {newStatus}.");
        });
    }

    public async Task<ServiceResult> UpdatePaymentStatusAsync(int orderId, PaymentStatus newStatus)
    {
        var payment = await _context.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId);
        if (payment == null)
            return new ServiceResult(false, "Payment record not found.");

        payment.Status = newStatus;
        payment.PaidAt = newStatus == PaymentStatus.Paid ? DateTime.UtcNow : null;
        await _context.SaveChangesAsync();
        return new ServiceResult(true, $"Payment status updated to {newStatus}.");
    }

    public async Task<ServiceResult> CancelOrderByCustomerAsync(int orderId, string userId)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var order = await _context.Orders
                .Include(o => o.Items)
                    .ThenInclude(oi => oi.Product)
                .Include(o => o.Payment)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

            if (order == null)
                return new ServiceResult(false, "Order not found.");

            if (order.Status is not (OrderStatus.Pending or OrderStatus.Confirmed))
                return new ServiceResult(false, "Only pending or confirmed orders can be cancelled before processing/shipping.");

            if (!order.StockRestored)
            {
                foreach (var item in order.Items)
                {
                    item.Product.Stock += item.Quantity;
                }
                order.StockRestored = true;
            }

            if (order.Payment != null && order.Payment.Status == PaymentStatus.Pending)
                order.Payment.Status = PaymentStatus.Cancelled;

            order.Status = OrderStatus.Cancelled;
            order.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new ServiceResult(true, $"Order {order.OrderNumber} has been cancelled and stock restored.");
        });
    }

    private static string GenerateOrderNumber()
    {
        var datePart = DateTime.UtcNow.ToString("yyyyMMdd");
        var randomPart = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        return $"ELN-{datePart}-{randomPart}";
    }
}
