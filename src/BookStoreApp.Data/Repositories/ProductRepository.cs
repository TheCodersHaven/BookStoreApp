using System;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using Microsoft.Data.Sqlite;
using BookStoreApp.Models;
using BookStoreApp.Data.Context;

namespace BookStoreApp.Data.Repositories
{
    /// <summary>
    /// Repository for Product (Book) data access.
    /// Handles CRUD operations and product search/filtering.
    /// </summary>
    public class ProductRepository : IProductRepository
    {
        private readonly LocalDbContext _context;

        public ProductRepository(LocalDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public Product? GetById(int id)
        {
                 const string sql = @"
                  SELECT id AS Id, isbn AS ISBN, title AS Title, author AS Author, publisher AS Publisher, mrp AS MRP, publisher_cost AS PublisherCost, 
                      default_discount_percent AS DefaultDiscountPercent, profit_target AS ProfitTarget, stock_level AS StockLevel, reorder_point AS ReorderPoint, 
                      created_at AS CreatedAt, updated_at AS UpdatedAt
                  FROM products
                  WHERE id = @Id";

            var parameters = new[] { new SqliteParameter("@Id", id) };
            using (var reader = _context.ExecuteReader(sql, parameters))
            {
                if (reader.Read())
                    return MapToProduct(reader);
            }

            return null;
        }

        public Product? GetByISBN(string isbn)
        {
                 const string sql = @"
                  SELECT id AS Id, isbn AS ISBN, title AS Title, author AS Author, publisher AS Publisher, mrp AS MRP, publisher_cost AS PublisherCost, 
                      default_discount_percent AS DefaultDiscountPercent, profit_target AS ProfitTarget, stock_level AS StockLevel, reorder_point AS ReorderPoint, 
                      created_at AS CreatedAt, updated_at AS UpdatedAt
                  FROM products
                  WHERE isbn = @ISBN";

            var parameters = new[] { new SqliteParameter("@ISBN", isbn ?? string.Empty) };
            using (var reader = _context.ExecuteReader(sql, parameters))
            {
                if (reader.Read())
                    return MapToProduct(reader);
            }

            return null;
        }

        public List<Product> Search(string searchTerm)
        {
            return Search(searchTerm, null, null);
        }

        public List<Product> Search(string searchTerm, string? category, string? subcategory)
        {
            var results = new List<Product>();
            var conn = _context.GetConnection();

            bool hasCategory = ColumnExists(conn, "products", "category");
            bool hasSubcategory = ColumnExists(conn, "products", "subcategory");

            using var cmd = conn.CreateCommand();
            var sb = new System.Text.StringBuilder();
            sb.Append(@"SELECT id AS Id, isbn AS ISBN, title AS Title, author AS Author, publisher AS Publisher, mrp AS MRP, publisher_cost AS PublisherCost, ");
            sb.Append(@" default_discount_percent AS DefaultDiscountPercent, profit_target AS ProfitTarget, stock_level AS StockLevel, reorder_point AS ReorderPoint, ");
            sb.Append(@" created_at AS CreatedAt, updated_at AS UpdatedAt FROM products WHERE 1=1");

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                sb.Append(" AND (title LIKE @term OR author LIKE @term OR isbn LIKE @term OR publisher LIKE @term)");
                cmd.Parameters.Add(new SqliteParameter("@term", "%" + searchTerm + "%"));
            }

            if (!string.IsNullOrWhiteSpace(category) && hasCategory)
            {
                sb.Append(" AND category = @category");
                cmd.Parameters.Add(new SqliteParameter("@category", category));
            }

            if (!string.IsNullOrWhiteSpace(subcategory) && hasSubcategory)
            {
                sb.Append(" AND subcategory = @subcategory");
                cmd.Parameters.Add(new SqliteParameter("@subcategory", subcategory));
            }

            sb.Append(" LIMIT 200");
            cmd.CommandText = sb.ToString();

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(MapToProduct(reader));
            }

            return results;
        }

