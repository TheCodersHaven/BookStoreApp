using BookStoreApp.Models;
using BookStoreApp.Business.Services;
using BookStoreApp.Data.Context;
using BookStoreApp.Data.Repositories;
using System.Drawing;

namespace BookStoreApp.UI.Forms;

public partial class OrderEntryForm : Form
{
    private readonly LocalDbContext _dbContext;
    private readonly ProductRepository _productRepository;
    private readonly OrderRepository _orderRepository;
    private readonly ProfitCalculationService _profitService;
    private readonly OrderService _orderService;
    private readonly AuthenticationService _authService;

    private List<OrderItemToAdd> _currentItems = new();
    private decimal _globalProfitTarget = 10m;

    public OrderEntryForm(
        LocalDbContext dbContext,
        ProductRepository productRepository,
        OrderRepository orderRepository,
        ProfitCalculationService profitService,
        OrderService orderService,
        AuthenticationService authService)
    {
        InitializeComponent();
        
        _dbContext = dbContext;
        _productRepository = productRepository;
        _orderRepository = orderRepository;
        _profitService = profitService;
        _orderService = orderService;
        _authService = authService;
    }

    private void OrderEntryForm_Load(object sender, EventArgs e)
    {
        this.Text = "Order Entry - BookStore POS";
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.Sizable;
        this.Size = new Size(1200, 800);

        CreateOrderEntryUI();
        LoadSampleData();
    }

    private void CreateOrderEntryUI()
    {
        // Main panel
        var mainPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.White
        };
        this.Controls.Add(mainPanel);

        int y = 10;
        const int x = 10;
        const int spacing = 5;

        // ===== HEADER SECTION =====
        var lblTitle = new Label
        {
            Text = "📦 Create New Order",
            Location = new Point(x, y),
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            AutoSize = true
        };
        mainPanel.Controls.Add(lblTitle);
        y += 40;

