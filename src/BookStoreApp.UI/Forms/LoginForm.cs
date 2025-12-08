using BookStoreApp.Models;
using BookStoreApp.Business.Services;
using BookStoreApp.Data.Context;
using BookStoreApp.Data.Repositories;

namespace BookStoreApp.UI.Forms;

public partial class LoginForm : Form
{
    private readonly LocalDbContext _dbContext;
    private readonly UserRepository _userRepository;
    private readonly AuthenticationService _authService;

    public LoginForm()
    {
        InitializeComponent();
        
        // Initialize database and services
        _dbContext = new LocalDbContext("./local.db");
        _userRepository = new UserRepository(_dbContext);
        _authService = new AuthenticationService(30);

        // Initialize database if needed
        if (!_dbContext.IsDatabaseInitialized())
        {
            InitializeDatabase();
        }
    }

    private void InitializeDatabase()
    {
        try
        {
            _dbContext.InitializeDatabase("./config/database-schema.sql");
            MessageBox.Show("Database initialized successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error initializing database: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Exit();
        }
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
    }

    private void BtnLogin_Click(object? sender, EventArgs e)
    {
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
            lblStatus.Text = $"✗ {result.Message}";
            lblStatus.ForeColor = Color.Red;
            txtPassword.Clear();
            txtPassword.Focus();
        }
    }
}
