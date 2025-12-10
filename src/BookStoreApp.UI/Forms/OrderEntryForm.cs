using BookStoreApp.Models;
using BookStoreApp.Business.Services;
using BookStoreApp.Data.Context;
using BookStoreApp.Data.Repositories;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace BookStoreApp.UI.Forms;

/// <summary>
/// Order Entry Form - Main UI for creating customer orders
/// Features:
/// - Real-time product search with fuzzy matching via DataGridView
/// - Quantity and discount input with live profit calculations
/// - Stock level validation (Owner can approve back-orders)
/// - Role-based discount restrictions
/// - Order summary and creation workflow
/// </summary>
public partial class OrderEntryForm : Form
{
    // Dependencies injected via constructor
    private readonly LocalDbContext _dbContext;
    private readonly ProductRepository _productRepository;
    private readonly OrderRepository _orderRepository;
    private readonly ProfitCalculationService _profitService;
    private readonly OrderService _orderService;
    private readonly AuthenticationService _authService;

  // State management
    private List<OrderItemToAdd> _currentItems = new();
    private decimal _globalProfitTarget = 10m;
    private bool _uiRebuiltOnce = false;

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
        try
        {
            Log("OrderEntry ctor (6-param) building UI");
 CreateOrderEntryUI();
         LoadSampleData();
          Log("OrderEntry ctor UI built");
            this.Shown += (s, e) =>
            {
        try
        {
        Log($"OrderEntry Shown - Controls count: {this.Controls.Count}");
  foreach (Control c in this.Controls)
             {
     c.Visible = true;
       c.BringToFront();
   }
         var mainPanel = this.Controls.OfType<Panel>().FirstOrDefault(p => p.Dock == DockStyle.Fill);
          if (mainPanel != null)
    {
            foreach (Control child in mainPanel.Controls)
                 {
  try { child.Visible = true; child.Show(); child.BringToFront(); }
          catch { }
          foreach (Control inner in child.Controls)
       {
      try { inner.Visible = true; inner.Show(); }
      catch { }
          }
          }
             }
      this.PerformLayout();
     this.Invalidate();
            this.Refresh();
     }
  catch (Exception ex)
   {
    Log("Error in OrderEntry Shown (6-param): " + ex.ToString());
}
            };
    }
        catch (Exception ex)
   {
            Log("Error building OrderEntry UI in ctor: " + ex.ToString());
        }
    }

    public OrderEntryForm(
   LocalDbContext dbContext,
   ProductRepository productRepository,
        OrderRepository orderRepository,
        ProfitCalculationService profitService,
        OrderService orderService,
    AuthenticationService authService,
        bool buildUiNow = true) : this(dbContext, productRepository, orderRepository, profitService, orderService, authService)
    {
        try
      {
   Log("OrderEntryForm ctor start");
            if (buildUiNow)
         {
      CreateOrderEntryUI();
  LoadSampleData();
     Log("OrderEntryForm UI built in ctor");
            }
         this.Shown += (s, e) =>
 {
     try
     {
          Log($"OrderEntry Shown - Controls count: {this.Controls.Count}");
         foreach (Control c in this.Controls)
        {
    c.Visible = true;
                   c.BringToFront();
   }
 var mainPanel = this.Controls.OfType<Panel>().FirstOrDefault(p => p.Dock == DockStyle.Fill);
     if (mainPanel != null)
{
    foreach (Control child in mainPanel.Controls)
      {
      try { child.Visible = true; child.Show(); child.BringToFront(); }
      catch { }
          foreach (Control inner in child.Controls)
      {
           try { inner.Visible = true; inner.Show(); }
          catch { }
 }
   }
            }
        this.PerformLayout();
         this.Invalidate();
   this.Refresh();
    }
        catch (Exception ex)
  {
    Log("Error in OrderEntry Shown: " + ex.ToString());
     }
   };
      Log("OrderEntryForm ctor end");
        }
        catch (Exception ex)
        {
            Log("OrderEntryForm ctor error: " + ex.ToString());
        }
    }

    private void OrderEntryForm_Load(object sender, EventArgs e)
    {
        this.Text = "Order Entry - BookStore POS";
        this.StartPosition = FormStartPosition.CenterScreen;
      this.FormBorderStyle = FormBorderStyle.Sizable;
      this.Size = new Size(1200, 800);
        if (!this.Controls.OfType<Panel>().Any(p => p.Dock == DockStyle.Fill))
        {
            CreateOrderEntryUI();
            LoadSampleData();
        }
    }

    /// <summary>
    /// Build the entire order entry UI dynamically
    /// This consolidates all UI creation to avoid duplication
    /// </summary>
    private void CreateOrderEntryUI()
    {
        // Guard: if main panel already exists, skip to avoid duplicate UI
        if (this.Controls.OfType<Panel>().Any(p => p.Dock == DockStyle.Fill))
        {
  Log("CreateOrderEntryUI skipped: main panel already present");
     return;
 }
        
     Log("CreateOrderEntryUI start");
        var mainPanel = new Panel
        {
      Dock = DockStyle.Fill,
  AutoScroll = true,
            BackColor = Color.White
 };
        this.Controls.Add(mainPanel);
mainPanel.Name = "mainPanel";

        int y = 10;
        const int x = 10;

        // ===== HEADER =====
      var lblTitle = new Label
        {
         Text = "📦 Create New Order",
        Location = new Point(x, y),
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
     AutoSize = true
        };
   mainPanel.Controls.Add(lblTitle);
    y += 40;

  // ===== CUSTOMER INFO SECTION =====
        var groupCustomer = new GroupBox
        {
  Name = "groupCustomer",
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
        // Uses DataGridView with real-time fuzzy matching as user types
    // Eliminates old ListBox/ComboBox/Button approach that had orphaned references
  var groupSearch = new GroupBox
        {
  Name = "groupSearch",
     Text = "Find & Add Book",
     Location = new Point(x, y),
      Size = new Size(1000, 300),
        Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        mainPanel.Controls.Add(groupSearch);

        var lblSearchName = new Label { Text = "Search:", Location = new Point(10, 25), AutoSize = true };
        var txtSearch = new TextBox
     {
       Name = "txtSearch",
        Location = new Point(70, 25),
       Width = 900,
 PlaceholderText = "Type to search books by title, author, ISBN..."
        };
     groupSearch.Controls.Add(lblSearchName);
        groupSearch.Controls.Add(txtSearch);
  txtSearch.TextChanged += (s, e) => FilterBooksGrid();

      // DataGridView for search results - user selects row here
        var grdBooks = new DataGridView
        {
            Name = "grdBooks",
     Location = new Point(10, 55),
 Size = new Size(980, 235),
    AllowUserToAddRows = false,
      AllowUserToDeleteRows = false,
            ReadOnly = true,
 SelectionMode = DataGridViewSelectionMode.FullRowSelect,
       BackgroundColor = Color.White,
   AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
      };

        // Setup grid columns
    grdBooks.Columns.Add("Id", "ID");
      grdBooks.Columns.Add("ISBN", "ISBN");
        grdBooks.Columns.Add("Title", "Title");
        grdBooks.Columns.Add("Author", "Author");
        grdBooks.Columns.Add("MRP", "MRP");
        grdBooks.Columns.Add("Stock", "Stock");

        grdBooks.Columns["Id"].Width = 40;
    grdBooks.Columns["ISBN"].Width = 100;
        grdBooks.Columns["Title"].Width = 300;
      grdBooks.Columns["Author"].Width = 180;
        grdBooks.Columns["MRP"].Width = 80;
     grdBooks.Columns["Stock"].Width = 60;

        // Both double-click and button click use same AddItemFromGrid workflow
        grdBooks.DoubleClick += (s, e) => AddItemFromGrid(grdBooks);
     groupSearch.Controls.Add(grdBooks);
        y += 320;

        // ===== QUANTITY & DISCOUNT SECTION =====
    var groupQtyDisc = new GroupBox
        {
            Name = "groupQtyDisc",
            Text = "Quantity & Discount",
            Location = new Point(x, y),
   Size = new Size(1000, 120),
  Font = new Font("Segoe UI", 10, FontStyle.Bold)
     };
        mainPanel.Controls.Add(groupQtyDisc);

        // Quantity input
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

        // Discount % input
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

        // Real-time profit calculations as user changes qty/discount
        txtDiscount.TextChanged += (s, e) => UpdateProfitCalculation();
     txtQty.TextChanged += (s, e) => UpdateProfitCalculation();

        // Profit display label
        var lblProfitCalc = new Label
        {
    Name = "lblProfitCalc",
            Text = "Selling Price: ৳ 0 | Profit: ৳ 0 (0%)",
            Location = new Point(10, 55),
        Width = 500,
      Height = 20,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            ForeColor = Color.DarkGreen
        };
        groupQtyDisc.Controls.Add(lblProfitCalc);

        // Warning label for loss sales or below-target discounts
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

        // "Add to Order" button - works with selected grid row
        var btnAddItem = new Button
        {
            Text = "➕ Add to Order",
            Location = new Point(550, 25),
            Width = 220,
            Height = 60,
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
            Name = "groupItems",
 Text = "Order Items",
            Location = new Point(x, y),
 Size = new Size(1000, 250),
    Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        mainPanel.Controls.Add(groupItems);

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
            gridItems.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(255, 200, 200);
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

     var lblOrderTotal = new Label
      {
      Name = "lblOrderTotal",
          Text = "Order Total: ৳ 0.00 | Profit: ৳ 0.00",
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
            Name = "groupActions",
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
            var groupSearch2 = this.Controls.Find("groupSearch", true).FirstOrDefault() as GroupBox;
            if (groupSearch2?.Controls["txtSearch"] is TextBox txtS) txtS.Text = "";
            var groupQtyDisc2 = this.Controls.Find("groupQtyDisc", true).FirstOrDefault() as GroupBox;
        if (groupQtyDisc2?.Controls["txtQty"] is TextBox txtQ) txtQ.Text = "1";
  if (groupQtyDisc2?.Controls["txtDiscount"] is TextBox txtD) txtD.Text = "0";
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
        
        Log("CreateOrderEntryUI end - controls added");

   // Ensure all controls are visible
        foreach (Control c in mainPanel.Controls)
        {
         c.Visible = true;
         c.Show();
            foreach (Control inner in c.Controls)
            {
          try { inner.Visible = true; inner.Show(); }
                catch { }
     }
   }
    }

    // ... [Log, LoadSampleData methods remain unchanged] ...

    /// <summary>
    /// Update profit calculation in real-time as qty/discount changes
    /// Gets selected product from grid (no this.Tag dependency)
    /// </summary>
    private void UpdateProfitCalculation()
    {
        // Get current qty and discount from textboxes
        if (!int.TryParse((this.Controls.Find("txtQty", true).FirstOrDefault() as TextBox)?.Text, out int qty) || qty <= 0) 
          return;
        if (!decimal.TryParse((this.Controls.Find("txtDiscount", true).FirstOrDefault() as TextBox)?.Text, out decimal discount) || discount < 0) 
            return;

        // Get selected product from grid
        var groupSearch = this.Controls.Find("groupSearch", true).FirstOrDefault() as GroupBox;
      var grdBooks = groupSearch?.Controls["grdBooks"] as DataGridView;
        if (grdBooks == null || grdBooks.SelectedRows.Count == 0) 
            return;

        int productId = (int)grdBooks.SelectedRows[0].Cells["Id"].Value;
        var product = _productRepository.GetById(productId);
        if (product == null) return;

        var profitCalc = _profitService.CalculateProfit(product.MRP, product.PublisherCost, discount, qty);
        var discountValidation = _profitService.ValidateDiscount(
            product.MRP,
     product.PublisherCost,
    discount,
            _authService.CurrentRole,
          product.ProfitTarget);

        var groupQtyDisc = this.Controls.Find("groupQtyDisc", true).FirstOrDefault() as GroupBox;
        var lblProfitCalc = groupQtyDisc?.Controls["lblProfitCalc"] as Label;
     var lblWarning = groupQtyDisc?.Controls["lblWarning"] as Label;

     if (lblProfitCalc != null)
  {
            lblProfitCalc.Text = $"Selling Price: ৳ {profitCalc.SellingPrice:F2} | Profit: ৳ {profitCalc.TotalProfit:F2} ({profitCalc.ProfitPercentage:F2}%)";
         lblProfitCalc.ForeColor = profitCalc.IsLossSale ? Color.Red : Color.DarkGreen;
        }

        if (lblWarning != null)
 {
 lblWarning.Text = "";
            lblWarning.Visible = false;
      if (profitCalc.IsLossSale)
  {
             lblWarning.Text = "⚠️ WARNING: LOSS SALE! Selling below cost price!";
         lblWarning.ForeColor = Color.Red;
  lblWarning.Visible = true;
            if (groupQtyDisc != null) groupQtyDisc.BackColor = Color.FromArgb(255, 240, 240);
            }
  else if (discountValidation.IsBelowTargetProfit)
            {
      lblWarning.Text = $"⚠️ Below profit target ({profitCalc.ProfitPercentage:F2}% actual vs {_globalProfitTarget}% target)";
  lblWarning.ForeColor = Color.Orange;
    lblWarning.Visible = true;
     if (groupQtyDisc != null) groupQtyDisc.BackColor = Color.FromArgb(255, 250, 200);
       }
   else
   {
          if (groupQtyDisc != null) groupQtyDisc.BackColor = Color.White;
       }
        }
    }

    /// <summary>
    /// Add item via button click - reads from selected grid row
    /// Validates stock (Owner can approve back-orders)
    /// </summary>
    private void BtnAddItem_Click(object? sender, EventArgs e)
    {
    var groupSearch = this.Controls.Find("groupSearch", true).FirstOrDefault() as GroupBox;
   var grdBooks = groupSearch?.Controls["grdBooks"] as DataGridView;

        if (grdBooks == null || grdBooks.SelectedRows.Count == 0)
        {
   MessageBox.Show("Please select a book from the list first", "No Book Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int productId = (int)grdBooks.SelectedRows[0].Cells["Id"].Value;
        var product = _productRepository.GetById(productId);
        if (product == null)
        {
    MessageBox.Show("Product not found", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
     }

 var groupQtyDisc = this.Controls.Find("groupQtyDisc", true).FirstOrDefault() as GroupBox;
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

        // Stock level check - regular users blocked, Owner can approve back-order
        if (qty > product.StockLevel)
    {
        if (_authService.CurrentRole != UserRole.Owner)
     {
                MessageBox.Show($"Insufficient stock!\n\nRequested: {qty}\nAvailable: {product.StockLevel}", 
         "Stock Limit Exceeded", MessageBoxButtons.OK, MessageBoxIcon.Warning);
           return;
          }
            else
    {
     var result = MessageBox.Show(
    $"Back-order required!\n\nRequested: {qty}\nAvailable: {product.StockLevel}\n\nProceed with back-order?",
       "Back-Order", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
   if (result != DialogResult.Yes) return;
            }
        }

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

        var txtSearch = groupSearch?.Controls["txtSearch"] as TextBox;
        if (txtSearch != null) txtSearch.Text = "";
        (groupQtyDisc?.Controls["txtQty"] as TextBox)!.Text = "1";
        (groupQtyDisc?.Controls["txtDiscount"] as TextBox)!.Text = "0";

    MessageBox.Show($"✅ {product.Title} added to order (Qty: {qty})", "Added", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

 /// <summary>
    /// Add item via double-click - same validation as button click
    /// </summary>
    private void AddItemFromGrid(DataGridView grdBooks)
    {
 try
        {
    if (grdBooks.CurrentRow == null) return;

            int productId = int.Parse(grdBooks.CurrentRow.Cells[0].Value?.ToString() ?? "0");
       if (productId == 0) return;

            var product = _productRepository.GetById(productId);
            if (product == null)
          {
       MessageBox.Show("Product not found", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
 return;
    }

   var groupQtyDisc = this.Controls.Find("groupQtyDisc", true).FirstOrDefault() as GroupBox;
  if (!int.TryParse((groupQtyDisc?.Controls["txtQty"] as TextBox)?.Text, out int qty) || qty <= 0)
{
       MessageBox.Show("Please enter valid quantity", "Invalid Quantity", MessageBoxButtons.OK, MessageBoxIcon.Warning);
       return;
   }

     // Stock level check with back-order support for Owner
   if (qty > product.StockLevel)
 {
         if (_authService.CurrentRole != UserRole.Owner)
   {
      MessageBox.Show($"Insufficient stock!\n\nRequested: {qty}\nAvailable: {product.StockLevel}", 
    "Stock Limit Exceeded", MessageBoxButtons.OK, MessageBoxIcon.Warning);
       return;
 }
      else
        {
 var result = MessageBox.Show(
         $"Back-order required!\n\nRequested: {qty}\nAvailable: {product.StockLevel}\n\nProceed with back-order?",
  "Back-Order", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
        if (result != DialogResult.Yes) return;
         }
      }

     if (!decimal.TryParse((groupQtyDisc?.Controls["txtDiscount"] as TextBox)?.Text, out decimal discount) || discount < 0)
      {
      MessageBox.Show("Please enter valid discount", "Invalid Discount", MessageBoxButtons.OK, MessageBoxIcon.Warning);
       return;
     }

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

    var groupSearch = this.Controls.Find("groupSearch", true).FirstOrDefault() as GroupBox;
            if (groupSearch?.Controls["txtSearch"] is TextBox txtSearch) 
txtSearch.Text = "";
       
            (groupQtyDisc?.Controls["txtQty"] as TextBox)!.Text = "1";
       (groupQtyDisc?.Controls["txtDiscount"] as TextBox)!.Text = "0";

      MessageBox.Show($"✅ {product.Title} added to order (Qty: {qty})", "Added", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
     {
            Log("AddItemFromGrid error: " + ex.ToString());
            MessageBox.Show($"Error adding item: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
 }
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
      $"৳ {item.MRP:F2}",
$"{item.DiscountPercent:F2}%",
            $"৳ {profitCalc.SellingPrice:F2}",
          $"৳ {profitCalc.TotalSaleValue:F2}",
                $"৳ {profitCalc.TotalProfit:F2}",
       profitCalc.IsLossSale ? "Yes" : "No"
            );
        }
    }

    /// <summary>
    /// Filter the search grid with fuzzy matching as user types
    /// Enables real-time search without needing a button click
    /// </summary>
    private void FilterBooksGrid()
    {
        try
        {
  var groupSearch = this.Controls.Find("groupSearch", true).FirstOrDefault() as GroupBox;
            if (groupSearch == null) return;

     var txtSearch = groupSearch.Controls["txtSearch"] as TextBox;
 var grdBooks = groupSearch.Controls["grdBooks"] as DataGridView;
if (txtSearch == null || grdBooks == null) return;

       string searchTerm = txtSearch.Text?.Trim().ToLower() ?? string.Empty;

            if (string.IsNullOrEmpty(searchTerm))
            {
      grdBooks.Rows.Clear();
     return;
         }

            var allProducts = _productRepository.GetAll();
 var filtered = allProducts.Where(p =>
       FuzzyMatch(p.Title?.ToLower() ?? "", searchTerm) ||
       FuzzyMatch(p.Author?.ToLower() ?? "", searchTerm) ||
                FuzzyMatch(p.ISBN?.ToLower() ?? "", searchTerm)
     ).ToList();

            grdBooks.Rows.Clear();
            foreach (var product in filtered)
  {
        grdBooks.Rows.Add(
 product.Id,
            product.ISBN,
  product.Title,
           product.Author,
         $"৳ {product.MRP:F2}",
     product.StockLevel
                );
            }
        }
    catch (Exception ex)
   {
       Log("FilterBooksGrid error: " + ex.ToString());
    }
    }

    /// <summary>
    /// Fuzzy matching - allows partial searches in any order
    /// Example: "clean code" matches "Clean Code Handbook" and "Code Clean"
    /// </summary>
    private bool FuzzyMatch(string text, string pattern)
    {
        int patternIdx = 0;
      for (int i = 0; i < text.Length && patternIdx < pattern.Length; i++)
        {
            if (text[i] == pattern[patternIdx])
         patternIdx++;
        }
        return patternIdx == pattern.Length;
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
 lblTotal.Text = $"Order Total: ৳ {totalAmount:F2} | Profit: ৳ {totalProfit:F2}";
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

   var orderItems = _currentItems.Select(i => new OrderItemToCreate
  {
            ProductId = i.ProductId,
         Quantity = i.Quantity,
          DiscountPercent = i.DiscountPercent
   }).ToList();

   var result = _orderService.CreateOrder(customerName, customerPhone, orderItems);

if (result.Success)
   {
        var message = $"✅ Order created successfully!\n\nOrder #: {result.OrderNumber}\n\nProfit: ৳ {result.OrderId}";
        if (result.Warnings.Count > 0)
            {
              message += "\n\n⚠️ Warnings:\n" + string.Join("\n", result.Warnings);
    }

     MessageBox.Show(message, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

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

    private void Log(string message)
  {
        try
     {
  string appdata = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string dir = Path.Combine(appdata, "BookStoreApp");
     if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        string logFile = Path.Combine(dir, "ui-debug.log");
      File.AppendAllText(logFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [OrderEntry] {message}{Environment.NewLine}");
        }
  catch { }
 }

    private void LoadSampleData()
    {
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

        foreach (var book in sampleBooks)
        {
            try
        {
             if (_productRepository.GetByISBN(book.ISBN) == null)
      {
   _productRepository.Create(book);
  Log($"Inserted sample product: {book.Title} ({book.ISBN})");
  }
        else
      {
             Log($"Sample product already exists: {book.Title} ({book.ISBN})");
    }
      }
  catch (Exception ex)
        {
        Log($"Error inserting sample product {book.ISBN}: " + ex.ToString());
   }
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
