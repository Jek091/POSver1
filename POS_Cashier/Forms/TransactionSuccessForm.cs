
using System;
using System.Drawing;
using System.Windows.Forms;
using POS_Cashier.Models;

namespace POS_Cashier.Forms
{
    public partial class TransactionSuccessForm : Form
    {
        private readonly Color primaryBlue = Color.FromArgb(20, 85, 184);
        private readonly Color backgroundColor = Color.FromArgb(244, 247, 252);
        private readonly Color textColor = Color.FromArgb(40, 50, 65);

        public TransactionSuccessForm(TransactionApiResponse result)
        {
            BuildInterface(result);
        }

        private void BuildInterface(TransactionApiResponse result)
        {
            Text = "Transaction Successful";
            Size = new Size(640, 700);
            MinimumSize = new Size(640, 700);
            MaximumSize = new Size(640, 700);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = backgroundColor;
            Font = new Font("Segoe UI", 10F);

            Panel mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18),
                BackColor = backgroundColor
            };

            Controls.Add(mainPanel);

            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(24)
            };

            mainPanel.Controls.Add(card);

            Label lblCheck = new Label
            {
                Text = "✓",
                Font = new Font("Segoe UI", 38F, FontStyle.Bold),
                ForeColor = Color.FromArgb(35, 160, 100),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 65
            };

            Label lblTitle = new Label
            {
                Text = "Transaction Successful!",
                Font = new Font("Segoe UI", 19F, FontStyle.Bold),
                ForeColor = primaryBlue,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 42
            };

            Label lblSubtitle = new Label
            {
                Text = "Your sale has been completed successfully.",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.Gray,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 32
            };

            Panel separator = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = Color.FromArgb(225, 230, 238),
                Margin = new Padding(0, 12, 0, 12)
            };

            Panel detailsPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 280,
                Padding = new Padding(5, 12, 5, 5)
            };

            AddDetail(detailsPanel, "Transaction Number",
     result.TransactionNumber ?? "N/A", 0);

            AddDetail(detailsPanel, "Date",
                Convert.ToDateTime(result.TransactionDate)
                    .ToString("MMM dd, yyyy  hh:mm tt"), 38);

            AddDetail(detailsPanel, "Cashier",
                CashierSession.FullName ?? "Cashier", 76);

            AddDetail(detailsPanel, "Payment Method",
     result.PaymentMethod ?? "N/A", 114);

            AddDetail(detailsPanel, "Amount Paid",
                $"₱{Convert.ToDecimal(result.AmountPaid):N2}", 152);

            AddDetail(detailsPanel, "VAT (12%)",
                $"₱{Convert.ToDecimal(result.VatAmount):N2}", 190);

            AddDetail(detailsPanel, "Change",
                $"₱{Convert.ToDecimal(result.Change):N2}", 228);

            Panel totalPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = Color.FromArgb(234, 242, 255),
                Padding = new Padding(15)
            };

            Label lblTotalCaption = new Label
            {
                Text = "TOTAL AMOUNT",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.Gray,
                Dock = DockStyle.Left,
                Width = 165,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Label lblTotal = new Label
            {
                Text = $"₱{Convert.ToDecimal(result.TotalAmount):N2}",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = primaryBlue,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight
            };

            totalPanel.Controls.Add(lblTotal);
            totalPanel.Controls.Add(lblTotalCaption);

            Button btnDone = new Button
            {
                Text = "DONE",
                Dock = DockStyle.Bottom,
                Height = 48,
                BackColor = primaryBlue,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };

            btnDone.FlatAppearance.BorderSize = 0;
            btnDone.Click += (s, e) =>
            {
                DialogResult = DialogResult.OK;
                Close();
            };

            card.Controls.Add(btnDone);
            card.Controls.Add(totalPanel);
            card.Controls.Add(detailsPanel);
            card.Controls.Add(separator);
            card.Controls.Add(lblSubtitle);
            card.Controls.Add(lblTitle);
            card.Controls.Add(lblCheck);
        }

        private void AddDetail(
            Panel panel,
            string caption,
            string value,
            int top)
        {
            Label lblCaption = new Label
            {
                Text = caption,
                Location = new Point(5, top),
                Size = new Size(165, 34),
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.Gray,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Label lblValue = new Label
            {
                Text = value,
                Location = new Point(175, top),
                Size = new Size(340, 34),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = textColor,
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true
            };

            void ResizeValueLabel()
            {
                lblValue.Width = Math.Max(
                    0,
                    panel.ClientSize.Width - lblValue.Left - 5);
            }

            panel.Resize += (s, e) => ResizeValueLabel();
            panel.Controls.Add(lblCaption);
            panel.Controls.Add(lblValue);
            ResizeValueLabel();
        }
    }
}
