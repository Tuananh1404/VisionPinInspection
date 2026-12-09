using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace VisionMachine.UI.Controls
{
    public sealed class MachineHeaderControl : UserControl
    {
        private static readonly Color HeaderColor = Color.FromArgb(17, 29, 36);
        private static readonly Color ButtonColor = Color.FromArgb(29, 45, 54);
        private static readonly Color StartColor = Color.FromArgb(35, 139, 88);

        public event EventHandler StartRequested;
        public event EventHandler StopRequested;
        public event EventHandler HomeRequested;
        public event EventHandler PlcRequested;
        public event EventHandler VisionRequested;
        public event EventHandler RobotRequested;
        public event EventHandler LogRequested;
        public event EventHandler ModelRequested;
        public event EventHandler SettingRequested;

        public MachineHeaderControl()
        {
            Dock = DockStyle.Top;
            Height = 108;
            BackColor = HeaderColor;
            BuildHeader();
        }

        private void BuildHeader()
        {
            var informationPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = HeaderColor,
                Padding = new Padding(12, 4, 12, 4)
            };

            var logo = new PictureBox
            {
                Dock = DockStyle.Left,
                Width = 42,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = HeaderColor
            };

            var logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "VisionMachine.ico");
            if (File.Exists(logoPath))
            {
                using (var icon = new Icon(logoPath, 32, 32))
                {
                    logo.Image = icon.ToBitmap();
                }
            }

            var title = CreateLabel(320, 11F, FontStyle.Bold, Color.FromArgb(235, 243, 242), "HKTM VISION MACHINE");
            var model = CreateLabel(220, 9F, FontStyle.Regular, Color.FromArgb(161, 190, 193), "MODEL: JEA-FPD");
            var status = new Label
            {
                Dock = DockStyle.Fill,
                BackColor = StartColor,
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = Color.Black,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "AUTO RUNNING"
            };
            var indicators = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 220,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = HeaderColor,
                Padding = new Padding(0, 4, 0, 4)
            };
            var indicatorColor = Color.FromArgb(151, 201, 167);
            indicators.Controls.Add(CreateIndicatorLabel("●", 20, 14F, indicatorColor));
            indicators.Controls.Add(CreateIndicatorLabel("GMES", 48, 8F, indicatorColor));
            indicators.Controls.Add(CreateIndicatorLabel("●", 20, 14F, indicatorColor));
            indicators.Controls.Add(CreateIndicatorLabel("PLC", 36, 8F, indicatorColor));
            indicators.Controls.Add(CreateIndicatorLabel("●", 20, 14F, indicatorColor));
            indicators.Controls.Add(CreateIndicatorLabel("CAM", 42, 8F, indicatorColor));

            informationPanel.Controls.Add(status);
            informationPanel.Controls.Add(indicators);
            informationPanel.Controls.Add(model);
            informationPanel.Controls.Add(title);
            informationPanel.Controls.Add(logo);

            var menuLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(8, 4, 8, 4),
                ColumnCount = 9,
                RowCount = 1
            };
            menuLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            for (var index = 0; index < 9; index++)
            {
                menuLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 11.1111F));
            }

            AddButton(menuLayout, 0, "▷  START", StartColor, (sender, args) => StartRequested?.Invoke(this, EventArgs.Empty));
            AddButton(menuLayout, 1, "■  STOP", ButtonColor, (sender, args) => StopRequested?.Invoke(this, EventArgs.Empty));
            AddButton(menuLayout, 2, "⌂  HOME", ButtonColor, (sender, args) => HomeRequested?.Invoke(this, EventArgs.Empty));
            AddButton(menuLayout, 3, "⚙  PLC", ButtonColor, (sender, args) => PlcRequested?.Invoke(this, EventArgs.Empty));
            AddButton(menuLayout, 4, "☝  ROBOT", ButtonColor, (sender, args) => RobotRequested?.Invoke(this, EventArgs.Empty));
            AddButton(menuLayout, 5, "△  INSPECTION", ButtonColor, (sender, args) => VisionRequested?.Invoke(this, EventArgs.Empty));
            AddButton(menuLayout, 6, "▰  LOG", ButtonColor, (sender, args) => LogRequested?.Invoke(this, EventArgs.Empty));
            AddButton(menuLayout, 7, "▤  STORE", ButtonColor, (sender, args) => ModelRequested?.Invoke(this, EventArgs.Empty));
            AddButton(menuLayout, 8, "⚙  SETTING", ButtonColor, (sender, args) => SettingRequested?.Invoke(this, EventArgs.Empty));

            Controls.Add(menuLayout);
            Controls.Add(informationPanel);
        }

        private static Label CreateLabel(int width, float fontSize, FontStyle fontStyle, Color foreColor, string text)
        {
            return new Label
            {
                Dock = DockStyle.Left,
                AutoSize = false,
                Width = width,
                Font = new Font("Segoe UI", fontSize, fontStyle),
                ForeColor = foreColor,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = text
            };
        }

        private static Label CreateIndicatorLabel(string text, int width, float fontSize, Color foreColor)
        {
            return new Label
            {
                AutoSize = false,
                Width = width,
                Height = 50,
                Font = new Font("Segoe UI", fontSize, FontStyle.Bold),
                ForeColor = foreColor,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = text,
                Margin = Padding.Empty
            };
        }

        private static void AddButton(TableLayoutPanel layout, int column, string text, Color backColor, EventHandler onClick)
        {
            var button = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                Margin = new Padding(1, 0, 1, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                UseVisualStyleBackColor = false,
                Tag = backColor
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += onClick;
            button.MouseEnter += Button_MouseEnter;
            button.MouseLeave += Button_MouseLeave;
            layout.Controls.Add(button, column, 0);
        }

        private static void Button_MouseEnter(object sender, EventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is Color normalColor)
            {
                button.BackColor = normalColor == StartColor ? Color.FromArgb(48, 166, 105) : Color.FromArgb(43, 75, 63);
            }
        }

        private static void Button_MouseLeave(object sender, EventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is Color normalColor)
            {
                button.BackColor = normalColor;
            }
        }
    }
}
