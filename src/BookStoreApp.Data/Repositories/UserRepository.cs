using BookStoreApp.Models;
using BookStoreApp.Data.Context;
using System.Data;
using System.Data.SQLite;

namespace BookStoreApp.Data.Repositories;

/// <summary>
/// Repository for User CRUD operations
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly LocalDbContext _context;

    public UserRepository(LocalDbContext context)
    {
        _context = context;
    }

    public User? GetByUsername(string username)
    {
        const string sql = @"
            SELECT id, username, email, password_hash, role, is_active, 
                   created_at, updated_at, last_login
            FROM users 
            WHERE username = @username";

        var parameters = new[] { new SQLiteParameter("@username", username) };

        using var reader = _context.ExecuteReader(sql, parameters);
        if (reader.Read())
        {
            return MapToUser(reader);
        }

        return null;
    }

    public User? GetById(int id)
    {
        const string sql = @"
            SELECT id, username, email, password_hash, role, is_active, 
                   created_at, updated_at, last_login
            FROM users 
            WHERE id = @id";

        var parameters = new[] { new SQLiteParameter("@id", id) };

        using var reader = _context.ExecuteReader(sql, parameters);
        if (reader.Read())
        {
            return MapToUser(reader);
        }

        return null;
    }

    public void Create(User user)
    {
        const string sql = @"
            INSERT INTO users (username, email, password_hash, role, is_active, created_at, updated_at)
            VALUES (@username, @email, @password_hash, @role, @is_active, @created_at, @updated_at)";

        var parameters = new[]
        {
            new SQLiteParameter("@username", user.Username),
            new SQLiteParameter("@email", user.Email),
            new SQLiteParameter("@password_hash", user.PasswordHash),
            new SQLiteParameter("@role", (int)user.Role),
            new SQLiteParameter("@is_active", user.IsActive ? 1 : 0),
            new SQLiteParameter("@created_at", user.CreatedAt.ToUniversalTime()),
            new SQLiteParameter("@updated_at", user.UpdatedAt.ToUniversalTime())
        };

        _context.ExecuteNonQuery(sql, parameters);
    }

    public void Update(User user)
    {
        const string sql = @"
            UPDATE users 
            SET email = @email, password_hash = @password_hash, role = @role, 
                is_active = @is_active, updated_at = @updated_at, last_login = @last_login
            WHERE id = @id";

        var parameters = new[]
        {
            new SQLiteParameter("@email", user.Email),
            new SQLiteParameter("@password_hash", user.PasswordHash),
            new SQLiteParameter("@role", (int)user.Role),
            new SQLiteParameter("@is_active", user.IsActive ? 1 : 0),
            new SQLiteParameter("@updated_at", user.UpdatedAt.ToUniversalTime()),
            new SQLiteParameter("@last_login", user.LastLogin?.ToUniversalTime() ?? (object)DBNull.Value),
            new SQLiteParameter("@id", user.Id)
        };

        _context.ExecuteNonQuery(sql, parameters);
    }

    public List<User> GetAll()
    {
        const string sql = @"
            SELECT id, username, email, password_hash, role, is_active, 
                   created_at, updated_at, last_login
            FROM users 
            ORDER BY username";

        var users = new List<User>();
        using var reader = _context.ExecuteReader(sql);
        while (reader.Read())
        {
            users.Add(MapToUser(reader));
        }

        return users;
    }

    private static User MapToUser(IDataRecord record)
    {
        return new User
        {
            Id = Convert.ToInt32(record["id"]),
            Username = record["username"].ToString() ?? string.Empty,
            Email = record["email"].ToString() ?? string.Empty,
            PasswordHash = record["password_hash"].ToString() ?? string.Empty,
            Role = (UserRole)Convert.ToInt32(record["role"]),
            IsActive = Convert.ToBoolean(record["is_active"]),
            CreatedAt = Convert.ToDateTime(record["created_at"]).ToUniversalTime(),
            UpdatedAt = Convert.ToDateTime(record["updated_at"]).ToUniversalTime(),
            LastLogin = record["last_login"] == DBNull.Value 
                ? null 
                : Convert.ToDateTime(record["last_login"]).ToUniversalTime()
        };
    }
}

/// <summary>
/// Repository for Product (Book) CRUD operations
/// </summary>
public class ProductRepository
{
    private readonly LocalDbContext _context;

    public ProductRepository(LocalDbContext context)
    {
        _context = context;
    }

    public Product? GetById(int id)
    {
        const string sql = @"
            SELECT id, isbn, title, author, publisher, mrp, publisher_cost, 
                   default_discount_percent, profit_target, stock_level, reorder_point, 
                   is_active, created_at, updated_at
            FROM products 
            WHERE id = @id";

        var parameters = new[] { new SQLiteParameter("@id", id) };

        using var reader = _context.ExecuteReader(sql, parameters);
        if (reader.Read())
        {
            return MapToProduct(reader);
        }

        return null;
    }

    public Product? GetByISBN(string isbn)
    {
        const string sql = @"
            SELECT id, isbn, title, author, publisher, mrp, publisher_cost, 
                   default_discount_percent, profit_target, stock_level, reorder_point, 
                   is_active, created_at, updated_at
            FROM products 
            WHERE isbn = @isbn AND is_active = 1";

        var parameters = new[] { new SQLiteParameter("@isbn", isbn) };

        using var reader = _context.ExecuteReader(sql, parameters);
        if (reader.Read())
        {
            return MapToProduct(reader);
        }

        return null;
    }

