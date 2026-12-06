
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using POS_Cashier.Models;
using POS_Cashier.Services;

namespace POS_Cashier.Forms
{
    public partial class POSForm : Form
    {
        private readonly PosApiService _apiService = new PosApiService();

        private readonly List<CashierProduct> _products = new();
        private readonly List<CartItem> _cart = new();
        private int _productPage = 0;
        private const int ProductsPerPage = 15;

        private TableLayoutPanel pnlProducts = new();
        private DataGridView dgvCart = new();
        private TextBox txtSearch = new();
        private NumericUpDown numAmountPaid = new();
        private TextBoxBase? _amountTextEditor;
        private ComboBox cmbPaymentMethod = new();

        private Label lblCashier = new();
        private Label lblTotal = new();
        private Label lblVat = new();
        private Label lblChange = new();
        private Label lblProductCount = new();
        private Label lblProductPage = new();
        private Button btnPreviousProducts = new();
        private Button btnNextProducts = new();

        private Button btnProcess = new();
        private Button btnLogout = new();

        private readonly Color primaryBlue =
            Color.FromArgb(20, 85, 184);

        private readonly Color backgroundColor =
            Color.FromArgb(244, 247, 252);

        public POSForm()
        {
            BuildInterface();

            Load += async (s, e) => await LoadProductsAsync();
        }

        // ==============================
        // BUILD INTERFACE
        // ==============================

        private void BuildInterface()
        {
            Text = "POSync | Cashier Point of Sale";
            Size = new Size(1280, 800);
            MinimumSize = new Size(1080, 680);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = backgroundColor;
            Font = new Font("Segoe UI", 9F);

            Color textColor = Color.FromArgb(35, 48, 68);
            Color mutedColor = Color.FromArgb(112, 125, 145);
            Color borderColor = Color.FromArgb(225, 232, 242);
            Color softBlue = Color.FromArgb(235, 243, 255);
            Color dangerRed = Color.FromArgb(220, 53, 69);

            // HEADER
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 78,
                BackColor = Color.White,
                Padding = new Padding(24, 0, 22, 0)
            };

            Label lblBrand = new Label
            {
                Text = "POSync",
                Font = new Font("Segoe UI", 21F, FontStyle.Bold),
                ForeColor = primaryBlue,
                AutoSize = true,
                Location = new Point(24, 13)
            };

            lblCashier = new Label
            {
                Text = "Cashier: " + (CashierSession.FullName ?? "Cashier"),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = textColor,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            btnLogout = new Button
            {
                Text = "LOG OUT",
                Size = new Size(104, 38),
                BackColor = Color.FromArgb(255, 242, 243),
                ForeColor = dangerRed,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnLogout.FlatAppearance.BorderSize = 1;
            btnLogout.FlatAppearance.BorderColor = Color.FromArgb(255, 218, 222);
            btnLogout.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 226, 229);
            btnLogout.Click += (s, e) => RunCashierAction(
                () => BtnLogout_Click(s, e), "logging out");

            void PositionHeaderActions()
            {
                btnLogout.Location = new Point(
                    header.ClientSize.Width - btnLogout.Width - 22, 20);

                lblCashier.Location = new Point(
                    btnLogout.Left - lblCashier.Width - 22, 29);
            }

            header.Resize += (s, e) => PositionHeaderActions();
            header.Controls.Add(lblBrand);

            header.Controls.Add(lblCashier);
            header.Controls.Add(btnLogout);

            // MAIN WORK AREA
            Panel main = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18),
                BackColor = backgroundColor
            };

