using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using BookStoreApp.Models;
using BookStoreApp.Data.Repositories;
using BCrypt.Net;

namespace BookStoreApp.UI.Forms
{
    /// <summary>
    /// Form for managing application users (admin only).
    /// Allows creating, editing, and deactivating user accounts.
    /// </summary>
    public partial class UserManagementForm : Form
    {
        private readonly UserRepository _userRepository;
        private User? _selectedUser;

        public UserManagementForm(UserRepository userRepository)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            InitializeComponent();
            LoadUsers();
        }

        private void InitializeComponent()
        {
            this.Text = "User Management";
            this.Width = 1000;
            this.Height = 600;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 10);

            // Title
            var lblTitle = new Label
            {
                Text = "User Account Management",
                Location = new Point(20, 20),
                Width = 500,
                Font = new Font("Segoe UI", 14, FontStyle.Bold)
            };

            // Users DataGridView
            var dgvUsers = new DataGridView
            {
                Name = "dgvUsers",
                Location = new Point(20, 60),
                Width = 950,
                Height = 300,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            dgvUsers.Columns.Add("Id", "ID");
            dgvUsers.Columns.Add("Username", "Username");
            dgvUsers.Columns.Add("Email", "Email");
            dgvUsers.Columns.Add("Role", "Role");
            dgvUsers.Columns.Add("Active", "Active");
            dgvUsers.Columns.Add("LastLogin", "Last Login");

            dgvUsers.Columns["Id"].Width = 50;
            dgvUsers.Columns["Username"].Width = 150;
            dgvUsers.Columns["Email"].Width = 200;
            dgvUsers.Columns["Role"].Width = 120;
            dgvUsers.Columns["Active"].Width = 80;
            dgvUsers.Columns["LastLogin"].Width = 150;

            dgvUsers.CellClick += DgvUsers_CellClick;

            // Input Panel
            var pnlInput = new GroupBox
            {
                Text = "User Details",
                Location = new Point(20, 380),
                Width = 950,
                Height = 140
            };

            // Username
            var lblUsername = new Label { Text = "Username:", Location = new Point(10, 30), Width = 80 };
            var txtUsername = new TextBox { Name = "txtUsername", Location = new Point(100, 30), Width = 180 };

            // Email
            var lblEmail = new Label { Text = "Email:", Location = new Point(300, 30), Width = 80 };
            var txtEmail = new TextBox { Name = "txtEmail", Location = new Point(390, 30), Width = 220 };

            // Password
            var lblPassword = new Label { Text = "Password:", Location = new Point(630, 30), Width = 80 };
            var txtPassword = new TextBox { Name = "txtPassword", Location = new Point(720, 30), Width = 180, PasswordChar = '*' };

            // Role
            var lblRole = new Label { Text = "Role:", Location = new Point(10, 70), Width = 80 };
            var cmbRole = new ComboBox
            {
                Name = "cmbRole",
                Location = new Point(100, 70),
                Width = 180,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbRole.Items.Add("Owner");
            cmbRole.Items.Add("Admin");
            cmbRole.Items.Add("Manager");
            cmbRole.Items.Add("Salesman");
            cmbRole.SelectedIndex = 3;

            // Active Checkbox
            var chkActive = new CheckBox
            {
                Name = "chkActive",
                Text = "Active",
                Location = new Point(300, 73),
                Checked = true
            };

            // Add controls to input panel
            pnlInput.Controls.Add(lblUsername);
            pnlInput.Controls.Add(txtUsername);
            pnlInput.Controls.Add(lblEmail);
            pnlInput.Controls.Add(txtEmail);
            pnlInput.Controls.Add(lblPassword);
            pnlInput.Controls.Add(txtPassword);
            pnlInput.Controls.Add(lblRole);
            pnlInput.Controls.Add(cmbRole);
            pnlInput.Controls.Add(chkActive);

            // Buttons
            var btnAdd = new Button { Text = "Add New User", Location = new Point(20, 540), Width = 140, Height = 30 };
            btnAdd.Click += BtnAdd_Click;

            var btnUpdate = new Button { Text = "Update User", Location = new Point(170, 540), Width = 140, Height = 30 };
            btnUpdate.Click += BtnUpdate_Click;

            var btnRefresh = new Button { Text = "Refresh", Location = new Point(320, 540), Width = 100, Height = 30 };
            btnRefresh.Click += (s, e) => LoadUsers();

            // Add main controls
            this.Controls.Add(lblTitle);
            this.Controls.Add(dgvUsers);
            this.Controls.Add(pnlInput);
            this.Controls.Add(btnAdd);
            this.Controls.Add(btnUpdate);
            this.Controls.Add(btnRefresh);
        }

        private void LoadUsers()
        {
            try
            {
                var dgv = this.Controls["dgvUsers"] as DataGridView;
                if (dgv == null) return;

                dgv.Rows.Clear();
                var users = _userRepository.GetAll();

                foreach (var user in users)
                {
                    dgv.Rows.Add(
                        user.Id,
                        user.Username,
                        user.Email,
                        user.Role.ToString(),
                        user.IsActive ? "Yes" : "No",
                        user.LastLogin?.ToString("g") ?? "Never"
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading users: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvUsers_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var dgv = sender as DataGridView;
            if (dgv == null) return;

            var row = dgv.Rows[e.RowIndex];
            if (int.TryParse(row.Cells[0].Value?.ToString(), out int userId))
            {
                _selectedUser = _userRepository.GetById(userId);
                if (_selectedUser != null)
                {
                    PopulateFields(_selectedUser);
                }
            }
        }

        private void PopulateFields(User user)
        {
            (this.Controls.Find("txtUsername", true).FirstOrDefault() as TextBox)!.Text = user.Username;
            (this.Controls.Find("txtEmail", true).FirstOrDefault() as TextBox)!.Text = user.Email;
            (this.Controls.Find("txtPassword", true).FirstOrDefault() as TextBox)!.Text = string.Empty; // Don't show password hash
            (this.Controls.Find("cmbRole", true).FirstOrDefault() as ComboBox)!.SelectedItem = user.Role.ToString();
            (this.Controls.Find("chkActive", true).FirstOrDefault() as CheckBox)!.Checked = user.IsActive;
        }

        private void ClearFields()
        {
            _selectedUser = null;
            (this.Controls.Find("txtUsername", true).FirstOrDefault() as TextBox)!.Text = string.Empty;
            (this.Controls.Find("txtEmail", true).FirstOrDefault() as TextBox)!.Text = string.Empty;
            (this.Controls.Find("txtPassword", true).FirstOrDefault() as TextBox)!.Text = string.Empty;
            (this.Controls.Find("cmbRole", true).FirstOrDefault() as ComboBox)!.SelectedIndex = 3;
            (this.Controls.Find("chkActive", true).FirstOrDefault() as CheckBox)!.Checked = true;
        }

        private void BtnAdd_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidateFields()) return;

                var username = (this.Controls.Find("txtUsername", true).FirstOrDefault() as TextBox)!.Text;
                var email = (this.Controls.Find("txtEmail", true).FirstOrDefault() as TextBox)!.Text;
                var password = (this.Controls.Find("txtPassword", true).FirstOrDefault() as TextBox)!.Text;
                var roleStr = (this.Controls.Find("cmbRole", true).FirstOrDefault() as ComboBox)!.SelectedItem?.ToString() ?? "Salesman";

                if (string.IsNullOrEmpty(password))
                {
                    MessageBox.Show("Password is required for new users.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var user = new User
                {
                    Username = username,
                    Email = email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                    Role = Enum.Parse<UserRole>(roleStr),
                    IsActive = true
                };

                _userRepository.Create(user);
                LoadUsers();
                ClearFields();
                MessageBox.Show("User created successfully.", "Success");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error creating user: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnUpdate_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_selectedUser == null)
                {
                    MessageBox.Show("Please select a user to update.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!ValidateFields()) return;

                var password = (this.Controls.Find("txtPassword", true).FirstOrDefault() as TextBox)!.Text;
                var roleStr = (this.Controls.Find("cmbRole", true).FirstOrDefault() as ComboBox)!.SelectedItem?.ToString() ?? "Salesman";

                _selectedUser.Username = (this.Controls.Find("txtUsername", true).FirstOrDefault() as TextBox)!.Text;
                _selectedUser.Email = (this.Controls.Find("txtEmail", true).FirstOrDefault() as TextBox)!.Text;
                _selectedUser.Role = Enum.Parse<UserRole>(roleStr);
                _selectedUser.IsActive = (this.Controls.Find("chkActive", true).FirstOrDefault() as CheckBox)!.Checked;

                // Only update password if a new one was entered
                if (!string.IsNullOrEmpty(password))
                {
                    _selectedUser.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
                }

                _userRepository.Update(_selectedUser);
                LoadUsers();
                ClearFields();
                MessageBox.Show("User updated successfully.", "Success");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating user: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateFields()
        {
            var username = (this.Controls.Find("txtUsername", true).FirstOrDefault() as TextBox)?.Text ?? string.Empty;
            var email = (this.Controls.Find("txtEmail", true).FirstOrDefault() as TextBox)?.Text ?? string.Empty;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email))
            {
                MessageBox.Show("Please fill in all required fields (Username, Email).", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!email.Contains("@"))
            {
                MessageBox.Show("Please enter a valid email address.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }
    }
}
