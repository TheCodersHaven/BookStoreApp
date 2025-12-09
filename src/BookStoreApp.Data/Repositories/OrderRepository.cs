using BookStoreApp.Models;
using BookStoreApp.Data.Context;
using System.Data;
using Microsoft.Data.Sqlite;

namespace BookStoreApp.Data.Repositories;

/// <summary>
/// Repository for Order CRUD operations
/// </summary>
public class OrderRepository
{
    private readonly LocalDbContext _context;

    public OrderRepository(LocalDbContext context)
    {
        _context = context;
    }

    public Order? GetById(int id)
    {
        const string sql = @"
            SELECT id, order_number, user_id, customer_name, customer_phone, 
                   total_amount, actual_profit, target_profit, average_discount_percent, 
                   notes, sync_status, order_date, created_at, updated_at
            FROM orders 
            WHERE id = @id";

        var parameters = new[] { new SqliteParameter("@id", id) };

        using var reader = _context.ExecuteReader(sql, parameters);
        if (reader.Read())
        {
            return MapToOrder(reader);
        }

        return null;
    }

    public Order? GetByOrderNumber(string orderNumber)
    {
        const string sql = @"
            SELECT id, order_number, user_id, customer_name, customer_phone, 
                   total_amount, actual_profit, target_profit, average_discount_percent, 
                   notes, sync_status, order_date, created_at, updated_at
            FROM orders 
            WHERE order_number = @order_number";

        var parameters = new[] { new SqliteParameter("@order_number", orderNumber) };

        using var reader = _context.ExecuteReader(sql, parameters);
        if (reader.Read())
        {
            return MapToOrder(reader);
        }

        return null;
    }

    public List<OrderItem> GetOrderItems(int orderId)
    {
        const string sql = @"
            SELECT id, order_id, product_id, quantity, mrp, selling_price, 
                   discount_percent, line_total, profit_line, is_loss_sale, 
                   is_below_target_profit, created_at
            FROM order_items 
            WHERE order_id = @order_id
            ORDER BY created_at";

        var parameters = new[] { new SqliteParameter("@order_id", orderId) };

        var items = new List<OrderItem>();
        using var reader = _context.ExecuteReader(sql, parameters);
        while (reader.Read())
        {
            items.Add(MapToOrderItem(reader));
        }

        return items;
    }

