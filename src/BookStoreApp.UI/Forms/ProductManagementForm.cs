using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using BookStoreApp.Models;
using BookStoreApp.Data.Repositories;

namespace BookStoreApp.UI.Forms
{
    /// <summary>
    /// Form for managing products (books) with CRUD operations.
    /// Allows adding, editing, and deleting books from the inventory.
    /// </summary>
    public partial class ProductManagementForm : Form
    {
        private readonly ProductRepository _productRepository;
        private Product? _selectedProduct;

        public ProductManagementForm(ProductRepository productRepository)
        {
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
            InitializeComponent();
            LoadProducts();
        }

        private void InitializeComponent()
        {
            this.Text = "Product Management";
            this.Width = 1000;
            this.Height = 600;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 10);

            // Title
            var lblTitle = new Label
            {
                Text = "Product Inventory Management",
                Location = new Point(20, 20),
                Width = 500,
                Font = new Font("Segoe UI", 14, FontStyle.Bold)
            };

            // Products DataGridView
            var dgvProducts = new DataGridView
            {
                Name = "dgvProducts",
                Location = new Point(20, 60),
                Width = 950,
                Height = 300,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            dgvProducts.Columns.Add("Id", "ID");
            dgvProducts.Columns.Add("ISBN", "ISBN");
            dgvProducts.Columns.Add("Title", "Title");
            dgvProducts.Columns.Add("Author", "Author");
            dgvProducts.Columns.Add("Publisher", "Publisher");
            dgvProducts.Columns.Add("MRP", "MRP");
            dgvProducts.Columns.Add("Cost", "Publisher Cost");
            dgvProducts.Columns.Add("Stock", "Stock");
            dgvProducts.Columns.Add("Reorder", "Reorder Point");

            // Set column widths
            dgvProducts.Columns["Id"].Width = 40;
            dgvProducts.Columns["ISBN"].Width = 100;
            dgvProducts.Columns["Title"].Width = 200;
            dgvProducts.Columns["Author"].Width = 120;
            dgvProducts.Columns["Publisher"].Width = 100;
            dgvProducts.Columns["MRP"].Width = 60;
            dgvProducts.Columns["Cost"].Width = 70;
            dgvProducts.Columns["Stock"].Width = 50;
            dgvProducts.Columns["Reorder"].Width = 70;

            dgvProducts.CellClick += DgvProducts_CellClick!;

            // Input Panel
            var pnlInput = new GroupBox
            {
                Text = "Product Details",
                Location = new Point(20, 380),
                Width = 950,
                Height = 160
            };

            // ISBN
            var lblISBN = new Label { Text = "ISBN:", Location = new Point(10, 30), Width = 80 };
            var txtISBN = new TextBox { Name = "txtISBN", Location = new Point(100, 30), Width = 150 };

            // Title
            var lblProductTitle = new Label { Text = "Title:", Location = new Point(280, 30), Width = 80 };
            var txtTitle = new TextBox { Name = "txtTitle", Location = new Point(370, 30), Width = 250 };

            // Author
            var lblAuthor = new Label { Text = "Author:", Location = new Point(640, 30), Width = 80 };
            var txtAuthor = new TextBox { Name = "txtAuthor", Location = new Point(730, 30), Width = 200 };

            // Publisher
            var lblPublisher = new Label { Text = "Publisher:", Location = new Point(10, 70), Width = 80 };
            var txtPublisher = new TextBox { Name = "txtPublisher", Location = new Point(100, 70), Width = 150 };

            // MRP
            var lblMRP = new Label { Text = "MRP:", Location = new Point(280, 70), Width = 80 };
            var txtMRP = new TextBox { Name = "txtMRP", Location = new Point(370, 70), Width = 100 };

            // Cost
            var lblCost = new Label { Text = "Cost:", Location = new Point(490, 70), Width = 80 };
            var txtCost = new TextBox { Name = "txtCost", Location = new Point(580, 70), Width = 100 };

            // Stock
            var lblStock = new Label { Text = "Stock:", Location = new Point(700, 70), Width = 80 };
            var txtStock = new TextBox { Name = "txtStock", Location = new Point(790, 70), Width = 80 };

            // Reorder Point
            var lblReorder = new Label { Text = "Reorder:", Location = new Point(890, 70), Width = 80 };
            var txtReorder = new TextBox { Name = "txtReorder", Location = new Point(980, 70), Width = 80 };

            // Add controls to input panel
            pnlInput.Controls.Add(lblISBN);
            pnlInput.Controls.Add(txtISBN);
            pnlInput.Controls.Add(lblProductTitle);
            pnlInput.Controls.Add(txtTitle);
            pnlInput.Controls.Add(lblAuthor);
            pnlInput.Controls.Add(txtAuthor);
            pnlInput.Controls.Add(lblPublisher);
            pnlInput.Controls.Add(txtPublisher);
            pnlInput.Controls.Add(lblMRP);
            pnlInput.Controls.Add(txtMRP);
            pnlInput.Controls.Add(lblCost);
            pnlInput.Controls.Add(txtCost);
            pnlInput.Controls.Add(lblStock);
            pnlInput.Controls.Add(txtStock);
            pnlInput.Controls.Add(lblReorder);
            pnlInput.Controls.Add(txtReorder);

            // Buttons
            var btnAdd = new Button { Text = "Add New", Location = new Point(20, 560), Width = 100, Height = 30 };
            btnAdd.Click += BtnAdd_Click;

            var btnUpdate = new Button { Text = "Update", Location = new Point(130, 560), Width = 100, Height = 30 };
            btnUpdate.Click += BtnUpdate_Click;

            var btnDelete = new Button { Text = "Delete", Location = new Point(240, 560), Width = 100, Height = 30, BackColor = Color.LightCoral };
            btnDelete.Click += BtnDelete_Click;

            var btnRefresh = new Button { Text = "Refresh", Location = new Point(350, 560), Width = 100, Height = 30 };
            btnRefresh.Click += (s, e) => LoadProducts();

            // Add main controls
            this.Controls.Add(lblTitle);
            this.Controls.Add(dgvProducts);
            this.Controls.Add(pnlInput);
            this.Controls.Add(btnAdd);
            this.Controls.Add(btnUpdate);
            this.Controls.Add(btnDelete);
            this.Controls.Add(btnRefresh);
        }

