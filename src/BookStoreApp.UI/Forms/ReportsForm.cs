using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using BookStoreApp.Business.Services;
using BookStoreApp.Models;
using BookStoreApp.Data.Context;

namespace BookStoreApp.UI.Forms
{
    /// <summary>
    /// Reports view form - displays sales summaries, stock reports, profit analysis.
    /// Provides multiple report views with date range filtering and CSV export capability.
    /// </summary>
    public partial class ReportsForm : Form
    {
        private readonly LocalDbContext _dbContext;
        private readonly ReportingService _reportingService;
        private readonly AuthenticationService _authService;
        
        private DateTime _selectedStartDate = DateTime.Today.AddDays(-30);
        private DateTime _selectedEndDate = DateTime.Today;

        public ReportsForm(
            LocalDbContext dbContext,
            ReportingService reportingService,
            AuthenticationService authService)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
            _reportingService = reportingService ?? throw new ArgumentNullException(nameof(reportingService));
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            
            InitializeComponent();
            this.Text = "Reports - BookStore POS";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new System.Drawing.Size(1200, 700);
        }

        // Minimal InitializeComponent for runtime UI construction
        private void InitializeComponent()
        {
            // Intentionally empty: the UI is built in CreateReportsUI
        }

        private void ReportsForm_Load(object sender, EventArgs e)
        {
            CreateReportsUI();
            LoadDailySalesSummary();
        }

        private void CreateReportsUI()
        {
            // Main container
            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };

            // Header with date filters
            var headerPanel = new Panel
            {
                Height = 60,
                Dock = DockStyle.Top,
                Padding = new Padding(5)
            };

            var lblStartDate = new Label
            {
                Text = "Start Date:",
                Location = new System.Drawing.Point(10, 10),
                AutoSize = true
            };

            var dtpStartDate = new DateTimePicker
            {
                Location = new System.Drawing.Point(80, 10),
                Width = 100,
                Value = _selectedStartDate,
                Format = DateTimePickerFormat.Short
            };
            dtpStartDate.ValueChanged += (s, e) =>
            {
                _selectedStartDate = dtpStartDate.Value;
                RefreshCurrentReport();
            };

            var lblEndDate = new Label
            {
                Text = "End Date:",
                Location = new System.Drawing.Point(200, 10),
                AutoSize = true
            };

            var dtpEndDate = new DateTimePicker
            {
                Location = new System.Drawing.Point(270, 10),
                Width = 100,
                Value = _selectedEndDate,
                Format = DateTimePickerFormat.Short
            };
            dtpEndDate.ValueChanged += (s, e) =>
            {
                _selectedEndDate = dtpEndDate.Value;
                RefreshCurrentReport();
            };

            var btnRefresh = new Button
            {
                Text = "Refresh",
                Location = new System.Drawing.Point(390, 10),
                Width = 80
            };
            btnRefresh.Click += (s, e) => RefreshCurrentReport();

            var btnExportCSV = new Button
            {
                Text = "Export CSV",
                Location = new System.Drawing.Point(480, 10),
                Width = 80
            };
            btnExportCSV.Click += (s, e) => ExportCurrentReportCSV();

            headerPanel.Controls.Add(lblStartDate);
            headerPanel.Controls.Add(dtpStartDate);
            headerPanel.Controls.Add(lblEndDate);
            headerPanel.Controls.Add(dtpEndDate);
            headerPanel.Controls.Add(btnRefresh);
            headerPanel.Controls.Add(btnExportCSV);

