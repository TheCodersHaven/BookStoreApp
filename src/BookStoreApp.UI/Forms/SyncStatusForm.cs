using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using BookStoreApp.Business.Services;

namespace BookStoreApp.UI.Forms
{
    /// <summary>
    /// Form to display sync status and manage synchronization with Supabase.
    /// Shows current sync state, pending items count, and allows manual sync trigger.
    /// </summary>
    public partial class SyncStatusForm : Form
    {
        private readonly SyncService _syncService;
        private System.Windows.Forms.Timer? _autoSyncTimer;
        private const int AutoSyncIntervalMs = 60000; // Auto-sync every 60 seconds

        public SyncStatusForm(SyncService syncService)
        {
            _syncService = syncService ?? throw new ArgumentNullException(nameof(syncService));
            InitializeComponent();
            SetupAutoSync();
        }

        private void InitializeComponent()
        {
            this.Text = "Sync Status";
            this.Width = 400;
            this.Height = 250;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 10);

            // Status Label
            var lblStatus = new Label
            {
                Text = "Sync Status:",
                Location = new Point(20, 20),
                Width = 100,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };

            var statusValue = new Label
            {
                Name = "statusValue",
                Text = "Checking...",
                Location = new Point(130, 20),
                Width = 240,
                AutoSize = false,
                BackColor = Color.LightGreen,
                Padding = new Padding(5)
            };

            // Internet Status Label
            var lblInternet = new Label
            {
                Text = "Internet:",
                Location = new Point(20, 60),
                Width = 100,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };

            var internetValue = new Label
            {
                Name = "internetValue",
                Text = "Checking...",
                Location = new Point(130, 60),
                Width = 240,
                AutoSize = false,
                BackColor = Color.LightGray,
                Padding = new Padding(5)
            };

            // Last Sync Label
            var lblLastSync = new Label
            {
                Text = "Last Sync:",
                Location = new Point(20, 100),
                Width = 100,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };

            var lastSyncValue = new Label
            {
                Name = "lastSyncValue",
                Text = "Never",
                Location = new Point(130, 100),
                Width = 240,
                AutoSize = false,
                Padding = new Padding(5)
            };

            // Sync Button
            var btnSync = new Button
            {
                Text = "Sync Now",
                Location = new Point(20, 150),
                Width = 100,
                Height = 35,
                BackColor = Color.CornflowerBlue,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnSync.Click += BtnSync_Click!;

            // Auto-Sync Checkbox
            var chkAutoSync = new CheckBox
            {
                Text = "Auto-sync every 60 seconds",
                Location = new Point(20, 195),
                Width = 350,
                Checked = true
            };
            chkAutoSync.CheckedChanged += (s, e) =>
            {
                if (_autoSyncTimer != null)
                {
                    if (chkAutoSync.Checked)
                        _autoSyncTimer.Start();
                    else
                        _autoSyncTimer.Stop();
                }
            };

            // Add controls
            this.Controls.Add(lblStatus);
            this.Controls.Add(statusValue);
            this.Controls.Add(lblInternet);
            this.Controls.Add(internetValue);
            this.Controls.Add(lblLastSync);
            this.Controls.Add(lastSyncValue);
            this.Controls.Add(btnSync);
            this.Controls.Add(chkAutoSync);

            // Initial status update
            UpdateStatusDisplay();
        }

        private void SetupAutoSync()
        {
            _autoSyncTimer = new System.Windows.Forms.Timer();
            _autoSyncTimer.Interval = AutoSyncIntervalMs;
            _autoSyncTimer.Tick += async (s, e) =>
            {
                _autoSyncTimer.Stop();
                await PerformSyncAsync();
                _autoSyncTimer.Start();
            };
            _autoSyncTimer.Start();
        }

        private async void BtnSync_Click(object sender, EventArgs e)
        {
            var btnSync = sender as Button;
            if (btnSync != null)
            {
                btnSync.Enabled = false;
                btnSync.Text = "Syncing...";
            }

            try
            {
                await PerformSyncAsync();
            }
            finally
            {
                if (btnSync != null)
                {
                    btnSync.Enabled = true;
                    btnSync.Text = "Sync Now";
                }
            }
        }

        private async Task PerformSyncAsync()
        {
            try
            {
                var result = await _syncService.SyncAsync();
                
                // Update UI with sync result
                var statusLabel = this.Controls["statusValue"] as Label;
                if (statusLabel != null)
                {
                    statusLabel.Text = result.Success ? "Synced ✓" : "Sync Failed ✗";
                    statusLabel.BackColor = result.Success ? Color.LightGreen : Color.LightCoral;
                }

                var lastSyncLabel = this.Controls["lastSyncValue"] as Label;
                if (lastSyncLabel != null)
                {
                    lastSyncLabel.Text = $"{result.SyncTime:g} - {result.Message}";
                }

                MessageBox.Show(result.Message, result.Success ? "Sync Successful" : "Sync Failed");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sync error: {ex.Message}", "Sync Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            UpdateStatusDisplay();
        }

        private void UpdateStatusDisplay()
        {
            var statusLabel = this.Controls["statusValue"] as Label;
            if (statusLabel != null)
            {
                var status = _syncService.GetSyncStatus();
                statusLabel.Text = status.ToString();
                statusLabel.BackColor = status switch
                {
                    ServiceSyncStatus.Synced => Color.LightGreen,
                    ServiceSyncStatus.SyncFailed => Color.LightCoral,
                    ServiceSyncStatus.OfflineMode => Color.LightYellow,
                    ServiceSyncStatus.Syncing => Color.LightBlue,
                    _ => Color.LightGray
                };
            }

            var internetLabel = this.Controls["internetValue"] as Label;
            if (internetLabel != null)
            {
                bool isOnline = _syncService.IsInternetAvailable();
                internetLabel.Text = isOnline ? "Online ✓" : "Offline ✗";
                internetLabel.BackColor = isOnline ? Color.LightGreen : Color.LightCoral;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_autoSyncTimer != null)
            {
                _autoSyncTimer.Stop();
                _autoSyncTimer.Dispose();
            }
            base.OnFormClosing(e);
        }
    }
}
