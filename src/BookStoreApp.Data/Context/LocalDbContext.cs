using BookStoreApp.Models;
using System.Data;
using Microsoft.Data.Sqlite;

namespace BookStoreApp.Data.Context;

/// <summary>
/// SQLite database context for local offline storage
/// Handles all local database operations
/// </summary>
public class LocalDbContext : IDisposable
{
    private readonly string _connectionString;
    private SqliteConnection? _connection;

    public LocalDbContext(string databasePath = "local.db")
    {
        _connectionString = $"Data Source={databasePath};";
    }

    /// <summary>
    /// Get database connection (lazy initialization)
    /// </summary>
    public SqliteConnection GetConnection()
    {
        if (_connection == null)
        {
            _connection = new SqliteConnection(_connectionString);
            _connection.Open();
        }
        else if (_connection.State == ConnectionState.Closed)
        {
            _connection.Open();
        }

        return _connection;
    }

    /// <summary>
    /// Execute a non-query command
    /// </summary>
    public int ExecuteNonQuery(string sql, params SqliteParameter[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        return command.ExecuteNonQuery();
    }

    /// <summary>
    /// Execute a non-query command with transaction
    /// </summary>
    public int ExecuteNonQuery(string sql, SqliteTransaction transaction, params SqliteParameter[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        command.Transaction = transaction;
        return command.ExecuteNonQuery();
    }

    /// <summary>
    /// Execute a query and return a single value
    /// </summary>
    public object? ExecuteScalar(string sql, params SqliteParameter[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        return command.ExecuteScalar();
    }

    /// <summary>
    /// Execute a query and return a data reader
    /// </summary>
    public SqliteDataReader ExecuteReader(string sql, params SqliteParameter[] parameters)
    {
        var command = CreateCommand(sql, parameters);
        return command.ExecuteReader(CommandBehavior.CloseConnection);
    }

    /// <summary>
    /// Execute a query and return a data table
    /// </summary>
    public DataTable ExecuteDataTable(string sql, params SqliteParameter[] parameters)
    {
        var table = new DataTable();
        using var reader = ExecuteReader(sql, parameters);
        table.Load(reader);
        return table;
    }

    /// <summary>
    /// Create a command with parameters
    /// </summary>
    private SqliteCommand CreateCommand(string sql, SqliteParameter[] parameters)
    {
        var command = GetConnection().CreateCommand();
        command.CommandText = sql;

        if (parameters.Length > 0)
        {
            command.Parameters.AddRange(parameters);
        }

        return command;
    }

    /// <summary>
    /// Begin a transaction
    /// </summary>
    public SqliteTransaction BeginTransaction()
    {
        return GetConnection().BeginTransaction();
    }

    /// <summary>
    /// Check if database exists and is initialized
    /// </summary>
    public bool IsDatabaseInitialized()
    {
        try
        {
            var result = ExecuteScalar(
                "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='users'");
            return (long?)result > 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Initialize database with schema
    /// </summary>
    public void InitializeDatabase(string schemaFilePath)
    {
        if (!File.Exists(schemaFilePath))
        {
            throw new FileNotFoundException($"Schema file not found: {schemaFilePath}");
        }

        var schema = File.ReadAllText(schemaFilePath);
        var commands = schema.Split(new[] { ";" }, StringSplitOptions.RemoveEmptyEntries);

        using var transaction = BeginTransaction();
        try
        {
            foreach (var cmd in commands)
            {
                if (!string.IsNullOrWhiteSpace(cmd))
                {
                    ExecuteNonQuery(cmd.Trim(), transaction);
                }
            }
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        // Seed sample products if table is empty
        try
        {
            var countObj = ExecuteScalar("SELECT COUNT(*) FROM products");
            long count = 0;
            if (countObj is long l) count = l;
            else if (countObj is int i) count = i;

            if (count == 0)
            {
                // Insert a few dummy books
                var now = DateTime.UtcNow;
                const string insertSql = @"
                    INSERT INTO products (isbn, title, author, publisher, mrp, publisher_cost, default_discount_percent, profit_target, stock_level, reorder_point, created_at, updated_at)
                    VALUES (@isbn, @title, @author, @publisher, @mrp, @publisher_cost, @default_discount_percent, @profit_target, @stock_level, @reorder_point, @created_at, @updated_at);
                ";

                var samples = new[] {
                    new { isbn = "978-0132350884", title = "Clean Code", author = "Robert C. Martin", publisher = "Prentice Hall", mrp = 1200m, cost = 900m, discount = 10m, profit = (decimal?)null, stock = 50, reorder = 10 },
                    new { isbn = "978-0201633610", title = "Design Patterns", author = "Erich Gamma et al.", publisher = "Addison-Wesley", mrp = 1500m, cost = 1050m, discount = 5m, profit = (decimal?)null, stock = 30, reorder = 5 },
                    new { isbn = "978-1491950357", title = "Refactoring", author = "Martin Fowler", publisher = "Addison-Wesley", mrp = 1100m, cost = 825m, discount = 7m, profit = (decimal?)null, stock = 25, reorder = 8 }
                };

                using var seedTransaction = BeginTransaction();
                try
                {
                    foreach (var s in samples)
                    {
                        var parameters = new[] {
                            new Microsoft.Data.Sqlite.SqliteParameter("@isbn", s.isbn),
                            new Microsoft.Data.Sqlite.SqliteParameter("@title", s.title),
                            new Microsoft.Data.Sqlite.SqliteParameter("@author", s.author),
                            new Microsoft.Data.Sqlite.SqliteParameter("@publisher", s.publisher),
                            new Microsoft.Data.Sqlite.SqliteParameter("@mrp", s.mrp),
                            new Microsoft.Data.Sqlite.SqliteParameter("@publisher_cost", s.cost),
                            new Microsoft.Data.Sqlite.SqliteParameter("@default_discount_percent", s.discount),
                            new Microsoft.Data.Sqlite.SqliteParameter("@profit_target", s.profit.HasValue ? (object)s.profit.Value : DBNull.Value),
                            new Microsoft.Data.Sqlite.SqliteParameter("@stock_level", s.stock),
                            new Microsoft.Data.Sqlite.SqliteParameter("@reorder_point", s.reorder),
                            new Microsoft.Data.Sqlite.SqliteParameter("@created_at", now),
                            new Microsoft.Data.Sqlite.SqliteParameter("@updated_at", now)
                        };

                        ExecuteNonQuery(insertSql, seedTransaction, parameters);
                    }
                    seedTransaction.Commit();
                }
                catch
                {
                    seedTransaction.Rollback();
                    throw;
                }
            }
        }
        catch (Exception ex)
        {
            // Log but don't fail - seeding is optional
            System.Diagnostics.Debug.WriteLine($"Warning: Product seeding failed: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _connection?.Close();
        _connection?.Dispose();
        GC.SuppressFinalize(this);
    }

    public void Close()
    {
        _connection?.Close();
    }
}