    public void Create(Order order)
    {
        using var transaction = _context.BeginTransaction();
        try
        {
            const string orderSql = @"
                INSERT INTO orders (order_number, user_id, customer_name, customer_phone, 
                                   total_amount, actual_profit, target_profit, 
                                   average_discount_percent, notes, sync_status, 
                                   order_date, created_at, updated_at)
                VALUES (@order_number, @user_id, @customer_name, @customer_phone, 
                        @total_amount, @actual_profit, @target_profit, 
                        @average_discount_percent, @notes, @sync_status, 
                        @order_date, @created_at, @updated_at);
                SELECT last_insert_rowid();";

            var orderParams = new[]
            {
                new SqliteParameter("@order_number", order.OrderNumber),
                new SqliteParameter("@user_id", order.UserId),
                new SqliteParameter("@customer_name", order.CustomerName ?? string.Empty),
                new SqliteParameter("@customer_phone", order.CustomerPhone ?? string.Empty),
                new SqliteParameter("@total_amount", order.TotalAmount),
                new SqliteParameter("@actual_profit", order.ActualProfit),
                new SqliteParameter("@target_profit", order.TargetProfit),
                new SqliteParameter("@average_discount_percent", order.AverageDiscountPercent),
                new SqliteParameter("@notes", order.Notes ?? string.Empty),
                new SqliteParameter("@sync_status", (int)order.SyncStatus),
                new SqliteParameter("@order_date", order.OrderDate.ToUniversalTime()),
                new SqliteParameter("@created_at", order.CreatedAt.ToUniversalTime()),
                new SqliteParameter("@updated_at", order.UpdatedAt.ToUniversalTime())
            };

            var result = _context.ExecuteScalar(orderSql, orderParams);
            int orderId = Convert.ToInt32(result);

            // Insert order items
            const string itemSql = @"
                INSERT INTO order_items (order_id, product_id, quantity, mrp, selling_price, 
                                        discount_percent, line_total, profit_line, 
                                        is_loss_sale, is_below_target_profit, created_at)
                VALUES (@order_id, @product_id, @quantity, @mrp, @selling_price, 
                        @discount_percent, @line_total, @profit_line, 
                        @is_loss_sale, @is_below_target_profit, @created_at)";

            foreach (var item in order.Items)
            {
                var itemParams = new[]
                {
                    new SqliteParameter("@order_id", orderId),
                    new SqliteParameter("@product_id", item.ProductId),
                    new SqliteParameter("@quantity", item.Quantity),
                    new SqliteParameter("@mrp", item.MRP),
                    new SqliteParameter("@selling_price", item.SellingPrice),
                    new SqliteParameter("@discount_percent", item.DiscountPercent),
                    new SqliteParameter("@line_total", item.LineTotal),
                    new SqliteParameter("@profit_line", item.ProfitLine),
                    new SqliteParameter("@is_loss_sale", item.IsLossSale ? 1 : 0),
                    new SqliteParameter("@is_below_target_profit", item.IsBelowTargetProfit ? 1 : 0),
                    new SqliteParameter("@created_at", item.CreatedAt.ToUniversalTime())
                };

                _context.ExecuteNonQuery(itemSql, itemParams);
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public List<Order> GetByDateRange(DateTime startDate, DateTime endDate, int? userId = null)
    {
        var sql = @"
            SELECT id, order_number, user_id, customer_name, customer_phone, 
                   total_amount, actual_profit, target_profit, average_discount_percent, 
                   notes, sync_status, order_date, created_at, updated_at
            FROM orders 
            WHERE order_date >= @start_date AND order_date < @end_date";

        var parameters = new List<SqliteParameter>
        {
            new SqliteParameter("@start_date", startDate.ToUniversalTime()),
            new SqliteParameter("@end_date", endDate.ToUniversalTime())
        };

        if (userId.HasValue)
        {
            sql += " AND user_id = @user_id";
            parameters.Add(new SqliteParameter("@user_id", userId.Value));
        }

        sql += " ORDER BY order_date DESC";

        var orders = new List<Order>();
        using var reader = _context.ExecuteReader(sql, parameters.ToArray());
        while (reader.Read())
        {
            orders.Add(MapToOrder(reader));
        }

        return orders;
    }

    public List<Order> GetPendingSync()
    {
        const string sql = @"
            SELECT id, order_number, user_id, customer_name, customer_phone, 
                   total_amount, actual_profit, target_profit, average_discount_percent, 
                   notes, sync_status, order_date, created_at, updated_at
            FROM orders 
            WHERE sync_status = @sync_status
            ORDER BY created_at";

        var parameters = new[] { new SqliteParameter("@sync_status", (int)SyncStatus.Pending) };

        var orders = new List<Order>();
        using var reader = _context.ExecuteReader(sql, parameters);
        while (reader.Read())
        {
            orders.Add(MapToOrder(reader));
        }

        return orders;
    }

    private static Order MapToOrder(IDataRecord record)
    {
        return new Order
        {
            Id = Convert.ToInt32(record["id"]),
            OrderNumber = record["order_number"].ToString() ?? string.Empty,
            UserId = Convert.ToInt32(record["user_id"]),
            CustomerName = record["customer_name"].ToString() ?? string.Empty,
            CustomerPhone = record["customer_phone"].ToString() ?? string.Empty,
            TotalAmount = Convert.ToDecimal(record["total_amount"]),
            ActualProfit = Convert.ToDecimal(record["actual_profit"]),
            TargetProfit = Convert.ToDecimal(record["target_profit"]),
            AverageDiscountPercent = Convert.ToDecimal(record["average_discount_percent"]),
            Notes = record["notes"].ToString() ?? string.Empty,
            SyncStatus = (SyncStatus)Convert.ToInt32(record["sync_status"]),
            OrderDate = Convert.ToDateTime(record["order_date"]).ToUniversalTime(),
            CreatedAt = Convert.ToDateTime(record["created_at"]).ToUniversalTime(),
            UpdatedAt = Convert.ToDateTime(record["updated_at"]).ToUniversalTime()
        };
    }

    private static OrderItem MapToOrderItem(IDataRecord record)
    {
        return new OrderItem
        {
            Id = Convert.ToInt32(record["id"]),
            OrderId = Convert.ToInt32(record["order_id"]),
            ProductId = Convert.ToInt32(record["product_id"]),
            Quantity = Convert.ToInt32(record["quantity"]),
            MRP = Convert.ToDecimal(record["mrp"]),
            SellingPrice = Convert.ToDecimal(record["selling_price"]),
            DiscountPercent = Convert.ToDecimal(record["discount_percent"]),
            LineTotal = Convert.ToDecimal(record["line_total"]),
            ProfitLine = Convert.ToDecimal(record["profit_line"]),
            IsLossSale = Convert.ToBoolean(record["is_loss_sale"]),
            IsBelowTargetProfit = Convert.ToBoolean(record["is_below_target_profit"]),
            CreatedAt = Convert.ToDateTime(record["created_at"]).ToUniversalTime()
        };
    }
}
