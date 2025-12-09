using BookStoreApp.Models;
using BookStoreApp.Business.Services;
using BookStoreApp.Data.Context;
using BookStoreApp.Data.Repositories;
using System.IO;

namespace BookStoreApp.UI.Forms;

public partial class LoginForm : Form
{
    private readonly LocalDbContext _dbContext;
    private readonly UserRepository _userRepository;
    private readonly AuthenticationService _authService;

    public LoginForm()
    {
        InitializeComponent();

        Log("LoginForm ctor start");

        // Initialize database and services
        _dbContext = new LocalDbContext("./local.db");
        _userRepository = new UserRepository(_dbContext);
        _authService = new AuthenticationService(30);

        Log("After service initialization");

        // Set form properties (in case designer Load isn't wired)
        this.Text = "BookStore POS - Login";
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;

        // Initialize database if needed
        if (!_dbContext.IsDatabaseInitialized())
        {
            InitializeDatabase();
        }

        // Build UI at runtime (InitializeComponent is a no-op in this project)
        CreateLoginUI();

        // Log controls when the form is shown to help diagnose blank UI
        this.Shown += (s, e) =>
        {
            try
            {
                Log($"Shown fired - Controls count: {this.Controls.Count}");
                foreach (Control c in this.Controls)
                {
                    Log($"Control: Name={c.Name}, Type={c.GetType().Name}, Visible={c.Visible}, Location={c.Location}");
                    c.Visible = true;
                    c.BringToFront();
                }
                this.PerformLayout();
                this.Invalidate();
                this.Refresh();
            }
            catch (Exception ex)
            {
                Log("Error in Shown handler: " + ex.ToString());
            }
        };

        Log("LoginForm ctor end");

        // Debug: log stored admin user's hash to verify default password
        try
        {
            var adminUser = _userRepository.GetByUsername("admin");
            if (adminUser != null)
            {
                var hash = adminUser.PasswordHash ?? string.Empty;
                Log($"Stored admin hash (len={hash.Length}): {hash.Substring(0, Math.Min(60, hash.Length))}...");

                // Temporary developer convenience: if the stored hash does not verify
                // against the expected default password, reset it to a newly generated
                // bcrypt hash for `Admin@123`. Remove this in production/testing.
                try
                {
                    bool verifies = BCrypt.Net.BCrypt.Verify("Admin@123", hash);
                    if (!verifies)
                    {
                        var newHash = AuthenticationService.HashPassword("Admin@123");
                        adminUser.PasswordHash = newHash;
                        adminUser.UpdatedAt = DateTime.UtcNow;
                        _userRepository.Update(adminUser);
                        Log("Admin password hash did not verify; reset to known password 'Admin@123'.");
                    }
                    else
                    {
                        Log("Admin hash verifies for 'Admin@123'.");
                    }
                }
                catch (Exception ex)
                {
                    Log("Error verifying/resetting admin hash: " + ex.ToString());
                }
            }
            else
            {
                Log("No admin user found in DB");
            }
        }
        catch (Exception ex)
        {
            Log("Error reading admin user: " + ex.ToString());
        }
    }

    // Minimal InitializeComponent for non-designer forms
    private void InitializeComponent()
    {
        // Intentionally empty - UI controls are built at runtime in CreateLoginUI
    }