        private void LoadProducts()
        {
            try
            {
                var dgv = this.Controls["dgvProducts"] as DataGridView;
                if (dgv == null) return;

                dgv.Rows.Clear();
                var products = _productRepository.GetAll();

                foreach (var product in products)
                {
                    dgv.Rows.Add(
                        product.Id,
                        product.ISBN,
                        product.Title,
                        product.Author,
                        product.Publisher,
                        product.MRP.ToString("F2"),
                        product.PublisherCost.ToString("F2"),
                        product.StockLevel,
                        product.ReorderPoint
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading products: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvProducts_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var dgv = sender as DataGridView;
            if (dgv == null) return;

            var row = dgv.Rows[e.RowIndex];
            if (int.TryParse(row.Cells[0].Value?.ToString(), out int productId))
            {
                _selectedProduct = _productRepository.GetById(productId);
                if (_selectedProduct != null)
                {
                    PopulateFields(_selectedProduct);
                }
            }
        }

        private void PopulateFields(Product product)
        {
            (this.Controls.Find("txtISBN", true).FirstOrDefault() as TextBox)!.Text = product.ISBN;
            (this.Controls.Find("txtTitle", true).FirstOrDefault() as TextBox)!.Text = product.Title;
            (this.Controls.Find("txtAuthor", true).FirstOrDefault() as TextBox)!.Text = product.Author;
            (this.Controls.Find("txtPublisher", true).FirstOrDefault() as TextBox)!.Text = product.Publisher;
            (this.Controls.Find("txtMRP", true).FirstOrDefault() as TextBox)!.Text = product.MRP.ToString("F2");
            (this.Controls.Find("txtCost", true).FirstOrDefault() as TextBox)!.Text = product.PublisherCost.ToString("F2");
            (this.Controls.Find("txtStock", true).FirstOrDefault() as TextBox)!.Text = product.StockLevel.ToString();
            (this.Controls.Find("txtReorder", true).FirstOrDefault() as TextBox)!.Text = product.ReorderPoint.ToString();
        }

        private void ClearFields()
        {
            _selectedProduct = null;
            (this.Controls.Find("txtISBN", true).FirstOrDefault() as TextBox)!.Text = string.Empty;
            (this.Controls.Find("txtTitle", true).FirstOrDefault() as TextBox)!.Text = string.Empty;
            (this.Controls.Find("txtAuthor", true).FirstOrDefault() as TextBox)!.Text = string.Empty;
            (this.Controls.Find("txtPublisher", true).FirstOrDefault() as TextBox)!.Text = string.Empty;
            (this.Controls.Find("txtMRP", true).FirstOrDefault() as TextBox)!.Text = string.Empty;
            (this.Controls.Find("txtCost", true).FirstOrDefault() as TextBox)!.Text = string.Empty;
            (this.Controls.Find("txtStock", true).FirstOrDefault() as TextBox)!.Text = string.Empty;
            (this.Controls.Find("txtReorder", true).FirstOrDefault() as TextBox)!.Text = string.Empty;
        }

        private void BtnAdd_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidateFields()) return;

                var product = new Product
                {
                    ISBN = (this.Controls.Find("txtISBN", true).FirstOrDefault() as TextBox)!.Text,
                    Title = (this.Controls.Find("txtTitle", true).FirstOrDefault() as TextBox)!.Text,
                    Author = (this.Controls.Find("txtAuthor", true).FirstOrDefault() as TextBox)!.Text,
                    Publisher = (this.Controls.Find("txtPublisher", true).FirstOrDefault() as TextBox)!.Text,
                    MRP = decimal.Parse((this.Controls.Find("txtMRP", true).FirstOrDefault() as TextBox)!.Text),
                    PublisherCost = decimal.Parse((this.Controls.Find("txtCost", true).FirstOrDefault() as TextBox)!.Text),
                    StockLevel = int.Parse((this.Controls.Find("txtStock", true).FirstOrDefault() as TextBox)!.Text),
                    ReorderPoint = int.Parse((this.Controls.Find("txtReorder", true).FirstOrDefault() as TextBox)!.Text)
                };

                _productRepository.Create(product);
                LoadProducts();
                ClearFields();
                MessageBox.Show("Product added successfully.", "Success");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding product: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnUpdate_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_selectedProduct == null)
                {
                    MessageBox.Show("Please select a product to update.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!ValidateFields()) return;

                _selectedProduct.ISBN = (this.Controls.Find("txtISBN", true).FirstOrDefault() as TextBox)!.Text;
                _selectedProduct.Title = (this.Controls.Find("txtTitle", true).FirstOrDefault() as TextBox)!.Text;
                _selectedProduct.Author = (this.Controls.Find("txtAuthor", true).FirstOrDefault() as TextBox)!.Text;
                _selectedProduct.Publisher = (this.Controls.Find("txtPublisher", true).FirstOrDefault() as TextBox)!.Text;
                _selectedProduct.MRP = decimal.Parse((this.Controls.Find("txtMRP", true).FirstOrDefault() as TextBox)!.Text);
                _selectedProduct.PublisherCost = decimal.Parse((this.Controls.Find("txtCost", true).FirstOrDefault() as TextBox)!.Text);
                _selectedProduct.StockLevel = int.Parse((this.Controls.Find("txtStock", true).FirstOrDefault() as TextBox)!.Text);
                _selectedProduct.ReorderPoint = int.Parse((this.Controls.Find("txtReorder", true).FirstOrDefault() as TextBox)!.Text);

                _productRepository.Update(_selectedProduct);
                LoadProducts();
                ClearFields();
                MessageBox.Show("Product updated successfully.", "Success");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating product: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_selectedProduct == null)
                {
                    MessageBox.Show("Please select a product to delete.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var result = MessageBox.Show($"Are you sure you want to delete '{_selectedProduct.Title}'?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result != DialogResult.Yes) return;

                // Perform soft-delete via repository
                _productRepository.Delete(_selectedProduct.Id);
                LoadProducts();
                ClearFields();
                MessageBox.Show("Product deleted (marked inactive).", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error deleting product: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateFields()
        {
            var isbn = (this.Controls.Find("txtISBN", true).FirstOrDefault() as TextBox)?.Text ?? string.Empty;
            var title = (this.Controls.Find("txtTitle", true).FirstOrDefault() as TextBox)?.Text ?? string.Empty;
            var author = (this.Controls.Find("txtAuthor", true).FirstOrDefault() as TextBox)?.Text ?? string.Empty;
            var mrpText = (this.Controls.Find("txtMRP", true).FirstOrDefault() as TextBox)?.Text ?? string.Empty;
            var costText = (this.Controls.Find("txtCost", true).FirstOrDefault() as TextBox)?.Text ?? string.Empty;
            var stockText = (this.Controls.Find("txtStock", true).FirstOrDefault() as TextBox)?.Text ?? string.Empty;

            if (string.IsNullOrEmpty(isbn) || string.IsNullOrEmpty(title) || string.IsNullOrEmpty(author))
            {
                MessageBox.Show("Please fill in all required fields (ISBN, Title, Author).", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!decimal.TryParse(mrpText, out _) || !decimal.TryParse(costText, out _))
            {
                MessageBox.Show("MRP and Cost must be valid decimal numbers.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!int.TryParse(stockText, out _))
            {
                MessageBox.Show("Stock must be a valid integer.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }
    }
}
