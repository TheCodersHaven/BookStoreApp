using BookStoreApp.Models;
using System;

namespace BookStoreApp.Business.Services;

/// <summary>
/// Authentication and authorization service
/// Handles user login, session management, and role-based checks
/// </summary>
public class AuthenticationService
{
    private User? _currentUser;
    private DateTime _lastActivityTime;
    private readonly int _sessionTimeoutMinutes;

    public User? CurrentUser => _currentUser;
    public bool IsAuthenticated => _currentUser != null && !IsSessionExpired;
    public UserRole CurrentRole => _currentUser?.Role ?? UserRole.Salesman;

    public AuthenticationService(int sessionTimeoutMinutes = 30)
    {
        _sessionTimeoutMinutes = sessionTimeoutMinutes;
    }

    /// <summary>
    /// Authenticate user with username and password
    /// </summary>
    public AuthenticationResult Authenticate(string username, string password, IUserRepository userRepository)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return new AuthenticationResult
            {
                Success = false,
                Message = "Username and password are required"
            };
        }

        var user = userRepository.GetByUsername(username);

        if (user == null || !user.IsActive)
        {
            return new AuthenticationResult
            {
                Success = false,
                Message = "Invalid username or account is inactive"
            };
        }

        // Verify password using BCrypt
        if (!VerifyPassword(password, user.PasswordHash))
        {
            return new AuthenticationResult
            {
                Success = false,
                Message = "Invalid password"
            };
        }

        // Set current user and reset session timeout
        _currentUser = user;
        _lastActivityTime = DateTime.UtcNow;

        // Update last login
        user.LastLogin = DateTime.UtcNow;
        userRepository.Update(user);

        return new AuthenticationResult
        {
            Success = true,
            Message = "Login successful",
            User = user
        };
    }

    /// <summary>
    /// Logout current user
    /// </summary>
    public void Logout()
    {
        _currentUser = null;
    }

    /// <summary>
    /// Check if current session has expired
    /// </summary>
    public bool IsSessionExpired
    {
        get
        {
            if (_currentUser == null) return true;
            return DateTime.UtcNow.Subtract(_lastActivityTime).TotalMinutes > _sessionTimeoutMinutes;
        }
    }

    /// <summary>
    /// Update last activity time (reset session timeout)
    /// </summary>
    public void UpdateActivity()
    {
        if (_currentUser != null)
        {
            _lastActivityTime = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Check if current user has specific permission
    /// </summary>
    public bool HasPermission(Permission permission)
    {
        if (!IsAuthenticated) return false;

        return _currentUser!.Role switch
        {
            UserRole.Owner => true,  // Owner has all permissions
            UserRole.Admin => permission != Permission.OverrideDiscount,  // Admin can do most things except override
            UserRole.Manager => permission == Permission.OverrideDiscount || 
                               permission == Permission.ViewReports ||
                               permission == Permission.ManageInventory,
            UserRole.Salesman => permission == Permission.CreateOrder || 
                                permission == Permission.ViewOwnSales,
            _ => false
        };
    }

    /// <summary>
    /// Verify password against hash (BCrypt)
    /// </summary>
    private bool VerifyPassword(string password, string hash)
    {
        try
        {
            // Using BCrypt.Net-Core library
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Hash password for storage (BCrypt)
    /// </summary>
    public static string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }
}

/// <summary>
/// Authentication result
/// </summary>
public class AuthenticationResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public User? User { get; set; }
}

/// <summary>
/// Permission enum for role-based access control
/// </summary>
[Flags]
public enum Permission
{
    CreateOrder = 1,
    OverrideDiscount = 2,
    ManageInventory = 4,
    ViewReports = 8,
    ManageUsers = 16,
    ManageSettings = 32,
    ViewAuditLog = 64,
    DeleteOrder = 128,
    ViewAllSales = 256
}

/// <summary>
/// User repository interface for data access
/// </summary>
public interface IUserRepository
{
    User? GetByUsername(string username);
    User? GetById(int id);
    void Update(User user);
    void Create(User user);
    List<User> GetAll();
}