    private void InitializeDatabase()
    {
        try
        {
            // Find the schema file by searching up from the current directory
            string? schemaPath = FindSchemaFile("database-schema.sql");
            if (string.IsNullOrEmpty(schemaPath))
            {
                MessageBox.Show("Database schema file not found. Please ensure database-schema.sql is in the config folder.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Application.Exit();
                return;
            }

            _dbContext.InitializeDatabase(schemaPath);
            Log("Database initialized using schema: " + schemaPath);
            MessageBox.Show("Database initialized successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Log("Error initializing database: " + ex.ToString());
            MessageBox.Show($"Error initializing database: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Exit();
        }
    }

    private string? FindSchemaFile(string fileName)
    {
        // Try common locations - check output directory first
        string[] searchPaths = new[]
        {
            // Current directory and nearby
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config", fileName),
            Path.Combine(Directory.GetCurrentDirectory(), fileName),
            Path.Combine(Directory.GetCurrentDirectory(), "config", fileName),
            
            // Search up from the output directory towards the project root
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "config", fileName),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "config", fileName),
            
            // Try from environment
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BookStoreApp", fileName)
        };

        foreach (var path in searchPaths)
        {
            var fullPath = Path.GetFullPath(path);
            if (File.Exists(fullPath))
            {
                return fullPath;
            }
        }

        return null;
    }

    private void LoginForm_Load(object sender, EventArgs e)
    {
        this.Text = "BookStore POS - Login";
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;

        // TODO: Create UI controls
        // For now, create a minimal login interface
        CreateLoginUI();
    }

    private void CreateLoginUI()
    {
        Log("CreateLoginUI start");
        // Username label and textbox
        var lblUsername = new Label
        {
            Text = "Username:",
            Location = new Point(20, 20),
            AutoSize = true
        };
        this.Controls.Add(lblUsername);

        var txtUsername = new TextBox
        {
            Name = "txtUsername",
            Location = new Point(20, 45),
            Width = 260,
            Text = "admin"  // Pre-filled for testing
        };
        this.Controls.Add(txtUsername);

        // Password label and textbox
        var lblPassword = new Label
        {
            Text = "Password:",
            Location = new Point(20, 75),
            AutoSize = true
        };
        this.Controls.Add(lblPassword);

        var txtPassword = new TextBox
        {
            Name = "txtPassword",
            Location = new Point(20, 100),
            Width = 260,
            PasswordChar = '*',
            Text = "Admin@123"  // Pre-filled for testing
        };
        this.Controls.Add(txtPassword);

        // Login button
        var btnLogin = new Button
        {
            Text = "Login",
            Location = new Point(20, 140),
            Width = 100,
            Height = 35
        };
        btnLogin.Click += BtnLogin_Click;
        this.Controls.Add(btnLogin);

        // Exit button
        var btnExit = new Button
        {
            Text = "Exit",
            Location = new Point(180, 140),
            Width = 100,
            Height = 35
        };
        btnExit.Click += (s, e) => Application.Exit();
        this.Controls.Add(btnExit);

        // Status label
        var lblStatus = new Label
        {
            Name = "lblStatus",
            Location = new Point(20, 190),
            Width = 260,
            Height = 50,
            ForeColor = Color.Red,
            AutoSize = false
        };
        this.Controls.Add(lblStatus);

        this.ClientSize = new Size(300, 280);
        Log("CreateLoginUI end - controls added");
    }

    private void BtnLogin_Click(object? sender, EventArgs e)
    {
        Log("BtnLogin_Click invoked");
        var txtUsername = this.Controls["txtUsername"] as TextBox;
        var txtPassword = this.Controls["txtPassword"] as TextBox;
        var lblStatus = this.Controls["lblStatus"] as Label;

        if (txtUsername == null || txtPassword == null || lblStatus == null) return;

        string username = txtUsername.Text.Trim();
        string password = txtPassword.Text;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            lblStatus.Text = "⚠️ Please enter username and password";
            lblStatus.ForeColor = Color.Red;
            return;
        }

        var result = _authService.Authenticate(username, password, _userRepository);

        if (result.Success && result.User != null)
        {
            // Login successful - open main form
            Log("Login success for user: " + result.User.Username);
            lblStatus.Text = "✓ Login successful!";
            lblStatus.ForeColor = Color.Green;

            // Open Order Entry Form (main feature)
            var orderForm = new OrderEntryForm(
                _dbContext,
                new ProductRepository(_dbContext),
                new OrderRepository(_dbContext),
                new ProfitCalculationService(10),  // Global profit target
                new OrderService(
                    new OrderRepository(_dbContext),
                    new ProductRepository(_dbContext),
                    new ProfitCalculationService(10),
                    _authService),
                _authService);

            this.Hide();
            orderForm.ShowDialog();
            this.Close();
        }
        else
        {
            Log("Login failed: " + result.Message);
            lblStatus.Text = $"✗ {result.Message}";
            lblStatus.ForeColor = Color.Red;
            txtPassword.Clear();
            txtPassword.Focus();
        }
    }

    private void Log(string message)
    {
        try
        {
            string appdata = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string dir = Path.Combine(appdata, "BookStoreApp");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string logFile = Path.Combine(dir, "ui-debug.log");
            File.AppendAllText(logFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
        }
        catch
        {
            // swallow logging errors to avoid interfering with UI flow
        }
    }
}