            // PRODUCT AREA
            Panel productPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(18),
                BorderStyle = BorderStyle.FixedSingle
            };

            Label lblProducts = new Label
            {
                Text = "Available Products",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = textColor,
                Dock = DockStyle.Top,
                Height = 43,
                TextAlign = ContentAlignment.MiddleLeft
            };

            txtSearch = new TextBox
            {
                PlaceholderText = "  Search by product name...",
                Font = new Font("Segoe UI", 10.5F),
                Dock = DockStyle.Top,
                Height = 38,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(249, 251, 255),
                ForeColor = textColor
            };
            txtSearch.TextChanged += (s, e) => RunCashierAction(() =>
            {
                _productPage = 0;
                DisplayProducts();
            }, "searching products");

            lblProductCount = new Label
            {
                Text = "Loading products...",
                Font = new Font("Segoe UI", 9F),
                ForeColor = mutedColor,
                Dock = DockStyle.Top,
                Height = 34,
                TextAlign = ContentAlignment.MiddleLeft
            };

            pnlProducts = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 3,
                Padding = new Padding(6),
                BackColor = Color.White,
                GrowStyle = TableLayoutPanelGrowStyle.FixedSize
            };
            for (int column = 0; column < 5; column++)
                pnlProducts.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Percent, 20F));
            for (int row = 0; row < 3; row++)
                pnlProducts.RowStyles.Add(
                    new RowStyle(SizeType.Percent, 33.333F));

            TableLayoutPanel productPager = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 54,
                BackColor = Color.White,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(4)
            };
            productPager.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92F));
            productPager.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            productPager.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92F));
            productPager.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            btnPreviousProducts = new Button
            {
                Text = "◀",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI Symbol", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = primaryBlue,
                FlatStyle = FlatStyle.Flat,
                Enabled = false,
                AccessibleName = "Previous product page",
                Margin = new Padding(4)
            };
            btnPreviousProducts.FlatAppearance.BorderSize = 0;
            btnNextProducts = new Button
            {
                Text = "▶",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI Symbol", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = primaryBlue,
                FlatStyle = FlatStyle.Flat,
                AccessibleName = "Next product page",
                Margin = new Padding(4)
            };
            btnNextProducts.FlatAppearance.BorderSize = 0;
            lblProductPage = new Label
            {
                Text = "Page 1 of 1",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = mutedColor
            };
            btnPreviousProducts.Click += (s, e) => RunCashierAction(
                () => ChangeProductPage(-1), "changing product page");
            btnNextProducts.Click += (s, e) => RunCashierAction(
                () => ChangeProductPage(1), "changing product page");
            productPager.Controls.Add(btnPreviousProducts, 0, 0);
            productPager.Controls.Add(lblProductPage, 1, 0);
            productPager.Controls.Add(btnNextProducts, 2, 0);

            productPanel.Controls.Add(pnlProducts);
            productPanel.Controls.Add(productPager);
            productPanel.Controls.Add(lblProductCount);
            productPanel.Controls.Add(txtSearch);
            productPanel.Controls.Add(lblProducts);

            // CART AND CHECKOUT AREA
            Panel cartPanel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 455,
                BackColor = Color.White,
                Padding = new Padding(17),
                BorderStyle = BorderStyle.FixedSingle
            };

            Label lblCartTitle = new Label
            {
                Text = "Shopping Cart",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = textColor,
                Dock = DockStyle.Top,
                Height = 43,
                TextAlign = ContentAlignment.MiddleLeft
            };

            dgvCart = new DataGridView
            {
                Dock = DockStyle.Top,
                Height = 255,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = borderColor,
                Font = new Font("Segoe UI", 9F),
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 38,
                RowTemplate = { Height = 34 },
                AllowUserToResizeRows = false
            };

            dgvCart.ColumnHeadersDefaultCellStyle.BackColor = primaryBlue;
            dgvCart.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvCart.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);
            dgvCart.ColumnHeadersDefaultCellStyle.SelectionBackColor = primaryBlue;
            dgvCart.DefaultCellStyle.BackColor = Color.White;
            dgvCart.DefaultCellStyle.ForeColor = textColor;
            dgvCart.DefaultCellStyle.SelectionBackColor = softBlue;
            dgvCart.DefaultCellStyle.SelectionForeColor = primaryBlue;
            dgvCart.DefaultCellStyle.Padding = new Padding(5, 2, 5, 2);
            dgvCart.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(248, 250, 253);

            dgvCart.Columns.Add("ProductId", "Product ID");
            dgvCart.Columns.Add("ProductName", "Product");
            dgvCart.Columns.Add("Price", "Price");
            dgvCart.Columns.Add("Quantity", "Qty");
            dgvCart.Columns.Add("Subtotal", "Subtotal");
            dgvCart.Columns["ProductId"]!.Visible = false;

            // CART ACTIONS
            Button btnRemove = new Button
            {
                Text = "REMOVE SELECTED ITEM",
                Dock = DockStyle.Top,
                Height = 38,
                BackColor = Color.FromArgb(255, 242, 243),
                ForeColor = dangerRed,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnRemove.FlatAppearance.BorderSize = 1;
            btnRemove.FlatAppearance.BorderColor = Color.FromArgb(255, 218, 222);
            btnRemove.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 226, 229);
            btnRemove.Click += (s, e) => RunCashierAction(
                () => BtnRemove_Click(s, e), "removing a cart item");

            Button btnEditQuantity = new Button
            {
                Text = "EDIT QUANTITY",
                Dock = DockStyle.Top,
                Height = 38,
                BackColor = softBlue,
                ForeColor = primaryBlue,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnEditQuantity.FlatAppearance.BorderSize = 1;
            btnEditQuantity.FlatAppearance.BorderColor = Color.FromArgb(210, 226, 250);
            btnEditQuantity.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(220, 235, 255);
            btnEditQuantity.Click += (s, e) => RunCashierAction(
                () => BtnEditQuantity_Click(s, e), "editing a cart quantity");

            lblTotal = new Label
            {
                Text = "TOTAL: ₱0.00",
                Font = new Font("Segoe UI", 19F, FontStyle.Bold),
                ForeColor = primaryBlue,
                Dock = DockStyle.Top,
                Height = 58,
                TextAlign = ContentAlignment.MiddleRight
            };

            lblVat = new Label
            {
                Text = "VAT (12%): ₱0.00",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = mutedColor,
                Dock = DockStyle.Top,
                Height = 28,
                TextAlign = ContentAlignment.MiddleRight
            };

            Label lblPayment = new Label
            {
                Text = "PAYMENT METHOD",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = mutedColor,
                Dock = DockStyle.Top,
                Height = 25,
                TextAlign = ContentAlignment.BottomLeft
            };

            cmbPaymentMethod = new ComboBox
            {
                Dock = DockStyle.Top,
                Font = new Font("Segoe UI", 10.5F),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.White,
                ForeColor = textColor,
                FlatStyle = FlatStyle.Flat
            };
            cmbPaymentMethod.Items.AddRange(new object[] { "Cash", "GCash", "Card" });
            cmbPaymentMethod.SelectedIndex = 0;
            cmbPaymentMethod.SelectedIndexChanged += (s, e) =>
                RunCashierAction(UpdateChange, "updating the payment method");

            Label lblAmount = new Label
            {
                Text = "AMOUNT PAID",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = mutedColor,
                Dock = DockStyle.Top,
                Height = 27,
                TextAlign = ContentAlignment.BottomLeft
            };

            numAmountPaid = new NumericUpDown
            {
                Dock = DockStyle.Top,
                Font = new Font("Segoe UI", 12F),
                Minimum = 0m,
                Maximum = 9999999.99m,
                DecimalPlaces = 2,
                ThousandsSeparator = false,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(249, 251, 255),
                ForeColor = textColor
            };
            numAmountPaid.ValueChanged += (s, e) =>
                RunCashierAction(UpdateChange, "updating the payment amount");
            numAmountPaid.TextChanged += (s, e) =>
                RunCashierAction(
                    UpdateChangeFromEditor,
                    "updating the payment amount");
            numAmountPaid.HandleCreated += (s, e) =>
                SetAmountEditorMaxLength(numAmountPaid, 10);
            numAmountPaid.ControlAdded += (s, e) =>
                SetAmountEditorMaxLength(numAmountPaid, 10);

            lblChange = new Label
            {
                Text = "Change: ₱0.00",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 135, 84),
                Dock = DockStyle.Top,
                Height = 42,
                TextAlign = ContentAlignment.MiddleRight
            };

            btnProcess = new Button
            {
                Text = "PROCESS TRANSACTION",
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = primaryBlue,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnProcess.FlatAppearance.BorderSize = 0;
            btnProcess.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(13, 68, 151);
            btnProcess.Click += async (s, e) =>
                await RunCashierActionAsync(
                    ProcessTransactionAsync, "processing transaction");

            // DockStyle.Top controls are added in reverse visual order.
            cartPanel.Controls.Add(btnProcess);
            cartPanel.Controls.Add(lblChange);
            cartPanel.Controls.Add(numAmountPaid);
            cartPanel.Controls.Add(lblAmount);
            cartPanel.Controls.Add(cmbPaymentMethod);
            cartPanel.Controls.Add(lblPayment);
            cartPanel.Controls.Add(lblTotal);
            cartPanel.Controls.Add(lblVat);
            cartPanel.Controls.Add(btnRemove);
            cartPanel.Controls.Add(btnEditQuantity);
            cartPanel.Controls.Add(dgvCart);
            cartPanel.Controls.Add(lblCartTitle);

            main.Controls.Add(productPanel);
            main.Controls.Add(cartPanel);

            Controls.Add(main);
            Controls.Add(header);

            // Set right-aligned header controls after the header has its initial size.
            PositionHeaderControls(header, btnLogout, lblCashier);
        }

        private static void PositionHeaderControls(
            Panel header, Button logoutButton, Label cashierLabel)
        {
            logoutButton.Location = new Point(
                header.ClientSize.Width - logoutButton.Width - 22, 20);

            cashierLabel.Location = new Point(
                logoutButton.Left - cashierLabel.Width - 22, 29);
        }

        private static void StyleProductButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Color.FromArgb(20, 85, 184);
            button.ForeColor = Color.White;
            button.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(13, 68, 151);
        }

        // ==============================
        // LOAD PRODUCTS
        // ==============================

        private async Task LoadProductsAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(CashierSession.Token))
                {
                    MessageBox.Show(
                        "Your cashier session has expired.",
                        "Session Expired",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );

                    Close();
                    return;
                }

                pnlProducts.Controls.Clear();
                lblProductCount.Text = "Loading products...";

                var products =
                    await _apiService.GetCashierProductsAsync(
                        CashierSession.Token
                    );

                _products.Clear();
                _products.AddRange(products);

                DisplayProducts();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Product Loading Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );

                lblProductCount.Text = "Unable to load products.";
            }
        }

        private void DisplayProducts()
        {
            pnlProducts.Controls.Clear();

            string search = txtSearch.Text.Trim();

            var filteredProducts = _products
                .Where(p => p.ProductName.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

            int pageCount = Math.Max(
                1,
                (int)Math.Ceiling(filteredProducts.Count / (double)ProductsPerPage));
            _productPage = Math.Clamp(_productPage, 0, pageCount - 1);
            int firstProduct = _productPage * ProductsPerPage;
            var pageProducts = filteredProducts
                .Skip(firstProduct)
                .Take(ProductsPerPage)
                .ToList();

            lblProductCount.Text = filteredProducts.Count == 0
                ? "Showing 0 products"
                : $"Showing {firstProduct + 1}–{firstProduct + pageProducts.Count} of {filteredProducts.Count} products";
            lblProductPage.Text = $"Page {_productPage + 1} of {pageCount}";
            btnPreviousProducts.Enabled = _productPage > 0;
            btnNextProducts.Enabled = _productPage < pageCount - 1;

            for (int index = 0; index < pageProducts.Count; index++)
            {
                CashierProduct product = pageProducts[index];
                Panel card = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.FromArgb(248, 250, 254),
                    Margin = new Padding(8),
                    Padding = new Padding(12),
                    BorderStyle = BorderStyle.FixedSingle
                };

                Label name = new Label
                {
                    Text = product.ProductName,
                    Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(35, 48, 68),
                    Dock = DockStyle.Top,
                    Height = 42,
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };

                Label price = new Label
                {
                    Text = $"₱{product.Price:N2}",
                    Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                    ForeColor = primaryBlue,
                    Dock = DockStyle.Top,
                    Height = 42,
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true
                };

                bool inStock = product.AvailableQuantity > 0;

                Label stock = new Label
                {
                    Text = inStock
                        ? $"Available stock: {product.AvailableQuantity}"
                        : "OUT OF STOCK",
                    Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                    ForeColor = inStock
                        ? Color.FromArgb(25, 135, 84)
                        : Color.FromArgb(220, 53, 69),
                    Dock = DockStyle.Top,
                    Height = 44,
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = false
                };

                Button btnAdd = new Button
                {
                    Text = inStock ? "+  ADD TO CART" : "OUT OF STOCK",
                    Dock = DockStyle.Bottom,
                    Height = 44,
                    Enabled = inStock
                };

                StyleProductButton(btnAdd);
                if (!inStock)
                {
                    btnAdd.BackColor = Color.FromArgb(225, 230, 238);
                    btnAdd.ForeColor = Color.FromArgb(120, 130, 145);
                    btnAdd.FlatAppearance.MouseOverBackColor =
                        Color.FromArgb(225, 230, 238);
                }

                btnAdd.Click += (s, e) => RunCashierAction(
                    () => AddToCart(product), "adding a product to the cart");

                card.Controls.Add(btnAdd);
                card.Controls.Add(stock);
                card.Controls.Add(price);
                card.Controls.Add(name);

                pnlProducts.Controls.Add(card, index % 5, index / 5);
            }

            if (filteredProducts.Count == 0)
            {
                Label emptyState = new Label
                {
                    Text = string.IsNullOrWhiteSpace(search)
                        ? "No products are currently available."
                        : "No products match your search.",
                    Font = new Font("Segoe UI", 10F),
                    ForeColor = Color.FromArgb(112, 125, 145),
                    AutoSize = false,
                    Margin = new Padding(12)
                };

                emptyState.Dock = DockStyle.Fill;
                emptyState.TextAlign = ContentAlignment.MiddleCenter;
                pnlProducts.Controls.Add(emptyState, 0, 0);
                pnlProducts.SetColumnSpan(emptyState, 5);
                pnlProducts.SetRowSpan(emptyState, 3);
            }
        }

        private void ChangeProductPage(int direction)
        {
            _productPage += direction;
            DisplayProducts();
        }

        // ==============================
        // SHOPPING CART
        // ==============================

        private void AddToCart(CashierProduct product)
        {
            var existing = _cart.FirstOrDefault(
                x => x.ProductId == product.ProductId
            );

            if (existing != null)
            {
                if (existing.Quantity >= product.AvailableQuantity)
                {
                    ShowCashierMessage("Not enough stock available.");
                    return;
                }

                existing.Quantity++;
            }
            else
            {
                if (product.AvailableQuantity <= 0)
                {
                    ShowCashierMessage("This product is out of stock.");
                    return;
                }

                _cart.Add(new CartItem
                {
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    Price = product.Price,
                    Quantity = 1
                });
            }

            UpdateCart();
        }

        private void BtnRemove_Click(object? sender, EventArgs e)
        {
            if (dgvCart.SelectedRows.Count == 0)
            {
                ShowCashierMessage("Please select an item to remove.");
                return;
            }

            string productId =
                dgvCart.SelectedRows[0]
                    .Cells["ProductId"].Value?.ToString() ?? "";

            _cart.RemoveAll(x => x.ProductId == productId);

            UpdateCart();
        }

        private void BtnEditQuantity_Click(object? sender, EventArgs e)
        {
            if (dgvCart.SelectedRows.Count == 0)
            {
                ShowCashierMessage("Please select an item to edit.");
                return;
            }

            string productId = dgvCart.SelectedRows[0]
                .Cells["ProductId"].Value?.ToString()
                ?? string.Empty;

            CartItem? item = _cart.FirstOrDefault(
                x => x.ProductId == productId
            );

            if (item == null)
            {
                ShowCashierMessage("The selected cart item could not be found.");
                return;
            }

            CashierProduct? product = _products.FirstOrDefault(
                x => x.ProductId == productId
            );

            if (product == null)
            {
                ShowCashierMessage(
                    "Product information could not be found. Please reload the products.");
                return;
            }

            if (product.AvailableQuantity <= 0)
            {
                ShowCashierMessage("This product is currently out of stock.");
                return;
            }

            using Form dialog = new Form
            {
                Text = "Edit Cart Quantity",
                Size = new Size(360, 205),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false
            };

            Label lblInfo = new Label
            {
                Text = $"Product: {item.ProductName}\nAvailable stock: {product.AvailableQuantity}",
                Location = new Point(20, 15),
                Size = new Size(300, 45),
                Font = new Font("Segoe UI", 10)
            };

            NumericUpDown numQuantity = new NumericUpDown
            {
                Location = new Point(20, 68),
                Size = new Size(300, 30),
                Minimum = 1,
                Maximum = product.AvailableQuantity,
                Value = Math.Min(
                    item.Quantity,
                    product.AvailableQuantity
                ),
                Font = new Font("Segoe UI", 11),
                ThousandsSeparator = false
            };

            Button btnSave = new Button
            {
                Text = "Save",
                Location = new Point(20, 115),
                Size = new Size(135, 35),
                BackColor = primaryBlue,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.OK
            };

            btnSave.FlatAppearance.BorderSize = 0;

            Button btnCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(185, 115),
                Size = new Size(135, 35),
                DialogResult = DialogResult.Cancel
            };

            dialog.Controls.Add(lblInfo);
            dialog.Controls.Add(numQuantity);
            dialog.Controls.Add(btnSave);
            dialog.Controls.Add(btnCancel);

            dialog.AcceptButton = btnSave;
            dialog.CancelButton = btnCancel;

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                item.Quantity = (int)numQuantity.Value;
                UpdateCart();
            }
        }

        private void UpdateCart()
        {
            dgvCart.Rows.Clear();

            foreach (var item in _cart)
            {
                dgvCart.Rows.Add(
                    item.ProductId,
                    item.ProductName,
                    item.Price.ToString("N2"),
                    item.Quantity,
                    item.Subtotal.ToString("N2")
                );
            }

            decimal subtotal = _cart.Sum(x => x.Subtotal);
            decimal vat = CalculateVat(subtotal);
            decimal total = subtotal + vat;

            lblVat.Text = $"VAT (12%): ₱{vat:N2}";
            lblTotal.Text = $"Total: ₱{total:N2}";

            UpdateChange();
        }

        // ==============================
        // PAYMENT
        // ==============================

        private void UpdateChange()
        {
            UpdateChange(numAmountPaid.Value);
        }

        private void UpdateChangeFromEditor()
        {
            decimal amountPaid = numAmountPaid.Value;
            string? input = _amountTextEditor?.Text;
            if (decimal.TryParse(
                input,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out decimal typedAmount))
            {
                amountPaid = Math.Max(
                    numAmountPaid.Minimum,
                    Math.Min(typedAmount, numAmountPaid.Maximum));
            }
            else if (string.IsNullOrWhiteSpace(input))
            {
                amountPaid = 0m;
            }

            UpdateChange(amountPaid);
        }

        private void UpdateChange(decimal amountPaid)
        {
            decimal subtotal = _cart.Sum(x => x.Subtotal);
            decimal total = subtotal + CalculateVat(subtotal);

            string paymentMethod =
                cmbPaymentMethod.SelectedItem?.ToString() ?? "Cash";

            if (paymentMethod == "Cash")
            {
                numAmountPaid.ReadOnly = false;
                decimal change = amountPaid - total;

                lblChange.Text = change >= 0
                    ? $"Change: ₱{change:N2}"
                    : $"Remaining: ₱{Math.Abs(change):N2}";
            }
            else
            {
                numAmountPaid.ReadOnly = true;
                numAmountPaid.Value = Math.Min(total, numAmountPaid.Maximum);

                lblChange.Text = "Change: ₱0.00";
            }
        }

        private static decimal CalculateVat(decimal subtotal)
        {
            return decimal.Round(
                subtotal * 0.12m,
                2,
                MidpointRounding.AwayFromZero);
        }

        // ==============================
        // PROCESS TRANSACTION
        // ==============================

        private async Task ProcessTransactionAsync()
        {
            if (_cart.Count == 0)
            {
                ShowCashierMessage("Your shopping cart is empty.");
                return;
            }

            decimal subtotal = _cart.Sum(x => x.Subtotal);
            decimal total = subtotal + CalculateVat(subtotal);

            string paymentMethod =
                cmbPaymentMethod.SelectedItem?.ToString() ?? "Cash";

            decimal amountPaid;

            if (paymentMethod == "Cash")
            {
                amountPaid = GetCurrentAmountPaid();
                if (amountPaid <= 0)
                {
                    ShowCashierMessage("Please enter a valid payment amount.");

                    numAmountPaid.Focus();
                    return;
                }

                if (amountPaid < total)
                {
                    ShowCashierMessage("Insufficient payment amount.");

                    numAmountPaid.Focus();
                    return;
                }
            }
            else
            {
                amountPaid = total;

                numAmountPaid.Value = Math.Min(total, numAmountPaid.Maximum);
            }

            DialogResult confirm = MessageBox.Show(
                $"Payment Method: {paymentMethod}\n" +
                $"Total: ₱{total:N2}\n" +
                $"Amount Paid: ₱{amountPaid:N2}\n\n" +
                "Proceed with this transaction?",
                "Confirm Transaction",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (confirm != DialogResult.Yes)
                return;

            try
            {
                btnProcess.Enabled = false;
                btnProcess.Text = "PROCESSING...";

                var request = new CreateTransactionRequest
                {
                    PaymentMethod = paymentMethod,
                    AmountPaid = amountPaid,
                    Items = _cart.Select(x =>
                        new TransactionItemRequest
                        {
                            ProductId = x.ProductId,
                            Quantity = x.Quantity
                        }).ToList()
                };

                var result =
                    await _apiService.CreateTransactionAsync(
                        request,
                        CashierSession.Token!
                    );

                ShowReceipt(result);

                _cart.Clear();
                numAmountPaid.Value = 0m;

                UpdateCart();

                await LoadProductsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Transaction Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            finally
            {
                btnProcess.Enabled = true;
                btnProcess.Text = "PROCESS TRANSACTION";
            }
        }

        // ==============================
        // RECEIPT
        // ==============================

        private void ShowReceipt(TransactionApiResponse result)
        {
            using (TransactionSuccessForm successForm =
                   new TransactionSuccessForm(result))
            {
                successForm.ShowDialog(this);
            }
        }

        private void RunCashierAction(Action action, string operation)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                ShowCashierError(ex, operation);
            }
        }

        private async Task RunCashierActionAsync(
            Func<Task> action,
            string operation)
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                ShowCashierError(ex, operation);
            }
        }

        private void ShowCashierError(Exception exception, string operation)
        {
            MessageBox.Show(
                $"An error occurred while {operation}.\n\n{exception.Message}",
                "POSync Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private void ShowCashierMessage(string message)
        {
            MessageBox.Show(
                message,
                "POSync",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void SetAmountEditorMaxLength(
            Control control,
            int maxLength)
        {
            foreach (Control child in control.Controls)
            {
                if (child is TextBoxBase textEditor)
                {
                    textEditor.MaxLength = maxLength;
                    if (!ReferenceEquals(_amountTextEditor, textEditor))
                    {
                        _amountTextEditor = textEditor;
                        textEditor.TextChanged += (s, e) =>
                            RunCashierAction(
                                UpdateChangeFromEditor,
                                "updating the payment amount");
                    }
                }

                if (child.HasChildren)
                {
                    SetAmountEditorMaxLength(child, maxLength);
                }
            }
        }

        private decimal GetCurrentAmountPaid()
        {
            if (decimal.TryParse(
                _amountTextEditor?.Text,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out decimal typedAmount))
            {
                return Math.Max(
                    numAmountPaid.Minimum,
                    Math.Min(typedAmount, numAmountPaid.Maximum));
            }

            return numAmountPaid.Value;
        }

        // ==============================
        // LOGOUT
        // ==============================

        private void BtnLogout_Click(object? sender, EventArgs e)
        {
            DialogResult confirm = MessageBox.Show(
                "Are you sure you want to log out?",
                "POSync | Logout",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (confirm != DialogResult.Yes)
                return;

            // Clear cashier session
            CashierSession.Clear();

            // Clear local cart and product data
            _cart.Clear();
            _products.Clear();

            // Close POS form.
            // LoginForm will show again after ShowDialog returns.
            Close();
        }

        // ==============================
        // CART MODEL
        // ==============================

        private class CartItem
        {
            public string ProductId { get; set; } = string.Empty;

            public string ProductName { get; set; } = string.Empty;

            public decimal Price { get; set; }

            public int Quantity { get; set; }

            public decimal Subtotal => Price * Quantity;
        }

        private void POSForm_Load(object sender, EventArgs e)
        {
        }
    }
}
