using System;
using System.Drawing;
using System.Windows.Forms;
using BookStoreApp.Models;
using BookStoreApp.Data.Context;
using Microsoft.Data.Sqlite;

namespace BookStoreApp.UI.Forms
{
    /// <summary>
    /// Form for managing system-wide settings like profit targets and manager discount limits.
    /// </summary>
    public partial class SettingsForm : Form
    {
        private readonly LocalDbContext _context;
        private SystemSettings _currentSettings = null!;

        public SettingsForm(LocalDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            InitializeComponent();
            LoadSettings();
        }

        private void InitializeComponent()
        {
            this.Text = "System Settings";
            this.Width = 600;
            this.Height = 400;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 10);

            // Title
            var lblTitle = new Label
            {
                Text = "System Configuration",
                Location = new Point(20, 20),
                Width = 300,
                Font = new Font("Segoe UI", 14, FontStyle.Bold)
            };

            // Settings Panel
            var pnlSettings = new GroupBox
            {
                Text = "Settings",
                Location = new Point(20, 60),
                Width = 540,
                Height = 250
            };

            // Global Profit Target
            var lblProfitTarget = new Label
            {
                Text = "Global Profit Target (%):",
                Location = new Point(20, 30),
                Width = 200
            };
            var txtProfitTarget = new TextBox
            {
                Name = "txtProfitTarget",
                Location = new Point(220, 30),
                Width = 100
            };

            // Manager Max Discount Override
            var lblManagerDiscount = new Label
            {
                Text = "Manager Max Discount Override (%):",
                Location = new Point(20, 70),
                Width = 200
            };
            var txtManagerDiscount = new TextBox
            {
                Name = "txtManagerDiscount",
                Location = new Point(220, 70),
                Width = 100
            };

            // Session Timeout
            var lblSessionTimeout = new Label
            {
                Text = "Session Timeout (minutes):",
                Location = new Point(20, 110),
                Width = 200
            };
            var txtSessionTimeout = new TextBox
            {
                Name = "txtSessionTimeout",
                Location = new Point(220, 110),
                Width = 100
            };

            // Last Updated
            var lblLastUpdated = new Label
            {
                Text = "Last Updated:",
                Location = new Point(20, 150),
                Width = 200
            };
            var lblLastUpdatedValue = new Label
            {
                Name = "lblLastUpdatedValue",
                Text = DateTime.Now.ToString("g"),
                Location = new Point(220, 150),
                Width = 300
            };

            // Info Box
            var infoBox = new GroupBox
            {
                Text = "Information",
                Location = new Point(20, 200),
                Width = 500,
                Height = 80
            };

            var lblInfo = new Label
            {
                Text = "Global Profit Target: Minimum profit % for all orders\r\n" +
                       "Manager Override: Maximum additional discount a Manager can apply\r\n" +
                       "Session Timeout: Auto-logout time for idle users",
                Location = new Point(10, 20),
                Width = 480,
                Height = 60,
                AutoSize = false
            };
            infoBox.Controls.Add(lblInfo);

            // Add controls to settings panel
            pnlSettings.Controls.Add(lblProfitTarget);
            pnlSettings.Controls.Add(txtProfitTarget);
            pnlSettings.Controls.Add(lblManagerDiscount);
            pnlSettings.Controls.Add(txtManagerDiscount);
            pnlSettings.Controls.Add(lblSessionTimeout);
            pnlSettings.Controls.Add(txtSessionTimeout);
            pnlSettings.Controls.Add(lblLastUpdated);
            pnlSettings.Controls.Add(lblLastUpdatedValue);

            // Buttons
            var btnSave = new Button
            {
                Text = "Save Settings",
                Location = new Point(20, 330),
                Width = 120,
                Height = 35,
                BackColor = Color.CornflowerBlue,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnSave.Click += BtnSave_Click;

            var btnReset = new Button
            {
                Text = "Reset to Defaults",
                Location = new Point(150, 330),
                Width = 140,
                Height = 35
            };
            btnReset.Click += BtnReset_Click;

            // Add all controls
            this.Controls.Add(lblTitle);
            this.Controls.Add(pnlSettings);
            this.Controls.Add(infoBox);
            this.Controls.Add(btnSave);
            this.Controls.Add(btnReset);
        }