        // Customer Info Section
        var groupCustomer = new GroupBox
        {
            Text = "Customer Information",
            Location = new Point(x, y),
            Size = new Size(500, 100),
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        mainPanel.Controls.Add(groupCustomer);

        int gy = 20;
        var lblName = new Label { Text = "Name:", Location = new Point(10, gy), AutoSize = true };
        var txtName = new TextBox { Name = "txtCustomerName", Location = new Point(100, gy), Width = 150 };
        groupCustomer.Controls.Add(lblName);
        groupCustomer.Controls.Add(txtName);

        gy += 30;
        var lblPhone = new Label { Text = "Phone:", Location = new Point(10, gy), AutoSize = true };
        var txtPhone = new TextBox { Name = "txtPhone", Location = new Point(100, gy), Width = 150 };
        groupCustomer.Controls.Add(lblPhone);
        groupCustomer.Controls.Add(txtPhone);

        var lblRole = new Label
        {
            Text = $"Role: {_authService.CurrentRole}",
            Location = new Point(270, 25),
            AutoSize = true,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            ForeColor = Color.Blue
        };
        groupCustomer.Controls.Add(lblRole);

        y += 120;

        // ===== PRODUCT SEARCH SECTION =====
        var groupSearch = new GroupBox
        {
            Text = "Find & Add Book",
            Location = new Point(x, y),
            Size = new Size(1000, 80),
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        mainPanel.Controls.Add(groupSearch);

        var lblISBN = new Label { Text = "ISBN:", Location = new Point(10, 25), AutoSize = true };
        var txtISBN = new TextBox 
        { 
            Name = "txtISBN",
            Location = new Point(70, 25), 
            Width = 200,
            PlaceholderText = "Enter ISBN or scan barcode"
        };
        groupSearch.Controls.Add(lblISBN);
        groupSearch.Controls.Add(txtISBN);

        var btnSearch = new Button
        {
            Text = "Search",
            Location = new Point(280, 25),
            Width = 80,
            Height = 25
        };
        btnSearch.Click += (s, e) => SearchProduct(txtISBN.Text);
        groupSearch.Controls.Add(btnSearch);

        // Product details display
        var lblProductInfo = new Label
        {
            Name = "lblProductInfo",
            Text = "No product selected",
            Location = new Point(10, 55),
            Width = 980,
            Height = 20,
            AutoSize = false,
            ForeColor = Color.DarkGreen,
            Font = new Font("Segoe UI", 9)
        };
        groupSearch.Controls.Add(lblProductInfo);

        y += 100;

        // ===== QUANTITY & DISCOUNT SECTION =====
        var groupQtyDisc = new GroupBox
        {
            Text = "Quantity & Discount",
            Location = new Point(x, y),
            Size = new Size(1000, 120),
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        mainPanel.Controls.Add(groupQtyDisc);

        // Quantity
        var lblQty = new Label { Text = "Quantity:", Location = new Point(10, 25), AutoSize = true };
        var txtQty = new TextBox
        {
            Name = "txtQty",
            Location = new Point(100, 25),
            Width = 60,
            Text = "1"
        };
        groupQtyDisc.Controls.Add(lblQty);
        groupQtyDisc.Controls.Add(txtQty);

        // Discount %
        var lblDiscount = new Label { Text = "Discount %:", Location = new Point(200, 25), AutoSize = true };
        var txtDiscount = new TextBox
        {
            Name = "txtDiscount",
            Location = new Point(310, 25),
            Width = 60,
            Text = "0"
        };
        groupQtyDisc.Controls.Add(lblDiscount);
        groupQtyDisc.Controls.Add(txtDiscount);

        // Real-time calculation on discount change
        txtDiscount.TextChanged += (s, e) => UpdateProfitCalculation();
        txtQty.TextChanged += (s, e) => UpdateProfitCalculation();

        // Profit display
        var lblProfitCalc = new Label
        {
            Name = "lblProfitCalc",
            Text = "Selling Price: ₹0 | Profit: ₹0 (0%)",
            Location = new Point(10, 55),
            Width = 500,
            Height = 20,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            ForeColor = Color.DarkGreen
        };
        groupQtyDisc.Controls.Add(lblProfitCalc);

        var lblWarning = new Label
        {
            Name = "lblWarning",
            Text = "",
            Location = new Point(10, 80),
            Width = 980,
            Height = 30,
            AutoSize = false,
            ForeColor = Color.Red,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Visible = false
        };
        groupQtyDisc.Controls.Add(lblWarning);

        var btnAddItem = new Button
        {
            Text = "➕ Add to Order",
            Location = new Point(550, 25),
            Width = 120,
            Height = 30,
            BackColor = Color.LimeGreen,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        btnAddItem.Click += BtnAddItem_Click;
        groupQtyDisc.Controls.Add(btnAddItem);

        y += 140;

        // ===== ORDER ITEMS SECTION =====
        var groupItems = new GroupBox
        {
            Text = "Order Items",
            Location = new Point(x, y),
            Size = new Size(1000, 250),
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        mainPanel.Controls.Add(groupItems);

        // DataGridView for line items
        var gridItems = new DataGridView
        {
            Name = "gridItems",
            Location = new Point(10, 25),
            Size = new Size(980, 180),
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
            BackgroundColor = Color.White
        };

        gridItems.Columns.Add("ProductId", "ID");
        gridItems.Columns.Add("Title", "Book Title");
        gridItems.Columns.Add("Qty", "Qty");
        gridItems.Columns.Add("MRP", "MRP");
        gridItems.Columns.Add("Discount%", "Discount %");
        gridItems.Columns.Add("SellingPrice", "Selling Price");
        gridItems.Columns.Add("LineTotal", "Line Total");
        gridItems.Columns.Add("Profit", "Profit");
        gridItems.Columns.Add("IsLoss", "Loss?");

        gridItems.RowPrePaint += (s, e) =>
        {
            if (gridItems.Rows[e.RowIndex].Cells["IsLoss"].Value?.ToString() == "Yes")
            {
                gridItems.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(255, 200, 200); // Red tint
                e.PaintParts &= ~DataGridViewPaintParts.Focus;
            }
        };

        gridItems.UserDeletingRow += (s, e) =>
        {
            if (int.TryParse(gridItems.Rows[e.Row.Index].Cells[0].Value?.ToString(), out int idx))
            {
                _currentItems.RemoveAt(idx);
            }
        };

        groupItems.Controls.Add(gridItems);

        // Order totals
        var lblOrderTotal = new Label
        {
            Name = "lblOrderTotal",
            Text = "Order Total: ₹0.00 | Profit: ₹0.00",
            Location = new Point(10, 215),
            Width = 500,
            Height = 25,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            ForeColor = Color.DarkBlue
        };
        groupItems.Controls.Add(lblOrderTotal);

        y += 270;

        // ===== ORDER ACTIONS SECTION =====
        var groupActions = new GroupBox
        {
            Text = "Complete Order",
            Location = new Point(x, y),
            Size = new Size(1000, 80),
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        mainPanel.Controls.Add(groupActions);

        var btnCreateOrder = new Button
        {
            Text = "✅ CREATE ORDER",
            Location = new Point(10, 25),
            Size = new Size(150, 40),
            BackColor = Color.Green,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11, FontStyle.Bold)
        };
        btnCreateOrder.Click += BtnCreateOrder_Click;
        groupActions.Controls.Add(btnCreateOrder);

        var btnClear = new Button
        {
            Text = "🔄 Clear All",
            Location = new Point(170, 25),
            Size = new Size(100, 40),
            BackColor = Color.Orange,
            ForeColor = Color.White
        };
        btnClear.Click += (s, e) =>
        {
            _currentItems.Clear();
            RefreshItemsGrid();
            UpdateOrderTotals();
            (groupSearch.Controls["txtISBN"] as TextBox)!.Clear();
            (groupQtyDisc.Controls["txtQty"] as TextBox)!.Text = "1";
            (groupQtyDisc.Controls["txtDiscount"] as TextBox)!.Text = "0";
        };
        groupActions.Controls.Add(btnClear);

        var btnExit = new Button
        {
            Text = "❌ Exit",
            Location = new Point(880, 25),
            Size = new Size(100, 40),
            BackColor = Color.Red,
            ForeColor = Color.White
        };
        btnExit.Click += (s, e) => this.Close();
        groupActions.Controls.Add(btnExit);
    }

    private void LoadSampleData()
    {
        // Add sample books for testing
        var sampleBooks = new List<Product>
        {
            new Product
            {
                ISBN = "978-8173715679",
                Title = "Clean Code: A Handbook of Agile Software Craftsmanship",
                Author = "Robert C. Martin",
                Publisher = "Prentice Hall",
                MRP = 1200m,
                PublisherCost = 900m,
                DefaultDiscountPercent = 10m,
                StockLevel = 50,
                ReorderPoint = 10
            },
            new Product
            {
                ISBN = "978-0201633610",
                Title = "Design Patterns: Elements of Reusable Object-Oriented Software",
                Author = "Gang of Four",
                Publisher = "Addison-Wesley",
                MRP = 1500m,
                PublisherCost = 1050m,
                DefaultDiscountPercent = 5m,
                StockLevel = 30,
                ReorderPoint = 5
            },
            new Product
            {
                ISBN = "978-0596007126",
                Title = "Head First Design Patterns",
                Author = "Freeman & Freeman",
                Publisher = "O'Reilly",
                MRP = 800m,
                PublisherCost = 560m,
                DefaultDiscountPercent = 8m,
                StockLevel = 75,
                ReorderPoint = 15
            },
            new Product
            {
                ISBN = "978-1491954249",
                Title = "Refactoring: Improving the Design of Existing Code",
                Author = "Martin Fowler",
                Publisher = "Addison-Wesley",
                MRP = 1100m,
                PublisherCost = 825m,
                DefaultDiscountPercent = 7m,
                StockLevel = 25,
                ReorderPoint = 8
            }
        };

        // Add sample books to database if they don't exist
        foreach (var book in sampleBooks)
        {
            if (_productRepository.GetByISBN(book.ISBN) == null)
            {
                _productRepository.Create(book);
            }
        }
    }

    private void SearchProduct(string isbn)
    {
        if (string.IsNullOrWhiteSpace(isbn))
        {
            MessageBox.Show("Please enter ISBN", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var product = _productRepository.GetByISBN(isbn.Trim());
        if (product == null)
        {
            MessageBox.Show($"Product not found for ISBN: {isbn}", "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (product.StockLevel <= 0)
        {
            MessageBox.Show("Product out of stock", "No Stock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Store selected product in Tag for later use
        this.Tag = product;

        var info = $"✓ {product.Title} | MRP: ₹{product.MRP:F2} | Stock: {product.StockLevel}";
        (this.Controls.Find("groupSearch", true)[0] as GroupBox)?.Controls["lblProductInfo"].Text = info;

        (this.Controls.Find("groupQtyDisc", true)[0] as GroupBox)?.Controls["txtQty"].Focus();
    }

    private void UpdateProfitCalculation()
    {
        var product = this.Tag as Product;
        if (product == null) return;

        if (!int.TryParse((this.Controls.Find("txtQty", true)[0] as TextBox)?.Text, out int qty) || qty <= 0) return;
        if (!decimal.TryParse((this.Controls.Find("txtDiscount", true)[0] as TextBox)?.Text, out decimal discount) || discount < 0) return;

        var profitCalc = _profitService.CalculateProfit(product.MRP, product.PublisherCost, discount, qty);
        var discountValidation = _profitService.ValidateDiscount(
            product.MRP,
            product.PublisherCost,
            discount,
            _authService.CurrentRole,
            product.ProfitTarget);

        var groupQtyDisc = this.Controls.Find("groupQtyDisc", true)[0] as GroupBox;
        var lblProfitCalc = groupQtyDisc?.Controls["lblProfitCalc"] as Label;
        var lblWarning = groupQtyDisc?.Controls["lblWarning"] as Label;

        // Update profit display
        if (lblProfitCalc != null)
        {
            lblProfitCalc.Text = $"Selling Price: ₹{profitCalc.SellingPrice:F2} | Profit: ₹{profitCalc.TotalProfit:F2} ({profitCalc.ProfitPercentage:F2}%)";
            lblProfitCalc.ForeColor = profitCalc.IsLossSale ? Color.Red : Color.DarkGreen;
        }

        // Show warnings
        if (lblWarning != null)
        {
            lblWarning.Text = "";
            lblWarning.Visible = false;

            if (profitCalc.IsLossSale)
            {
                lblWarning.Text = "⚠️ WARNING: LOSS SALE! Selling below cost price!";
                lblWarning.ForeColor = Color.Red;
                lblWarning.Visible = true;
                groupQtyDisc.BackColor = Color.FromArgb(255, 240, 240);
            }
            else if (discountValidation.IsBelowTargetProfit)
            {
                lblWarning.Text = $"⚠️ Below profit target ({profitCalc.ProfitPercentage:F2}% actual vs {_globalProfitTarget}% target)";
                lblWarning.ForeColor = Color.Orange;
                lblWarning.Visible = true;
                groupQtyDisc.BackColor = Color.FromArgb(255, 250, 200);
            }
            else
            {
                groupQtyDisc.BackColor = Color.White;
            }
        }
    }

    private void BtnAddItem_Click(object? sender, EventArgs e)
    {
        var product = this.Tag as Product;
        if (product == null)
        {
            MessageBox.Show("Please search and select a product first", "No Product", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var groupQtyDisc = this.Controls.Find("groupQtyDisc", true)[0] as GroupBox;
        if (!int.TryParse((groupQtyDisc?.Controls["txtQty"] as TextBox)?.Text, out int qty) || qty <= 0)
        {
            MessageBox.Show("Please enter valid quantity", "Invalid Quantity", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!decimal.TryParse((groupQtyDisc?.Controls["txtDiscount"] as TextBox)?.Text, out decimal discount) || discount < 0)
        {
            MessageBox.Show("Please enter valid discount", "Invalid Discount", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Validate discount based on role
        var discountValidation = _profitService.ValidateDiscount(
            product.MRP,
            product.PublisherCost,
            discount,
            _authService.CurrentRole,
            product.ProfitTarget);

        if (!discountValidation.IsAllowed)
        {
            MessageBox.Show(discountValidation.DenialReason ?? "Discount not allowed", "Not Allowed", MessageBoxButtons.OK, MessageBoxIcon.Stop);
            return;
        }

        // Add to current items
        var item = new OrderItemToAdd
        {
            ProductId = product.Id,
            Title = product.Title,
            MRP = product.MRP,
            Quantity = qty,
            DiscountPercent = discount
        };

        _currentItems.Add(item);
        RefreshItemsGrid();
        UpdateOrderTotals();

        // Clear form for next item
        (this.Controls.Find("groupSearch", true)[0] as GroupBox)?.Controls["txtISBN"].Text = "";
        (groupQtyDisc?.Controls["txtQty"] as TextBox)!.Text = "1";
        (groupQtyDisc?.Controls["txtDiscount"] as TextBox)!.Text = "0";
        this.Tag = null;

        MessageBox.Show($"✅ {product.Title} added to order", "Added", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void RefreshItemsGrid()
    {
        var grid = this.Controls.Find("gridItems", true)[0] as DataGridView;
        if (grid == null) return;

        grid.Rows.Clear();

        foreach (var item in _currentItems)
        {
            var product = _productRepository.GetById(item.ProductId);
            if (product == null) continue;

            var profitCalc = _profitService.CalculateProfit(item.MRP, product.PublisherCost, item.DiscountPercent, item.Quantity);

            grid.Rows.Add(
                product.Id,
                item.Title,
                item.Quantity,
                $"₹{item.MRP:F2}",
                $"{item.DiscountPercent:F2}%",
                $"₹{profitCalc.SellingPrice:F2}",
                $"₹{profitCalc.TotalSaleValue:F2}",
                $"₹{profitCalc.TotalProfit:F2}",
                profitCalc.IsLossSale ? "Yes" : "No"
            );
        }
    }

    private void UpdateOrderTotals()
    {
        decimal totalAmount = 0;
        decimal totalProfit = 0;

        foreach (var item in _currentItems)
        {
            var product = _productRepository.GetById(item.ProductId);
            if (product == null) continue;

            var profitCalc = _profitService.CalculateProfit(item.MRP, product.PublisherCost, item.DiscountPercent, item.Quantity);
            totalAmount += profitCalc.TotalSaleValue;
            totalProfit += profitCalc.TotalProfit;
        }

        var groupItems = this.Controls.Find("groupItems", true)[0] as GroupBox;
        var lblTotal = groupItems?.Controls["lblOrderTotal"] as Label;
        if (lblTotal != null)
        {
            lblTotal.Text = $"Order Total: ₹{totalAmount:F2} | Profit: ₹{totalProfit:F2}";
            lblTotal.ForeColor = totalProfit < 0 ? Color.Red : Color.DarkBlue;
        }
    }

    private void BtnCreateOrder_Click(object? sender, EventArgs e)
    {
        if (_currentItems.Count == 0)
        {
            MessageBox.Show("Please add at least one item to the order", "No Items", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var groupCustomer = this.Controls.Find("groupCustomer", true)[0] as GroupBox;
        var customerName = (groupCustomer?.Controls["txtCustomerName"] as TextBox)?.Text ?? "Walk-in Customer";
        var customerPhone = (groupCustomer?.Controls["txtPhone"] as TextBox)?.Text ?? "";

        // Create order through service
        var orderItems = _currentItems.Select(i => new OrderItemToCreate
        {
            ProductId = i.ProductId,
            Quantity = i.Quantity,
            DiscountPercent = i.DiscountPercent
        }).ToList();

        var result = _orderService.CreateOrder(customerName, customerPhone, orderItems);

        if (result.Success)
        {
            var message = $"✅ Order created successfully!\n\nOrder #: {result.OrderNumber}\n\nProfit: ₹{result.OrderId}";
            if (result.Warnings.Count > 0)
            {
                message += "\n\n⚠️ Warnings:\n" + string.Join("\n", result.Warnings);
            }

            MessageBox.Show(message, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

            // Clear form
            _currentItems.Clear();
            RefreshItemsGrid();
            UpdateOrderTotals();
            (groupCustomer?.Controls["txtCustomerName"] as TextBox)!.Clear();
            (groupCustomer?.Controls["txtPhone"] as TextBox)!.Clear();
        }
        else
        {
            MessageBox.Show($"❌ Error creating order:\n\n{result.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private class OrderItemToAdd
    {
        public int ProductId { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal MRP { get; set; }
        public int Quantity { get; set; }
        public decimal DiscountPercent { get; set; }
    }
}
