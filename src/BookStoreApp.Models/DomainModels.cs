namespace BookStoreApp.Models;

/// <summary>
/// User model representing application users with role-based access
/// </summary>
public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLogin { get; set; }
}

/// <summary>
/// User roles with permission levels
/// </summary>
public enum UserRole
{
    Owner = 1,           // Full system access
    Admin = 2,           // Maintenance and user management
    Manager = 3,         // Can override discounts up to limit
    Salesman = 4         // Can only create orders
}

/// <summary>
/// Product (Book) model
/// </summary>
public class Product
{
    public int Id { get; set; }
    public string ISBN { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string Publisher { get; set; } = string.Empty;
    
    // Pricing
    public decimal MRP { get; set; }  // Manufacturer Recommended Price
    public decimal PublisherCost { get; set; }  // Cost from publisher
    public decimal DefaultDiscountPercent { get; set; } = 0;  // Default discount %
    
    // Profit tracking
    public decimal? ProfitTarget { get; set; }  // Product-specific target (null = use global)
    
    // Inventory
    public int StockLevel { get; set; }
    public int ReorderPoint { get; set; }
    
    // Metadata
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Sales order header
/// </summary>
public class Order
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;  // e.g., "ORD-20231209-001"
    public int UserId { get; set; }  // Salesman who created the order
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    
    // Totals
    public decimal TotalAmount { get; set; }
    public decimal ActualProfit { get; set; }
    public decimal TargetProfit { get; set; }
    public decimal AverageDiscountPercent { get; set; }
    
    // Metadata
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public string Notes { get; set; } = string.Empty;
    
    // Sync status
    public SyncStatus SyncStatus { get; set; } = SyncStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation property
    public List<OrderItem> Items { get; set; } = new();
}

/// <summary>
/// Individual line item in an order
/// </summary>
public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    
    // Quantity and pricing
    public int Quantity { get; set; }
    public decimal MRP { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal LineTotal { get; set; }
    public decimal ProfitLine { get; set; }
    
    // Validations
    public bool IsLossSale { get; set; }  // Selling below cost price
    public bool IsBelowTargetProfit { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Sync status for offline-first sync
/// </summary>
public enum SyncStatus
{
    Pending = 1,    // Not synced yet
    Synced = 2,     // Successfully synced to cloud
    Failed = 3      // Sync attempt failed
}

/// <summary>
/// Sync log for tracking sync operations
/// </summary>
public class SyncLog
{
    public int Id { get; set; }
    public string TableName { get; set; } = string.Empty;
    public int RecordId { get; set; }
    public string Action { get; set; } = string.Empty;  // INSERT, UPDATE, DELETE
    public SyncStatus Status { get; set; } = SyncStatus.Pending;
    public int RetryCount { get; set; }
    public DateTime? LastAttempt { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Audit log for compliance and tracking
/// </summary>
public class AuditLog
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Action { get; set; } = string.Empty;  // e.g., "CREATE_ORDER", "OVERRIDE_DISCOUNT"
    public string TableName { get; set; } = string.Empty;
    public int? RecordId { get; set; }
    public string? OldValue { get; set; }  // JSON serialized
    public string? NewValue { get; set; }  // JSON serialized
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Inventory adjustment (returns, damage, manual correction)
/// </summary>
public class InventoryAdjustment
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int QuantityChange { get; set; }
    public InventoryAdjustmentReason Reason { get; set; }
    public int? ReferenceId { get; set; }  // e.g., OrderId if from return
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum InventoryAdjustmentReason
{
    Sale = 1,
    Return = 2,
    Damage = 3,
    ManualCorrection = 4
}

/// <summary>
/// System settings
/// </summary>
public class SystemSettings
{
    public int Id { get; set; } = 1;  // Single row
    public decimal GlobalProfitTargetPercent { get; set; } = 10;  // Default 10% profit target
    public decimal ManagerMaxDiscountOverridePercent { get; set; } = 5;  // Max 5% additional discount
    public int SessionTimeoutMinutes { get; set; } = 30;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
