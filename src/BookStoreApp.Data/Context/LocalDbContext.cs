using BookStoreApp.Models;
using System.Data;
using System.Data.SQLite;

namespace BookStoreApp.Data.Context;

/// <summary>
/// SQLite database context for local offline storage
/// Handles all local database operations
/// </summary>
public class LocalDbContext : IDisposable
{
    private readonly string _connectionString;
    private SQLiteConnection? _connection;

    public LocalDbContext(string databasePath = "local.db")
    {
        _connectionString = $"Data Source={databasePath};Version=3;";
    }

    /// <summary>
    /// Get database connection (lazy initialization)
    /// </summary>
    public SQLiteConnection GetConnection()
    {
        if (_connection == null)
        {
            _connection = new SQLiteConnection(_connectionString);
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
    public int ExecuteNonQuery(string sql, params SQLiteParameter[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        return command.ExecuteNonQuery();
    }

    /// <summary>
    /// Execute a query and return a single value
    /// </summary>
    public object? ExecuteScalar(string sql, params SQLiteParameter[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        return command.ExecuteScalar();
    }

    /// <summary>
    /// Execute a query and return a data reader
    /// </summary>
    public SQLiteDataReader ExecuteReader(string sql, params SQLiteParameter[] parameters)
    {
        var command = CreateCommand(sql, parameters);
        return command.ExecuteReader(CommandBehavior.CloseConnection);
    }

    /// <summary>
    /// Execute a query and return a data table
    /// </summary>
    public DataTable ExecuteDataTable(string sql, params SQLiteParameter[] parameters)
    {
        using var adapter = new SQLiteDataAdapter(CreateCommand(sql, parameters));
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    /// <summary>
    /// Create a command with parameters
    /// </summary>
    private SQLiteCommand CreateCommand(string sql, SQLiteParameter[] parameters)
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
    public SQLiteTransaction BeginTransaction()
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
                    ExecuteNonQuery(cmd.Trim());
                }
            }
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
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

/// <summary>
/// Supabase/PostgreSQL database context (for cloud sync)
/// Will be implemented for cloud data synchronization
/// </summary>
public class RemoteDbContext
{
    private readonly string _supabaseUrl;
    private readonly string _apiKey;

    public RemoteDbContext(string supabaseUrl, string apiKey)
    {
        _supabaseUrl = supabaseUrl;
        _apiKey = apiKey;
    }

    /// <summary>
    /// Initialize Supabase client
    /// Implementation depends on Supabase.csharp library
    /// </summary>
    public async Task InitializeAsync()
    {
        // TODO: Implement Supabase client initialization
        // var options = new SupabaseOptions
        // {
        //     AutoConnectRealtime = true,
        // };
        // var supabase = new Client(_supabaseUrl, _apiKey, options);
        // await supabase.InitializeAsync();
    }

    /// <summary>
    /// Get Supabase client for queries
    /// </summary>
    public object? GetClient()
    {
        // TODO: Return initialized Supabase client
        return null;
    }
}
