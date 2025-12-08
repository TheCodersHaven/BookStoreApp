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

    public int Create(User user)
    {
        const string sql = @"
            INSERT INTO users (username, email, password_hash, role, is_active, created_at, updated_at)
            VALUES (@username, @email, @password_hash, @role, @is_active, @created_at, @updated_at);
            SELECT last_insert_rowid();";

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

        var result = _context.ExecuteScalar(sql, parameters);
        return Convert.ToInt32(result);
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
/// Interface for User repository
/// </summary>
public interface IUserRepository
{
    User? GetByUsername(string username);
    User? GetById(int id);
    int Create(User user);
    void Update(User user);
    List<User> GetAll();
}

