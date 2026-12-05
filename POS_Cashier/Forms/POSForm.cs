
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

        private FlowLayoutPanel pnlProducts = new();
        private DataGridView dgvCart = new();
        private TextBox txtSearch = new();
        private TextBox txtAmountPaid = new();
        private ComboBox cmbPaymentMethod = new();

        private Label lblCashier = new();
        private Label lblTotal = new();
        private Label lblChange = new();
        private Label lblProductCount = new();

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
            Size = new Size(1250, 780);
            MinimumSize = new Size(1050, 650);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = backgroundColor;

            // ==============================
            // HEADER
            // ==============================

            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 75,
                BackColor = Color.White
            };

            Label lblTitle = new Label
            {
                Text = "POSync | Point of Sale",
                Font = new Font("Segoe UI", 19, FontStyle.Bold),
                ForeColor = primaryBlue,
                AutoSize = true,
                Location = new Point(25, 20)
            };

            lblCashier = new Label
            {
                Text = "Cashier: " +
                    (CashierSession.FullName ?? "Cashier"),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            // LOGOUT BUTTON
            btnLogout = new Button
            {
                Text = "LOGOUT",
                Size = new Size(100, 38),
                Location = new Point(1120, 18),
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            btnLogout.FlatAppearance.BorderSize = 0;

            btnLogout.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(190, 35, 50);

            btnLogout.Click += BtnLogout_Click;

            // RESPONSIVE HEADER POSITIONING
            header.Resize += (s, e) =>
            {
                btnLogout.Location = new Point(
                    header.ClientSize.Width - btnLogout.Width - 20,
                    18
                );

                lblCashier.Location = new Point(
                    btnLogout.Left - lblCashier.Width - 20,
                    27
                );
            };

            header.Controls.Add(lblTitle);
            header.Controls.Add(lblCashier);
            header.Controls.Add(btnLogout);

            // Set initial positions
            header.PerformLayout();

            // ==============================
            // MAIN CONTENT
            // ==============================

            Panel main = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(15)
            };

            // ==============================
            // LEFT SIDE: PRODUCTS
            // ==============================

            Panel productPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(15)
            };

            Label lblProducts = new Label
            {
                Text = "Available Products",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 55),
                Dock = DockStyle.Top,
                Height = 40
            };

            txtSearch = new TextBox
            {
                PlaceholderText = "Search products...",
                Font = new Font("Segoe UI", 11),
                Dock = DockStyle.Top,
                Height = 35
            };

            txtSearch.TextChanged += (s, e) => DisplayProducts();

            lblProductCount = new Label
            {
                Text = "Loading products...",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.Gray,
                Dock = DockStyle.Top,
                Height = 30,
                TextAlign = ContentAlignment.MiddleLeft
            };

            pnlProducts = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(5),
                BackColor = Color.White,
                WrapContents = true
            };

            productPanel.Controls.Add(pnlProducts);
            productPanel.Controls.Add(lblProductCount);
            productPanel.Controls.Add(txtSearch);
            productPanel.Controls.Add(lblProducts);

            // ==============================
            // RIGHT SIDE: CART AND PAYMENT
            // ==============================

            Panel cartPanel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 440,
                BackColor = Color.White,
                Padding = new Padding(15)
            };

            Label lblCartTitle = new Label
            {
                Text = "Shopping Cart",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 40
            };

            dgvCart = new DataGridView
            {
                Dock = DockStyle.Top,
                Height = 280,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                MultiSelect = false,
                SelectionMode =
                    DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode =
                    DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9)
            };

            dgvCart.Columns.Add("ProductId", "Product ID");
            dgvCart.Columns.Add("ProductName", "Product");
            dgvCart.Columns.Add("Price", "Price");
            dgvCart.Columns.Add("Quantity", "Qty");
            dgvCart.Columns.Add("Subtotal", "Subtotal");

            dgvCart.Columns["ProductId"]!.Visible = false;

            // REMOVE ITEM BUTTON
            Button btnRemove = new Button
            {
                Text = "Remove Selected Item",
                Dock = DockStyle.Top,
                Height = 35,
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            btnRemove.FlatAppearance.BorderSize = 0;
            btnRemove.Click += BtnRemove_Click;

            // EDIT QUANTITY BUTTON
            Button btnEditQuantity = new Button
            {
                Text = "Edit Quantity",
                Dock = DockStyle.Top,
                Height = 35,
                BackColor = primaryBlue,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            btnEditQuantity.FlatAppearance.BorderSize = 0;
            btnEditQuantity.Click += BtnEditQuantity_Click;

            // TOTAL
            lblTotal = new Label
            {
                Text = "Total: ₱0.00",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = primaryBlue,
                Dock = DockStyle.Top,
                Height = 50,
                TextAlign = ContentAlignment.MiddleRight
            };

            // PAYMENT METHOD
            Label lblPayment = new Label
            {
                Text = "Payment Method",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 25
            };

            cmbPaymentMethod = new ComboBox
            {
                Dock = DockStyle.Top,
                Font = new Font("Segoe UI", 11),
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            cmbPaymentMethod.Items.AddRange(
                new object[] { "Cash", "GCash", "Card" }
            );

            cmbPaymentMethod.SelectedIndex = 0;

            cmbPaymentMethod.SelectedIndexChanged +=
                (s, e) => UpdateChange();

            // AMOUNT PAID
            Label lblAmount = new Label
            {
                Text = "Amount Paid",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 25
            };

            txtAmountPaid = new TextBox
            {
                Dock = DockStyle.Top,
                Font = new Font("Segoe UI", 12),
                PlaceholderText = "Enter amount paid"
            };

            txtAmountPaid.TextChanged +=
                (s, e) => UpdateChange();

            // CHANGE
            lblChange = new Label
            {
                Text = "Change: ₱0.00",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 135, 84),
                Dock = DockStyle.Top,
                Height = 40,
                TextAlign = ContentAlignment.MiddleRight
            };

            // PROCESS TRANSACTION BUTTON
            btnProcess = new Button
            {
                Text = "PROCESS TRANSACTION",
                Dock = DockStyle.Top,
                Height = 50,
                BackColor = primaryBlue,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };

            btnProcess.FlatAppearance.BorderSize = 0;

            btnProcess.Click += async (s, e) =>
                await ProcessTransactionAsync();

            // ADD CONTROLS IN REVERSE ORDER
            // BECAUSE DOCK IS TOP

            cartPanel.Controls.Add(btnProcess);
            cartPanel.Controls.Add(lblChange);
            cartPanel.Controls.Add(txtAmountPaid);
            cartPanel.Controls.Add(lblAmount);
            cartPanel.Controls.Add(cmbPaymentMethod);
            cartPanel.Controls.Add(lblPayment);
            cartPanel.Controls.Add(lblTotal);
            cartPanel.Controls.Add(btnRemove);
            cartPanel.Controls.Add(btnEditQuantity);
            cartPanel.Controls.Add(dgvCart);
            cartPanel.Controls.Add(lblCartTitle);

            main.Controls.Add(productPanel);
            main.Controls.Add(cartPanel);

            Controls.Add(main);
            Controls.Add(header);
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
                    StringComparison.OrdinalIgnoreCase
                ))
                .ToList();

            lblProductCount.Text =
                $"Products found: {filteredProducts.Count}";

            foreach (var product in filteredProducts)
            {
                Panel card = new Panel
                {
                    Size = new Size(190, 150),
                    BackColor = backgroundColor,
                    Margin = new Padding(8),
                    Padding = new Padding(10)
                };

                Label name = new Label
                {
                    Text = product.ProductName,
                    Font = new Font("Segoe UI", 12, FontStyle.Bold),
                    ForeColor = primaryBlue,
                    Location = new Point(10, 10),
                    Size = new Size(165, 30)
                };

                Label price = new Label
                {
                    Text = $"₱{product.Price:N2}",
                    Font = new Font("Segoe UI", 12, FontStyle.Bold),
                    Location = new Point(10, 45),
                    AutoSize = true
                };

                Label stock = new Label
                {
                    Text = $"Stock: {product.AvailableQuantity}",
                    Font = new Font("Segoe UI", 9),
                    ForeColor = Color.Gray,
                    Location = new Point(10, 75),
                    AutoSize = true
                };

                Button btnAdd = new Button
                {
                    Text = "ADD TO CART",
                    Location = new Point(10, 105),
                    Size = new Size(165, 32),
                    BackColor = primaryBlue,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Enabled = product.AvailableQuantity > 0
                };

                btnAdd.FlatAppearance.BorderSize = 0;
                btnAdd.Click += (s, e) => AddToCart(product);

                card.Controls.Add(name);
                card.Controls.Add(price);
                card.Controls.Add(stock);
                card.Controls.Add(btnAdd);

                pnlProducts.Controls.Add(card);
            }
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
                    MessageBox.Show("Not enough stock available.");
                    return;
                }

                existing.Quantity++;
            }
            else
            {
                if (product.AvailableQuantity <= 0)
                {
                    MessageBox.Show("This product is out of stock.");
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
                MessageBox.Show("Please select an item to remove.");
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
                MessageBox.Show("Please select an item to edit.");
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
                MessageBox.Show(
                    "The selected cart item could not be found."
                );
                return;
            }

            CashierProduct? product = _products.FirstOrDefault(
                x => x.ProductId == productId
            );

            if (product == null)
            {
                MessageBox.Show(
                    "Product information could not be found. Please reload the products."
                );
                return;
            }

            if (product.AvailableQuantity <= 0)
            {
                MessageBox.Show(
                    "This product is currently out of stock."
                );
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

            decimal total = _cart.Sum(x => x.Subtotal);

            lblTotal.Text = $"Total: ₱{total:N2}";

            UpdateChange();
        }

        // ==============================
        // PAYMENT
        // ==============================

        private void UpdateChange()
        {
            decimal total = _cart.Sum(x => x.Subtotal);

            string paymentMethod =
                cmbPaymentMethod.SelectedItem?.ToString() ?? "Cash";

            if (paymentMethod == "Cash")
            {
                txtAmountPaid.ReadOnly = false;

                if (!TryParsePaymentAmount(
                    txtAmountPaid.Text,
                    out decimal amountPaid
                ))
                {
                    amountPaid = 0m;
                }

                decimal change = amountPaid - total;

                lblChange.Text = change >= 0
                    ? $"Change: ₱{change:N2}"
                    : $"Remaining: ₱{Math.Abs(change):N2}";
            }
            else
            {
                txtAmountPaid.ReadOnly = true;

                txtAmountPaid.Text = total.ToString(
                    "0.00",
                    CultureInfo.InvariantCulture
                );

                lblChange.Text = "Change: ₱0.00";
            }
        }

        private static bool TryParsePaymentAmount(
            string value,
            out decimal amount
        )
        {
            return decimal.TryParse(
                       value,
                       NumberStyles.Number,
                       CultureInfo.CurrentCulture,
                       out amount
                   )
                   ||
                   decimal.TryParse(
                       value,
                       NumberStyles.Number,
                       CultureInfo.InvariantCulture,
                       out amount
                   );
        }

        // ==============================
        // PROCESS TRANSACTION
        // ==============================

        private async Task ProcessTransactionAsync()
        {
            if (_cart.Count == 0)
            {
                MessageBox.Show("Your shopping cart is empty.");
                return;
            }

            decimal total = _cart.Sum(x => x.Subtotal);

            string paymentMethod =
                cmbPaymentMethod.SelectedItem?.ToString() ?? "Cash";

            decimal amountPaid;

            if (paymentMethod == "Cash")
            {
                if (!TryParsePaymentAmount(
                    txtAmountPaid.Text,
                    out amountPaid
                ) || amountPaid <= 0)
                {
                    MessageBox.Show(
                        "Please enter a valid payment amount."
                    );

                    txtAmountPaid.Focus();
                    return;
                }

                if (amountPaid < total)
                {
                    MessageBox.Show(
                        "Insufficient payment amount."
                    );

                    txtAmountPaid.Focus();
                    return;
                }
            }
            else
            {
                amountPaid = total;

                txtAmountPaid.Text = total.ToString(
                    "0.00",
                    CultureInfo.InvariantCulture
                );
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
                txtAmountPaid.Clear();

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
            string receipt =
                "             POSync\n" +
                "          SALES RECEIPT\n" +
                "--------------------------------\n" +
                $"Transaction: {result.TransactionNumber}\n" +
                $"Cashier: {CashierSession.FullName}\n" +
                $"Date: {result.TransactionDate:yyyy-MM-dd HH:mm:ss}\n" +
                "--------------------------------\n" +
                $"TOTAL: ₱{result.TotalAmount:N2}\n" +
                $"Payment: {result.PaymentMethod}\n" +
                $"Amount Paid: ₱{result.AmountPaid:N2}\n" +
                $"Change: ₱{result.Change:N2}\n" +
                "--------------------------------\n" +
                "       THANK YOU!\n" +
                "       COME AGAIN!";

            MessageBox.Show(
                receipt,
                "Transaction Successful",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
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
