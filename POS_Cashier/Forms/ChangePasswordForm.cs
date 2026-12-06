
using System;
using System.Drawing;
using System.Windows.Forms;
using POS_Cashier.Models;
using POS_Cashier.Services;

namespace POS_Cashier
{
    public partial class ChangePasswordForm : Form
    {
        private readonly PosApiService _apiService =
            new PosApiService();

        private TextBox txtCurrentPassword = new TextBox();
        private TextBox txtNewPassword = new TextBox();
        private TextBox txtConfirmPassword = new TextBox();
        private Button btnChangePassword = new Button();
        private Label lblStatus = new Label();

        public ChangePasswordForm()
        {
            BuildInterface();
        }

        private void BuildInterface()
        {
            Text = "POSync | Change Password";
            Size = new Size(500, 550);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(244, 247, 252);

            Label lblTitle = new Label
            {
                Text = "Change Your Password",
                Font = new Font("Segoe UI", 19, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 55),
                AutoSize = true,
                Location = new Point(75, 45)
            };

            Label lblInstruction = new Label
            {
                Text = "Create a new password to continue.",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(105, 90)
            };

            AddPasswordField("Current Password",
                ref txtCurrentPassword, 140);

            AddPasswordField("New Password",
                ref txtNewPassword, 220);

            AddPasswordField("Confirm New Password",
                ref txtConfirmPassword, 300);

            btnChangePassword = new Button
            {
                Text = "CHANGE PASSWORD",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Size = new Size(300, 42),
                Location = new Point(90, 380),
                BackColor = Color.FromArgb(20, 85, 184),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };

            btnChangePassword.FlatAppearance.BorderSize = 0;
            btnChangePassword.Click += BtnChangePassword_Click;

            lblStatus = new Label
            {
                Size = new Size(400, 45),
                Location = new Point(40, 430),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.Firebrick,
                Font = new Font("Segoe UI", 9)
            };

            Controls.Add(lblTitle);
            Controls.Add(lblInstruction);
            Controls.Add(btnChangePassword);
            Controls.Add(lblStatus);

            AcceptButton = btnChangePassword;
        }

        private void AddPasswordField(
            string label,
            ref TextBox textBox,
            int top)
        {
            Label lbl = new Label
            {
                Text = label,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(90, top),
                AutoSize = true
            };

            textBox = new TextBox
            {
                Font = new Font("Segoe UI", 11),
                Size = new Size(300, 30),
                Location = new Point(90, top + 25),
                UseSystemPasswordChar = true
            };

            Controls.Add(lbl);
            Controls.Add(textBox);
        }

        private async void BtnChangePassword_Click(
            object? sender, EventArgs e)
        {
            string current = txtCurrentPassword.Text;
            string newPassword = txtNewPassword.Text;
            string confirm = txtConfirmPassword.Text;

            if (string.IsNullOrWhiteSpace(current) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirm))
            {
                lblStatus.Text = "Please complete all fields.";
                return;
            }

            if (newPassword.Length < 8)
            {
                lblStatus.Text =
                    "New password must contain at least 8 characters.";
                return;
            }

            if (newPassword != confirm)
            {
                lblStatus.Text = "Passwords do not match.";
                return;
            }

            if (current == newPassword)
            {
                lblStatus.Text =
                    "New password must be different.";
                return;
            }

            if (string.IsNullOrWhiteSpace(CashierSession.Token))
            {
                MessageBox.Show("Please log in again.");
                Close();
                return;
            }

            try
            {
                btnChangePassword.Enabled = false;
                btnChangePassword.Text = "UPDATING...";

                string message = await _apiService.ChangePasswordAsync(
                    current,
                    newPassword,
                    CashierSession.Token
                );

                CashierSession.MustChangePassword = false;

                MessageBox.Show(
                    message,
                    "Success",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                lblStatus.Text = ex.Message;
            }
            finally
            {
                btnChangePassword.Enabled = true;
                btnChangePassword.Text = "CHANGE PASSWORD";
            }
        }

        private void ChangePasswordForm_Load(object sender, EventArgs e)
        {

        }
    }
}