        private bool ColumnExists(SqliteConnection conn, string tableName, string columnName)
        {
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = $"PRAGMA table_info({tableName});";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var col = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                    if (string.Equals(col, columnName, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch
            {
                // ignore and assume column missing
            }
            return false;
        }

        public List<Product> GetLowStock()
        {
            const string sql = @"
                SELECT id AS Id, isbn AS ISBN, title AS Title, author AS Author, publisher AS Publisher, mrp AS MRP, publisher_cost AS PublisherCost, 
                       default_discount_percent AS DefaultDiscountPercent, profit_target AS ProfitTarget, stock_level AS StockLevel, reorder_point AS ReorderPoint, 
                       created_at AS CreatedAt, updated_at AS UpdatedAt
                FROM products
                WHERE stock_level <= reorder_point
                    AND is_active = 1
                ORDER BY stock_level ASC";

            var products = new List<Product>();
            using (var reader = _context.ExecuteReader(sql, Array.Empty<SqliteParameter>()))
            {
                while (reader.Read())
                    products.Add(MapToProduct(reader));
            }

            return products;
        }

        public List<Product> GetAll()
        {
                 const string sql = @"
                  SELECT id AS Id, isbn AS ISBN, title AS Title, author AS Author, publisher AS Publisher, mrp AS MRP, publisher_cost AS PublisherCost, 
                      default_discount_percent AS DefaultDiscountPercent, profit_target AS ProfitTarget, stock_level AS StockLevel, reorder_point AS ReorderPoint, 
                      created_at AS CreatedAt, updated_at AS UpdatedAt
                  FROM products
                  WHERE is_active = 1
                  ORDER BY title ASC";

            var products = new List<Product>();
            using (var reader = _context.ExecuteReader(sql, Array.Empty<SqliteParameter>()))
            {
                while (reader.Read())
                    products.Add(MapToProduct(reader));
            }

            return products;
        }

        public int Create(Product product)
        {
            const string sql = @"
                INSERT INTO products 
                (isbn, title, author, publisher, mrp, publisher_cost, 
                 default_discount_percent, profit_target, stock_level, reorder_point, created_at, updated_at)
                VALUES 
                (@ISBN, @Title, @Author, @Publisher, @MRP, @PublisherCost, 
                 @DefaultDiscountPercent, @ProfitTarget, @StockLevel, @ReorderPoint, @CreatedAt, @UpdatedAt);
                
                SELECT last_insert_rowid();";

            var parameters = new[]
            {
                new SqliteParameter("@ISBN", product.ISBN ?? string.Empty),
                new SqliteParameter("@Title", product.Title ?? string.Empty),
                new SqliteParameter("@Author", product.Author ?? string.Empty),
                new SqliteParameter("@Publisher", product.Publisher ?? string.Empty),
                new SqliteParameter("@MRP", product.MRP),
                new SqliteParameter("@PublisherCost", product.PublisherCost),
                new SqliteParameter("@DefaultDiscountPercent", product.DefaultDiscountPercent),
                new SqliteParameter("@ProfitTarget", product.ProfitTarget.HasValue ? (object)product.ProfitTarget.Value : DBNull.Value),
                new SqliteParameter("@StockLevel", product.StockLevel),
                new SqliteParameter("@ReorderPoint", product.ReorderPoint),
                new SqliteParameter("@CreatedAt", DateTime.Now),
                new SqliteParameter("@UpdatedAt", DateTime.Now)
            };

            var result = _context.ExecuteScalar(sql, parameters);
            return Convert.ToInt32(result);
        }

        public void Update(Product product)
        {
            const string sql = @"
                UPDATE products
                SET title = @Title,
                    author = @Author,
                    publisher = @Publisher,
                    mrp = @MRP,
                    publisher_cost = @PublisherCost,
                    default_discount_percent = @DefaultDiscountPercent,
                    profit_target = @ProfitTarget,
                    stock_level = @StockLevel,
                    reorder_point = @ReorderPoint,
                    updated_at = @UpdatedAt
                WHERE id = @Id";

            var parameters = new[]
            {
                new SqliteParameter("@Id", product.Id),
                new SqliteParameter("@Title", product.Title ?? string.Empty),
                new SqliteParameter("@Author", product.Author ?? string.Empty),
                new SqliteParameter("@Publisher", product.Publisher ?? string.Empty),
                new SqliteParameter("@MRP", product.MRP),
                new SqliteParameter("@PublisherCost", product.PublisherCost),
                new SqliteParameter("@DefaultDiscountPercent", product.DefaultDiscountPercent),
                new SqliteParameter("@ProfitTarget", product.ProfitTarget.HasValue ? (object)product.ProfitTarget.Value : DBNull.Value),
                new SqliteParameter("@StockLevel", product.StockLevel),
                new SqliteParameter("@ReorderPoint", product.ReorderPoint),
                new SqliteParameter("@UpdatedAt", DateTime.Now)
            };

            _context.ExecuteNonQuery(sql, parameters);
        }

        public void Delete(int id)
        {
            const string sql = @"
                UPDATE Products
                SET IsActive = 0,
                    UpdatedAt = @UpdatedAt
                WHERE Id = @Id";

            var parameters = new[]
            {
                new SqliteParameter("@Id", id),
                new SqliteParameter("@UpdatedAt", DateTime.UtcNow)
            };

            _context.ExecuteNonQuery(sql, parameters);
        }

        private Product MapToProduct(IDataRecord record)
        {
            return new Product
            {
                Id = record.GetInt32(0),
                ISBN = record.IsDBNull(1) ? string.Empty : record.GetString(1),
                Title = record.IsDBNull(2) ? string.Empty : record.GetString(2),
                Author = record.IsDBNull(3) ? string.Empty : record.GetString(3),
                Publisher = record.IsDBNull(4) ? string.Empty : record.GetString(4),
                MRP = record.GetDecimal(5),
                PublisherCost = record.GetDecimal(6),
                DefaultDiscountPercent = record.GetDecimal(7),
                ProfitTarget = record.IsDBNull(8) ? null : record.GetDecimal(8),
                StockLevel = record.GetInt32(9),
                ReorderPoint = record.GetInt32(10),
                CreatedAt = record.GetDateTime(11),
                UpdatedAt = record.GetDateTime(12)
            };
        }
    }

    /// <summary>
    /// Interface for Product repository
    /// </summary>
    public interface IProductRepository
    {
        Product? GetById(int id);
        Product? GetByISBN(string isbn);
        List<Product> Search(string searchTerm);
        List<Product> Search(string searchTerm, string? category, string? subcategory);
        List<Product> GetLowStock();
        List<Product> GetAll();
        int Create(Product product);
        void Update(Product product);
        void Delete(int id);
    }
}