            // Tab control for different reports
            var tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Location = new System.Drawing.Point(0, 0)
            };

            // Daily Sales Tab
            var tabDailySales = new TabPage("Daily Sales Summary");
            var gridDailySales = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells
            };
            tabDailySales.Controls.Add(gridDailySales);
            tabControl.TabPages.Add(tabDailySales);
            this.Tag = gridDailySales; // Store reference for refresh

            // Stock Report Tab
            var tabStock = new TabPage("Stock Report");
            var gridStock = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells
            };
            tabStock.Controls.Add(gridStock);
            tabControl.TabPages.Add(tabStock);

            // Salesman Report Tab
            var tabSalesman = new TabPage("Salesman Performance");
            var gridSalesman = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells
            };
            tabSalesman.Controls.Add(gridSalesman);
            tabControl.TabPages.Add(tabSalesman);

            // Product Sales Tab
            var tabProductSales = new TabPage("Product Sales Analysis");
            var gridProductSales = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells
            };
            tabProductSales.Controls.Add(gridProductSales);
            tabControl.TabPages.Add(tabProductSales);

            // Profit Analysis Tab
            var tabProfitAnalysis = new TabPage("Profit Analysis");
            var panelProfitAnalysis = new Panel { Dock = DockStyle.Fill };
            var lblProfitAnalysis = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                TextAlign = System.Drawing.ContentAlignment.TopLeft,
                Padding = new Padding(10)
            };
            panelProfitAnalysis.Controls.Add(lblProfitAnalysis);
            tabProfitAnalysis.Controls.Add(panelProfitAnalysis);
            tabControl.TabPages.Add(tabProfitAnalysis);

            // Stock Alerts Tab
            var tabStockAlerts = new TabPage("Low Stock Alerts");
            var gridStockAlerts = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells
            };
            tabStockAlerts.Controls.Add(gridStockAlerts);
            tabControl.TabPages.Add(tabStockAlerts);

            // Store grid references for tab switching
            tabControl.SelectedIndexChanged += (s, e) =>
            {
                try
                {
                    switch (tabControl.SelectedIndex)
                    {
                        case 0: // Daily Sales
                            LoadDailySalesSummary();
                            break;
                        case 1: // Stock
                            LoadStockReport();
                            break;
                        case 2: // Salesman
                            LoadSalesmanReport();
                            break;
                        case 3: // Product Sales
                            LoadProductSalesAnalysis();
                            break;
                        case 4: // Profit Analysis
                            LoadProfitAnalysis(lblProfitAnalysis);
                            break;
                        case 5: // Stock Alerts
                            LoadStockAlerts();
                            break;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading report: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            mainPanel.Controls.Add(tabControl);
            mainPanel.Controls.Add(headerPanel);

            this.Controls.Add(mainPanel);
        }

        private void LoadDailySalesSummary()
        {
            try
            {
                var grid = GetCurrentGrid();
                if (grid == null) return;

                var summary = _reportingService.GetDailySalesSummary(_selectedStartDate, _selectedEndDate);

                grid.DataSource = null;
                grid.Columns.Clear();

                // Create summary as single row
                var summaryTable = new System.Data.DataTable();
                summaryTable.Columns.Add("Metric", typeof(string));
                summaryTable.Columns.Add("Value", typeof(string));

                summaryTable.Rows.Add("Date Range", $"{summary.StartDate:yyyy-MM-dd} to {summary.EndDate:yyyy-MM-dd}");
                summaryTable.Rows.Add("Total Orders", summary.TotalOrders.ToString("N0"));
                summaryTable.Rows.Add("Total Revenue", summary.TotalRevenue.ToString("C2"));
                summaryTable.Rows.Add("Total Profit", summary.TotalProfit.ToString("C2"));
                summaryTable.Rows.Add("Profit Margin %", summary.AverageProfitPercentage.ToString("N2") + "%");
                summaryTable.Rows.Add("Average Order Value", summary.AverageOrderValue.ToString("C2"));
                summaryTable.Rows.Add("Total Items Sold", summary.TotalItemsSold.ToString("N0"));
                summaryTable.Rows.Add("Loss Sales Count", summary.TotalLossSales.ToString("N0"));
                summaryTable.Rows.Add("Below Target Sales", summary.TotalBelowTargetSales.ToString("N0"));
                summaryTable.Rows.Add("Average Discount %", summary.AverageDiscountPercent.ToString("N2") + "%");

                grid.DataSource = summaryTable;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading daily sales: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadStockReport()
        {
            try
            {
                var grid = GetCurrentGrid();
                if (grid == null) return;

                var stocks = _reportingService.GetStockReport();

                grid.DataSource = null;
                grid.Columns.Clear();

                var dataTable = new System.Data.DataTable();
                dataTable.Columns.Add("ISBN", typeof(string));
                dataTable.Columns.Add("Title", typeof(string));
                dataTable.Columns.Add("Author", typeof(string));
                dataTable.Columns.Add("Current Stock", typeof(int));
                dataTable.Columns.Add("Reorder Point", typeof(int));
                dataTable.Columns.Add("Status", typeof(string));
                dataTable.Columns.Add("MRP", typeof(string));
                dataTable.Columns.Add("Cost", typeof(string));
                dataTable.Columns.Add("Stock Value", typeof(string));

                foreach (var stock in stocks)
                {
                    dataTable.Rows.Add(
                        stock.ISBN,
                        stock.Title,
                        stock.Author,
                        stock.CurrentStock,
                        stock.ReorderPoint,
                        stock.IsLowStock ? "LOW" : "OK",
                        stock.MRP.ToString("C2"),
                        stock.PublisherCost.ToString("C2"),
                        stock.StockValue.ToString("C2"));
                }

                grid.DataSource = dataTable;

                // Color code low stock rows
                foreach (DataGridViewRow row in grid.Rows)
                {
                    if (row.Cells[5].Value?.ToString() == "LOW")
                    {
                        row.DefaultCellStyle.BackColor = System.Drawing.Color.LightYellow;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading stock report: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadSalesmanReport()
        {
            try
            {
                var grid = GetCurrentGrid();
                if (grid == null) return;

                var salesmen = _reportingService.GetSalesmanReport(_selectedStartDate, _selectedEndDate);

                grid.DataSource = null;
                grid.Columns.Clear();

                var dataTable = new System.Data.DataTable();
                dataTable.Columns.Add("Salesman", typeof(string));
                dataTable.Columns.Add("Orders", typeof(int));
                dataTable.Columns.Add("Total Revenue", typeof(string));
                dataTable.Columns.Add("Total Profit", typeof(string));
                dataTable.Columns.Add("Avg Order Value", typeof(string));
                dataTable.Columns.Add("Profit %", typeof(string));
                dataTable.Columns.Add("Loss Sales", typeof(int));
                dataTable.Columns.Add("Below Target", typeof(int));

                foreach (var report in salesmen)
                {
                    dataTable.Rows.Add(
                        report.Username,
                        report.TotalOrders,
                        report.TotalRevenue.ToString("C2"),
                        report.TotalProfit.ToString("C2"),
                        report.AverageOrderValue.ToString("C2"),
                        report.AverageProfitPercentage.ToString("N2") + "%",
                        report.LossSalesCount,
                        report.BelowTargetSalesCount);
                }

                grid.DataSource = dataTable;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading salesman report: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadProductSalesAnalysis()
        {
            try
            {
                var grid = GetCurrentGrid();
                if (grid == null) return;

                var products = _reportingService.GetProductSalesAnalysis(_selectedStartDate, _selectedEndDate);

                grid.DataSource = null;
                grid.Columns.Clear();

                var dataTable = new System.Data.DataTable();
                dataTable.Columns.Add("Title", typeof(string));
                dataTable.Columns.Add("Author", typeof(string));
                dataTable.Columns.Add("Units Sold", typeof(int));
                dataTable.Columns.Add("Revenue", typeof(string));
                dataTable.Columns.Add("Profit", typeof(string));
                dataTable.Columns.Add("Profit %", typeof(string));
                dataTable.Columns.Add("Orders", typeof(int));
                dataTable.Columns.Add("Avg Discount %", typeof(string));

                foreach (var analysis in products)
                {
                    dataTable.Rows.Add(
                        analysis.Title,
                        analysis.Author,
                        analysis.UnitsSold,
                        analysis.TotalRevenue.ToString("C2"),
                        analysis.TotalProfit.ToString("C2"),
                        analysis.ProfitMarginPercent.ToString("N2") + "%",
                        analysis.OrdersContaining,
                        analysis.AverageDiscountPercent.ToString("N2") + "%");
                }

                grid.DataSource = dataTable;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading product sales: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadProfitAnalysis(Label lblAnalysis)
        {
            try
            {
                var analysis = _reportingService.GetProfitAnalysis(_selectedStartDate, _selectedEndDate);
                var discountAnalysis = _reportingService.GetDiscountAnalysis(_selectedStartDate, _selectedEndDate);

                var sb = new StringBuilder();
                sb.AppendLine("=== PROFIT ANALYSIS ===\n");
                sb.AppendLine($"Date Range: {analysis.StartDate:yyyy-MM-dd} to {analysis.EndDate:yyyy-MM-dd}\n");
                sb.AppendLine($"Total Revenue: {analysis.TotalRevenue:C2}");
                sb.AppendLine($"Total Actual Profit: {analysis.TotalActualProfit:C2}");
                sb.AppendLine($"Total Target Profit: {analysis.TotalTargetProfit:C2}");
                sb.AppendLine($"Actual Profit Margin: {analysis.ActualProfitMargin:N2}%");
                sb.AppendLine($"Target Profit Margin: {analysis.TargetProfitMargin:N2}%");
                sb.AppendLine($"\nItem Breakdown:");
                sb.AppendLine($"  - On Target: {analysis.OnTargetItems}");
                sb.AppendLine($"  - Below Target: {analysis.BelowTargetItems}");
                sb.AppendLine($"  - Loss Sales: {analysis.LossSalesItems}");
                sb.AppendLine($"\n=== DISCOUNT ANALYSIS ===\n");
                sb.AppendLine($"Items with Discount: {discountAnalysis.TotalItemsWithDiscount}");
                sb.AppendLine($"Items without Discount: {discountAnalysis.TotalItemsNoDiscount}");
                sb.AppendLine($"Average Discount %: {discountAnalysis.AverageDiscountPercent:N2}%");
                sb.AppendLine($"Maximum Discount Given: {discountAnalysis.MaxDiscountGiven:N2}%");
                sb.AppendLine($"Revenue Impact from Discounts: {discountAnalysis.TotalRevenueImpact:C2}");

                lblAnalysis.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading profit analysis: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadStockAlerts()
        {
            try
            {
                var grid = GetCurrentGrid();
                if (grid == null) return;

                var alerts = _reportingService.GetLowStockAlerts();

                grid.DataSource = null;
                grid.Columns.Clear();

                var dataTable = new System.Data.DataTable();
                dataTable.Columns.Add("ISBN", typeof(string));
                dataTable.Columns.Add("Title", typeof(string));
                dataTable.Columns.Add("Current Stock", typeof(int));
                dataTable.Columns.Add("Reorder Point", typeof(int));
                dataTable.Columns.Add("Units Needed", typeof(int));
                dataTable.Columns.Add("Est. Reorder Cost", typeof(string));

                foreach (var alert in alerts)
                {
                    dataTable.Rows.Add(
                        alert.ISBN,
                        alert.Title,
                        alert.CurrentStock,
                        alert.ReorderPoint,
                        alert.UnitsNeeded,
                        alert.EstimatedReorderCost.ToString("C2"));
                }

                grid.DataSource = dataTable;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading stock alerts: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DataGridView GetCurrentGrid()
        {
            var tabControl = this.Controls.OfType<Panel>().FirstOrDefault()?.Controls.OfType<TabControl>().FirstOrDefault();
            if (tabControl == null) return null;

            var currentTab = tabControl.SelectedTab;
            return currentTab?.Controls.OfType<DataGridView>().FirstOrDefault();
        }

        private void RefreshCurrentReport()
        {
            var tabControl = this.Controls.OfType<Panel>().FirstOrDefault()?.Controls.OfType<TabControl>().FirstOrDefault();
            if (tabControl == null) return;

            try
            {
                switch (tabControl.SelectedIndex)
                {
                    case 0:
                        LoadDailySalesSummary();
                        break;
                    case 1:
                        LoadStockReport();
                        break;
                    case 2:
                        LoadSalesmanReport();
                        break;
                    case 3:
                        LoadProductSalesAnalysis();
                        break;
                    case 5:
                        LoadStockAlerts();
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error refreshing report: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportCurrentReportCSV()
        {
            try
            {
                var grid = GetCurrentGrid();
                if (grid == null || grid.Rows.Count == 0)
                {
                    MessageBox.Show("No data to export", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var saveDialog = new SaveFileDialog
                {
                    Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                    FileName = $"Report_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                    DefaultExt = "csv"
                };

                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    var csv = new StringBuilder();

                    // Header
                    var headers = grid.Columns.Cast<DataGridViewColumn>().Select(c => c.HeaderText);
                    csv.AppendLine(string.Join(",", headers));

                    // Data rows
                    foreach (DataGridViewRow row in grid.Rows)
                    {
                        var values = row.Cells.Cast<DataGridViewCell>().Select(c => c.Value?.ToString() ?? "");
                        csv.AppendLine(string.Join(",", values.Select(v => $"\"{v}\"")));
                    }

                    File.WriteAllText(saveDialog.FileName, csv.ToString());
                    MessageBox.Show($"Report exported to {saveDialog.FileName}", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting report: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
