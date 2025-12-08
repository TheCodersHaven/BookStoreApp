using BookStoreApp.Models;
using BookStoreApp.Data.Repositories;

namespace BookStoreApp.Business.Services;

/// <summary>
/// Service for managing orders and sales
/// Handles order creation, validation, and inventory updates
/// </summary>
public class OrderService
{
    private readonly OrderRepository _orderRepository;
    private readonly ProductRepository _productRepository;
    private readonly ProfitCalculationService _profitService;
    private readonly AuthenticationService _authService;

    public OrderService(
        OrderRepository orderRepository,
        ProductRepository productRepository,
        ProfitCalculationService profitService,
        AuthenticationService authService)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _profitService = profitService;
        _authService = authService;
    }

    /// <summary>
    /// Create a new order with validation
    /// </summary>
    public OrderCreationResult CreateOrder(
        string customerName,
        string customerPhone,
        List<OrderItemToCreate> items,
        string? notes = null)
    {
        if (!_authService.IsAuthenticated)
        {
            return new OrderCreationResult
            {
                Success = false,
                Message = "User not authenticated"
            };
        }

        if (items == null || items.Count == 0)
        {
            return new OrderCreationResult
            {
                Success = false,
                Message = "Order must contain at least one item"
            };
        }

        var order = new Order
        {
            OrderNumber = GenerateOrderNumber(),
            UserId = _authService.CurrentUser!.Id,
            CustomerName = customerName,
            CustomerPhone = customerPhone,
            Notes = notes ?? string.Empty,
            OrderDate = DateTime.UtcNow,
            SyncStatus = SyncStatus.Pending
        };

        decimal totalAmount = 0;
        decimal totalProfit = 0;
        decimal totalTargetProfit = 0;
        bool hasWarnings = false;
        var warnings = new List<string>();

        // Process each item
        foreach (var itemToCreate in items)
        {
            var product = _productRepository.GetById(itemToCreate.ProductId);
            if (product == null)
            {
                return new OrderCreationResult
                {
                    Success = false,
                    Message = $"Product with ID {itemToCreate.ProductId} not found"
                };
            }

            // Validate stock
            if (product.StockLevel < itemToCreate.Quantity)
            {
                return new OrderCreationResult
                {
                    Success = false,
                    Message = $"Insufficient stock for {product.Title}. Available: {product.StockLevel}, Requested: {itemToCreate.Quantity}"
                };
            }

            // Calculate profit
            var profitCalc = _profitService.CalculateProfit(
                product.MRP,
                product.PublisherCost,
                itemToCreate.DiscountPercent,
                itemToCreate.Quantity);

            // Validate discount based on role
            var discountValidation = _profitService.ValidateDiscount(
                product.MRP,
                product.PublisherCost,
                itemToCreate.DiscountPercent,
                _authService.CurrentRole,
                product.ProfitTarget);

            if (!discountValidation.IsAllowed)
            {
                return new OrderCreationResult
                {
                    Success = false,
                    Message = discountValidation.DenialReason ?? "Discount not allowed for this role"
                };
            }

            if (discountValidation.RequiresAlert)
            {
                hasWarnings = true;
                if (profitCalc.IsLossSale)
                {
                    warnings.Add($"⚠️ LOSS SALE: {product.Title} - Selling below cost price!");
                }
                else if (discountValidation.IsBelowTargetProfit)
                {
                    warnings.Add($"⚠️ {product.Title} - Below profit target ({profitCalc.ProfitPercentage:F2}% actual vs {product.ProfitTarget ?? _profitService.GlobalProfitTarget}% target)");
                }
            }

            // Create order item
            var orderItem = new OrderItem
            {
                ProductId = itemToCreate.ProductId,
                Quantity = itemToCreate.Quantity,
                MRP = product.MRP,
                SellingPrice = profitCalc.SellingPrice,
                DiscountPercent = itemToCreate.DiscountPercent,
                LineTotal = profitCalc.TotalSaleValue,
                ProfitLine = profitCalc.TotalProfit,
                IsLossSale = profitCalc.IsLossSale,
                IsBelowTargetProfit = discountValidation.IsBelowTargetProfit
            };

            order.Items.Add(orderItem);
            totalAmount += profitCalc.TotalSaleValue;
            totalProfit += profitCalc.TotalProfit;
            totalTargetProfit += (product.PublisherCost * itemToCreate.Quantity * (_profitService.GlobalProfitTarget / 100));
        }

        // Calculate averages
        order.TotalAmount = totalAmount;
        order.ActualProfit = totalProfit;
        order.TargetProfit = totalTargetProfit;
        order.AverageDiscountPercent = items.Count > 0
            ? items.Sum(i => i.DiscountPercent) / items.Count
            : 0;

        try
        {
            _orderRepository.Create(order);

            // Update stock levels
            foreach (var item in order.Items)
            {
                var product = _productRepository.GetById(item.ProductId)!;
                product.StockLevel -= item.Quantity;
                product.UpdatedAt = DateTime.UtcNow;
                _productRepository.Update(product);
            }

            return new OrderCreationResult
            {
                Success = true,
                Message = "Order created successfully",
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                Warnings = warnings
            };
        }
        catch (Exception ex)
        {
            return new OrderCreationResult
            {
                Success = false,
                Message = $"Error creating order: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Generate unique order number
    /// Format: ORD-YYYYMMDD-XXXXX
    /// </summary>
    private string GenerateOrderNumber()
    {
        var timestamp = DateTime.Now.ToString("yyyyMMdd");
        var random = new Random().Next(10000, 99999);
        return $"ORD-{timestamp}-{random}";
    }

    public decimal GlobalProfitTarget
    {
        get => _profitService._globalProfitTargetPercent;
    }
}

/// <summary>
/// Item to add to order
/// </summary>
public class OrderItemToCreate
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal DiscountPercent { get; set; }
}

/// <summary>
/// Order creation result
/// </summary>
public class OrderCreationResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public List<string> Warnings { get; set; } = new();
}
