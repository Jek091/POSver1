using POS_Cashier.Forms;
using System;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Windows.Forms;
using POS_Cashier.Models;
using POS_Cashier.Services;

namespace POS_Cashier
{
    public partial class LoginForm : Form
    {
        private readonly PosApiService _apiService =
            new PosApiService();

        private TextBox txtUsername = new TextBox();
        private TextBox txtPassword = new TextBox();
        private Button btnLogin = new Button();
        private Label lblStatus = new Label();

        public LoginForm()
        {
            BuildLoginInterface();
        }

        private void BuildLoginInterface()
        {
            // FORM SETTINGS
            Text = "POSync | Cashier Login";
            Size = new Size(900, 620);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.FromArgb(244, 247, 252);

            // POSYNC LOGO
            string logoPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Images",
                "posync-logo.png"
            );

            PictureBox picLogo = new PictureBox
            {
                Size = new Size(220, 130),
                Location = new Point(340, 30),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };

            if (File.Exists(logoPath))
            {
                using (Image originalImage =
                    Image.FromFile(logoPath))
                {
                    picLogo.Image = new Bitmap(originalImage);
                }
            }
            else
            {
                MessageBox.Show(
                    "POSync logo was not found.\n\n" +
                    "Expected location:\n" + logoPath,
                    "Logo Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }



            // LOGIN PANEL
            Panel loginPanel = new Panel
            {
                Size = new Size(400, 330),
                Location = new Point(240, 165),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            // WELCOME LABEL
            Label lblWelcome = new Label
            {
                Text = "Welcome Back!",
                Font = new Font("Segoe UI", 19,
                    FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 55),
                AutoSize = true,
                Location = new Point(85, 25)
            };

            Label lblInstruction = new Label
            {
                Text = "Please log in to continue.",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(110, 65)
            };

            // USERNAME
            Label lblUsername = new Label
            {
                Text = "Username",
                Font = new Font("Segoe UI", 10,
                    FontStyle.Bold),
                AutoSize = true,
                Location = new Point(45, 105)
            };

            txtUsername = new TextBox
            {
                Font = new Font("Segoe UI", 11),
                Size = new Size(300, 30),
                Location = new Point(45, 130)
            };

            // PASSWORD
            Label lblPassword = new Label
            {
                Text = "Password",
                Font = new Font("Segoe UI", 10,
                    FontStyle.Bold),
                AutoSize = true,
                Location = new Point(45, 175)
            };

            txtPassword = new TextBox
            {
                Font = new Font("Segoe UI", 11),
                Size = new Size(236, 30),
                Location = new Point(45, 200),
                UseSystemPasswordChar = true
            };

            bool passwordVisible = false;
            Button btnTogglePassword = new Button
            {
                Text = "SHOW",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Size = new Size(72, 30),
                Location = new Point(289, 200),
                BackColor = Color.FromArgb(235, 243, 255),
                ForeColor = Color.FromArgb(20, 85, 184),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                AccessibleName = "Show password"
            };
            btnTogglePassword.FlatAppearance.BorderSize = 0;
            btnTogglePassword.Click += (s, e) =>
            {
                passwordVisible = !passwordVisible;
                txtPassword.UseSystemPasswordChar = !passwordVisible;
                btnTogglePassword.Text = passwordVisible ? "HIDE" : "SHOW";
                btnTogglePassword.AccessibleName = passwordVisible
                    ? "Hide password"
                    : "Show password";
                txtPassword.Focus();
                txtPassword.SelectionStart = txtPassword.TextLength;
            };

            // LOGIN BUTTON
            btnLogin = new Button
            {
                Text = "LOGIN",
                Font = new Font("Segoe UI", 11,
                    FontStyle.Bold),
                Size = new Size(300, 42),
                Location = new Point(45, 250),
                BackColor = Color.FromArgb(20, 85, 184),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };

            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Click += BtnLogin_Click;

            // STATUS MESSAGE
            lblStatus = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.Firebrick,
                AutoSize = false,
                Size = new Size(600, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point((ClientSize.Width - 600) / 2, 500)
            };

            // ADD CONTROLS
            loginPanel.Controls.Add(lblWelcome);
            loginPanel.Controls.Add(lblInstruction);
            loginPanel.Controls.Add(lblUsername);
            loginPanel.Controls.Add(txtUsername);
            loginPanel.Controls.Add(lblPassword);
            loginPanel.Controls.Add(txtPassword);
            loginPanel.Controls.Add(btnTogglePassword);
            loginPanel.Controls.Add(btnLogin);

            Controls.Add(picLogo);

            Controls.Add(loginPanel);
            Controls.Add(lblStatus);

            AcceptButton = btnLogin;
        }

        // LOGIN FUNCTION

        private async void BtnLogin_Click(
            object? sender,
            EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
            {
                lblStatus.ForeColor = Color.Firebrick;
                lblStatus.Text =
                    "Please enter your username and password.";
                return;
            }

            try
            {
                btnLogin.Enabled = false;
                btnLogin.Text = "LOGGING IN...";

                lblStatus.ForeColor = Color.Gray;
                lblStatus.Text = "Connecting to POSync API...";

                // LOGIN
                var result = await _apiService.LoginAsync(
                    username,
                    password
                );

                if (result == null ||
                    string.IsNullOrWhiteSpace(result.Token))
                {
                    lblStatus.ForeColor = Color.Firebrick;
                    lblStatus.Text = "Invalid login response.";
                    return;
                }

                // CASHIER ROLE VALIDATION
                if (!string.Equals(
                    result.Role,
                    "Cashier",
                    StringComparison.OrdinalIgnoreCase))
                {
                    lblStatus.ForeColor = Color.Firebrick;
                    lblStatus.Text =
                        "This application is for cashiers only.";
                    return;
                }

                // SAVE CASHIER SESSION
                CashierSession.Token = result.Token;
                CashierSession.UserId = result.UserId;
                CashierSession.FullName = result.FullName;
                CashierSession.Username = result.Username;
                CashierSession.Role = result.Role;
                CashierSession.MustChangePassword =
                    result.MustChangePassword;

                // REQUIRE PASSWORD CHANGE IF NECESSARY
                if (result.MustChangePassword)
                {
                    this.Hide();

                    using (ChangePasswordForm changeForm =
                        new ChangePasswordForm())
                    {
                        DialogResult passwordResult =
                            changeForm.ShowDialog();

                        if (passwordResult != DialogResult.OK)
                        {
                            CashierSession.Clear();

                            this.Show();

                            lblStatus.ForeColor = Color.Firebrick;
                            lblStatus.Text =
                                "Please change your password to continue.";

                            return;
                        }
                    }
                }

                // OPEN MAIN POS SCREEN
                lblStatus.ForeColor = Color.Green;
                lblStatus.Text = "Login successful!";

                this.Hide();

                using (POSForm posForm = new POSForm())
                {
                    posForm.ShowDialog();
                }

                // CLEAR SESSION AFTER POS CLOSES
                CashierSession.Clear();

                txtPassword.Clear();

                // RETURN TO LOGIN
                this.Show();

                lblStatus.ForeColor = Color.Gray;
                lblStatus.Text = "You have been logged out.";
            }
            catch (HttpRequestException)
            {
                this.Show();

                lblStatus.ForeColor = Color.Firebrick;
                lblStatus.Text =
                    "Cannot connect to POS_API. " +
                    "Please check if the API is running.";
            }
            catch (Exception ex)
            {
                this.Show();

                lblStatus.ForeColor = Color.Firebrick;
                lblStatus.Text = ex.Message;
            }
            finally
            {
                btnLogin.Enabled = true;
                btnLogin.Text = "LOGIN";
            }
        }


        private void LoginForm_Load(object sender, EventArgs e)
        {

        }
    }
}
