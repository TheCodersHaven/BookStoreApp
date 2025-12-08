using System;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using System.Data.SQLite;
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
                SELECT Id, ISBN, Title, Author, Publisher, MRP, PublisherCost, 
                       DefaultDiscountPercent, ProfitTarget, StockLevel, ReorderPoint, 
                       CreatedAt, UpdatedAt
                FROM Products
                WHERE Id = @Id";

            var parameters = new[] { new SQLiteParameter("@Id", id) };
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
                SELECT Id, ISBN, Title, Author, Publisher, MRP, PublisherCost, 
                       DefaultDiscountPercent, ProfitTarget, StockLevel, ReorderPoint, 
                       CreatedAt, UpdatedAt
                FROM Products
                WHERE ISBN = @ISBN";

            var parameters = new[] { new SQLiteParameter("@ISBN", isbn ?? string.Empty) };
            using (var reader = _context.ExecuteReader(sql, parameters))
            {
                if (reader.Read())
                    return MapToProduct(reader);
            }

            return null;
        }

        public List<Product> Search(string searchTerm)
        {
            const string sql = @"
                SELECT Id, ISBN, Title, Author, Publisher, MRP, PublisherCost, 
                       DefaultDiscountPercent, ProfitTarget, StockLevel, ReorderPoint, 
                       CreatedAt, UpdatedAt
                FROM Products
                WHERE Title LIKE @SearchTerm 
                   OR Author LIKE @SearchTerm 
                   OR ISBN LIKE @SearchTerm
                LIMIT 100";

            var searchPattern = $"%{searchTerm}%";
            var parameters = new[] { new SQLiteParameter("@SearchTerm", searchPattern) };

            var products = new List<Product>();
            using (var reader = _context.ExecuteReader(sql, parameters))
            {
                while (reader.Read())
                    products.Add(MapToProduct(reader));
            }

            return products;
        }

        public List<Product> GetLowStock()
        {
            const string sql = @"
                SELECT Id, ISBN, Title, Author, Publisher, MRP, PublisherCost, 
                       DefaultDiscountPercent, ProfitTarget, StockLevel, ReorderPoint, 
                       CreatedAt, UpdatedAt
                                FROM Products
                                WHERE StockLevel <= ReorderPoint
                                    AND IsActive = 1
                                ORDER BY StockLevel ASC";

            var products = new List<Product>();
            using (var reader = _context.ExecuteReader(sql, Array.Empty<SQLiteParameter>()))
            {
                while (reader.Read())
                    products.Add(MapToProduct(reader));
            }

            return products;
        }

        public List<Product> GetAll()
        {
            const string sql = @"
                SELECT Id, ISBN, Title, Author, Publisher, MRP, PublisherCost, 
                       DefaultDiscountPercent, ProfitTarget, StockLevel, ReorderPoint, 
                       CreatedAt, UpdatedAt
                FROM Products
                WHERE IsActive = 1
                ORDER BY Title ASC";

            var products = new List<Product>();
            using (var reader = _context.ExecuteReader(sql, Array.Empty<SQLiteParameter>()))
            {
                while (reader.Read())
                    products.Add(MapToProduct(reader));
            }

            return products;
        }

        public int Create(Product product)
        {
            const string sql = @"
                INSERT INTO Products 
                (ISBN, Title, Author, Publisher, MRP, PublisherCost, 
                 DefaultDiscountPercent, ProfitTarget, StockLevel, ReorderPoint, CreatedAt, UpdatedAt)
                VALUES 
                (@ISBN, @Title, @Author, @Publisher, @MRP, @PublisherCost, 
                 @DefaultDiscountPercent, @ProfitTarget, @StockLevel, @ReorderPoint, @CreatedAt, @UpdatedAt);
                
                SELECT last_insert_rowid();";

            var parameters = new[]
            {
                new SQLiteParameter("@ISBN", product.ISBN ?? string.Empty),
                new SQLiteParameter("@Title", product.Title ?? string.Empty),
                new SQLiteParameter("@Author", product.Author ?? string.Empty),
                new SQLiteParameter("@Publisher", product.Publisher ?? string.Empty),
                new SQLiteParameter("@MRP", product.MRP),
                new SQLiteParameter("@PublisherCost", product.PublisherCost),
                new SQLiteParameter("@DefaultDiscountPercent", product.DefaultDiscountPercent),
                new SQLiteParameter("@ProfitTarget", product.ProfitTarget.HasValue ? (object)product.ProfitTarget.Value : DBNull.Value),
                new SQLiteParameter("@StockLevel", product.StockLevel),
                new SQLiteParameter("@ReorderPoint", product.ReorderPoint),
                new SQLiteParameter("@CreatedAt", DateTime.Now),
                new SQLiteParameter("@UpdatedAt", DateTime.Now)
            };

            var result = _context.ExecuteScalar(sql, parameters);
            return Convert.ToInt32(result);
        }

        public void Update(Product product)
        {
            const string sql = @"
                UPDATE Products
                SET Title = @Title,
                    Author = @Author,
                    Publisher = @Publisher,
                    MRP = @MRP,
                    PublisherCost = @PublisherCost,
                    DefaultDiscountPercent = @DefaultDiscountPercent,
                    ProfitTarget = @ProfitTarget,
                    StockLevel = @StockLevel,
                    ReorderPoint = @ReorderPoint,
                    UpdatedAt = @UpdatedAt
                WHERE Id = @Id";

            var parameters = new[]
            {
                new SQLiteParameter("@Id", product.Id),
                new SQLiteParameter("@Title", product.Title ?? string.Empty),
                new SQLiteParameter("@Author", product.Author ?? string.Empty),
                new SQLiteParameter("@Publisher", product.Publisher ?? string.Empty),
                new SQLiteParameter("@MRP", product.MRP),
                new SQLiteParameter("@PublisherCost", product.PublisherCost),
                new SQLiteParameter("@DefaultDiscountPercent", product.DefaultDiscountPercent),
                new SQLiteParameter("@ProfitTarget", product.ProfitTarget.HasValue ? (object)product.ProfitTarget.Value : DBNull.Value),
                new SQLiteParameter("@StockLevel", product.StockLevel),
                new SQLiteParameter("@ReorderPoint", product.ReorderPoint),
                new SQLiteParameter("@UpdatedAt", DateTime.Now)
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
                new SQLiteParameter("@Id", id),
                new SQLiteParameter("@UpdatedAt", DateTime.UtcNow)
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
        List<Product> GetLowStock();
        List<Product> GetAll();
        int Create(Product product);
        void Update(Product product);
        void Delete(int id);
    }
}