    public List<Product> Search(string searchTerm)
    {
        const string sql = @"
            SELECT id, isbn, title, author, publisher, mrp, publisher_cost, 
                   default_discount_percent, profit_target, stock_level, reorder_point, 
                   is_active, created_at, updated_at
            FROM products 
            WHERE is_active = 1 AND (
                LOWER(title) LIKE @term OR 
                LOWER(author) LIKE @term OR 
                LOWER(isbn) LIKE @term
            )
            ORDER BY title
            LIMIT 100";

        var parameters = new[] { new SQLiteParameter("@term", $"%{searchTerm.ToLower()}%") };

        var products = new List<Product>();
        using var reader = _context.ExecuteReader(sql, parameters);
        while (reader.Read())
        {
            products.Add(MapToProduct(reader));
        }

        return products;
    }

    public List<Product> GetLowStock()
    {
        const string sql = @"
            SELECT id, isbn, title, author, publisher, mrp, publisher_cost, 
                   default_discount_percent, profit_target, stock_level, reorder_point, 
                   is_active, created_at, updated_at
            FROM products 
            WHERE is_active = 1 AND stock_level <= reorder_point
            ORDER BY stock_level";

        var products = new List<Product>();
        using var reader = _context.ExecuteReader(sql);
        while (reader.Read())
        {
            products.Add(MapToProduct(reader));
        }

        return products;
    }

    public void Create(Product product)
    {
        const string sql = @"
            INSERT INTO products (isbn, title, author, publisher, mrp, publisher_cost, 
                                 default_discount_percent, profit_target, stock_level, 
                                 reorder_point, is_active, created_at, updated_at)
            VALUES (@isbn, @title, @author, @publisher, @mrp, @publisher_cost, 
                    @default_discount_percent, @profit_target, @stock_level, 
                    @reorder_point, @is_active, @created_at, @updated_at)";

        var parameters = new[]
        {
            new SQLiteParameter("@isbn", product.ISBN),
            new SQLiteParameter("@title", product.Title),
            new SQLiteParameter("@author", product.Author ?? string.Empty),
            new SQLiteParameter("@publisher", product.Publisher ?? string.Empty),
            new SQLiteParameter("@mrp", product.MRP),
            new SQLiteParameter("@publisher_cost", product.PublisherCost),
            new SQLiteParameter("@default_discount_percent", product.DefaultDiscountPercent),
            new SQLiteParameter("@profit_target", product.ProfitTarget ?? (object)DBNull.Value),
            new SQLiteParameter("@stock_level", product.StockLevel),
            new SQLiteParameter("@reorder_point", product.ReorderPoint),
            new SQLiteParameter("@is_active", product.IsActive ? 1 : 0),
            new SQLiteParameter("@created_at", product.CreatedAt.ToUniversalTime()),
            new SQLiteParameter("@updated_at", product.UpdatedAt.ToUniversalTime())
        };

        _context.ExecuteNonQuery(sql, parameters);
    }

    public void Update(Product product)
    {
        const string sql = @"
            UPDATE products 
            SET title = @title, author = @author, publisher = @publisher, 
                mrp = @mrp, publisher_cost = @publisher_cost, 
                default_discount_percent = @default_discount_percent, 
                profit_target = @profit_target, stock_level = @stock_level, 
                reorder_point = @reorder_point, is_active = @is_active, 
                updated_at = @updated_at
            WHERE id = @id";

        var parameters = new[]
        {
            new SQLiteParameter("@title", product.Title),
            new SQLiteParameter("@author", product.Author ?? string.Empty),
            new SQLiteParameter("@publisher", product.Publisher ?? string.Empty),
            new SQLiteParameter("@mrp", product.MRP),
            new SQLiteParameter("@publisher_cost", product.PublisherCost),
            new SQLiteParameter("@default_discount_percent", product.DefaultDiscountPercent),
            new SQLiteParameter("@profit_target", product.ProfitTarget ?? (object)DBNull.Value),
            new SQLiteParameter("@stock_level", product.StockLevel),
            new SQLiteParameter("@reorder_point", product.ReorderPoint),
            new SQLiteParameter("@is_active", product.IsActive ? 1 : 0),
            new SQLiteParameter("@updated_at", product.UpdatedAt.ToUniversalTime()),
            new SQLiteParameter("@id", product.Id)
        };

        _context.ExecuteNonQuery(sql, parameters);
    }

    private static Product MapToProduct(IDataRecord record)
    {
        return new Product
        {
            Id = Convert.ToInt32(record["id"]),
            ISBN = record["isbn"].ToString() ?? string.Empty,
            Title = record["title"].ToString() ?? string.Empty,
            Author = record["author"].ToString() ?? string.Empty,
            Publisher = record["publisher"].ToString() ?? string.Empty,
            MRP = Convert.ToDecimal(record["mrp"]),
            PublisherCost = Convert.ToDecimal(record["publisher_cost"]),
            DefaultDiscountPercent = Convert.ToDecimal(record["default_discount_percent"]),
            ProfitTarget = record["profit_target"] == DBNull.Value 
                ? null 
                : Convert.ToDecimal(record["profit_target"]),
            StockLevel = Convert.ToInt32(record["stock_level"]),
            ReorderPoint = Convert.ToInt32(record["reorder_point"]),
            IsActive = Convert.ToBoolean(record["is_active"]),
            CreatedAt = Convert.ToDateTime(record["created_at"]).ToUniversalTime(),
            UpdatedAt = Convert.ToDateTime(record["updated_at"]).ToUniversalTime()
        };
    }
}