        private void LoadSettings()
        {
            try
            {
                const string sql = @"
                    SELECT GlobalProfitTargetPercent, ManagerMaxDiscountOverridePercent, 
                           SessionTimeoutMinutes, UpdatedAt
                    FROM SystemSettings
                    LIMIT 1";

                using (var reader = _context.ExecuteReader(sql, System.Array.Empty<SqliteParameter>()))
                {
                    if (reader.Read())
                    {
                        _currentSettings = new SystemSettings
                        {
                            GlobalProfitTargetPercent = reader.GetDecimal(0),
                            ManagerMaxDiscountOverridePercent = reader.GetDecimal(1),
                            SessionTimeoutMinutes = reader.GetInt32(2),
                            UpdatedAt = reader.GetDateTime(3)
                        };
                    }
                    else
                    {
                        // Create default settings if none exist
                        _currentSettings = new SystemSettings();
                        SaveSettings(_currentSettings);
                    }
                }

                // Populate form fields
                (this.Controls.Find("txtProfitTarget", true).FirstOrDefault() as TextBox)!.Text = _currentSettings.GlobalProfitTargetPercent.ToString("F2");
                (this.Controls.Find("txtManagerDiscount", true).FirstOrDefault() as TextBox)!.Text = _currentSettings.ManagerMaxDiscountOverridePercent.ToString("F2");
                (this.Controls.Find("txtSessionTimeout", true).FirstOrDefault() as TextBox)!.Text = _currentSettings.SessionTimeoutMinutes.ToString();
                (this.Controls.Find("lblLastUpdatedValue", true).FirstOrDefault() as Label)!.Text = _currentSettings.UpdatedAt.ToString("g");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading settings: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidateFields())
                    return;

                _currentSettings.GlobalProfitTargetPercent = decimal.Parse((this.Controls.Find("txtProfitTarget", true).FirstOrDefault() as TextBox)!.Text);
                _currentSettings.ManagerMaxDiscountOverridePercent = decimal.Parse((this.Controls.Find("txtManagerDiscount", true).FirstOrDefault() as TextBox)!.Text);
                _currentSettings.SessionTimeoutMinutes = int.Parse((this.Controls.Find("txtSessionTimeout", true).FirstOrDefault() as TextBox)!.Text);
                _currentSettings.UpdatedAt = DateTime.UtcNow;

                SaveSettings(_currentSettings);

                (this.Controls.Find("lblLastUpdatedValue", true).FirstOrDefault() as Label)!.Text = _currentSettings.UpdatedAt.ToString("g");
                MessageBox.Show("Settings saved successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving settings: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnReset_Click(object? sender, EventArgs e)
        {
            var result = MessageBox.Show("Reset all settings to default values?", "Confirm Reset", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
                return;

            _currentSettings = new SystemSettings();
            LoadSettings();
            MessageBox.Show("Settings reset to defaults.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private bool ValidateFields()
        {
            var profitText = (this.Controls.Find("txtProfitTarget", true).FirstOrDefault() as TextBox)?.Text ?? string.Empty;
            var discountText = (this.Controls.Find("txtManagerDiscount", true).FirstOrDefault() as TextBox)?.Text ?? string.Empty;
            var timeoutText = (this.Controls.Find("txtSessionTimeout", true).FirstOrDefault() as TextBox)?.Text ?? string.Empty;

            if (!decimal.TryParse(profitText, out var profit) || profit < 0 || profit > 100)
            {
                MessageBox.Show("Global Profit Target must be a number between 0 and 100.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!decimal.TryParse(discountText, out var discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Manager Discount Override must be a number between 0 and 100.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!int.TryParse(timeoutText, out var timeout) || timeout < 1 || timeout > 480)
            {
                MessageBox.Show("Session Timeout must be between 1 and 480 minutes.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void SaveSettings(SystemSettings settings)
        {
            const string sql = @"
                UPDATE SystemSettings
                SET GlobalProfitTargetPercent = @ProfitTarget,
                    ManagerMaxDiscountOverridePercent = @ManagerDiscount,
                    SessionTimeoutMinutes = @SessionTimeout,
                    UpdatedAt = @UpdatedAt
                WHERE Id = 1";

            var parameters = new[]
            {
                new SqliteParameter("@ProfitTarget", settings.GlobalProfitTargetPercent),
                new SqliteParameter("@ManagerDiscount", settings.ManagerMaxDiscountOverridePercent),
                new SqliteParameter("@SessionTimeout", settings.SessionTimeoutMinutes),
                new SqliteParameter("@UpdatedAt", DateTime.UtcNow)
            };

            _context.ExecuteNonQuery(sql, parameters);
        }
    }
}
