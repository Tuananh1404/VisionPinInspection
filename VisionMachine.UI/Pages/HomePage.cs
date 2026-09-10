using System.Drawing;
using System;
using System.Windows.Forms;

namespace VisionMachine.UI.Pages
{
    public class HomePage : UserControl
    {
        private PictureBox pictureImage;
        private Label lblResult;
        private Label lblMessage;
        private Label lblTotalCount;
        private Label lblOkCount;
        private Label lblNgCount;
        private Button btnStartAuto;
        private Button btnStopAuto;
        private int totalCount;
        private int okCount;
        private int ngCount;

        public HomePage()
        {
            InitializeLayout();
        }

        public event Action StartAutoRequested;
        public event Action StopAutoRequested;

        private void InitializeLayout()
        {
            BackColor = Color.FromArgb(242, 245, 248);

            var title = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(28, 22),
                Text = "Production Monitor"
            };

            var subtitle = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(31, 60),
                Text = "Main inspection screen"
            };

            var imagePanel = CreateCard(new Point(28, 96), new Size(760, 540));
            var imageTitle = CreateSectionTitle(new Point(18, 14), "Vision Image");
            pictureImage = new PictureBox
            {
                BackColor = Color.FromArgb(15, 23, 42),
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(18, 50),
                Size = new Size(724, 470),
                SizeMode = PictureBoxSizeMode.Zoom
            };

            var imagePlaceholder = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(275, 210),
                Text = "IMAGE AREA"
            };

            pictureImage.Controls.Add(imagePlaceholder);
            imagePanel.Controls.Add(imageTitle);
            imagePanel.Controls.Add(pictureImage);

            var commandPanel = CreateCard(new Point(812, 96), new Size(320, 540));
            commandPanel.Controls.Add(CreateSectionTitle(new Point(18, 14), "Operation"));

            var btnOk = CreateResultButton(new Point(20, 58), new Size(130, 70), "OK", Color.FromArgb(22, 163, 74));
            var btnNg = CreateResultButton(new Point(170, 58), new Size(130, 70), "NG", Color.FromArgb(220, 38, 38));
            var btnLog = CreateActionButton(new Point(20, 148), new Size(130, 44), "Log");
            var btnModel = CreateActionButton(new Point(170, 148), new Size(130, 44), "Model");
            var btnReset = CreateActionButton(new Point(20, 206), new Size(130, 44), "Reset");
            var btnSave = CreateActionButton(new Point(170, 206), new Size(130, 44), "Save Image");
            btnStartAuto = CreateActionButton(new Point(20, 258), new Size(130, 44), "Start Auto");
            btnStopAuto = CreateActionButton(new Point(170, 258), new Size(130, 44), "Stop Auto");
            btnStartAuto.Click += btnStartAuto_Click;
            btnStopAuto.Click += btnStopAuto_Click;

            commandPanel.Controls.Add(btnOk);
            commandPanel.Controls.Add(btnNg);
            commandPanel.Controls.Add(btnLog);
            commandPanel.Controls.Add(btnModel);
            commandPanel.Controls.Add(btnReset);
            commandPanel.Controls.Add(btnSave);
            commandPanel.Controls.Add(btnStartAuto);
            commandPanel.Controls.Add(btnStopAuto);

            lblResult = new Label
            {
                AutoSize = false,
                BackColor = Color.FromArgb(226, 232, 240),
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(20, 316),
                Size = new Size(280, 56),
                Text = "WAIT",
                TextAlign = ContentAlignment.MiddleCenter
            };

            commandPanel.Controls.Add(CreateStatusRow(new Point(20, 380), "Current Model", "MODEL-A"));
            commandPanel.Controls.Add(CreateStatusRow(new Point(20, 410), "Total Count", "0", out lblTotalCount));
            commandPanel.Controls.Add(CreateStatusRow(new Point(20, 440), "OK Count", "0", out lblOkCount));
            commandPanel.Controls.Add(CreateStatusRow(new Point(20, 470), "NG Count", "0", out lblNgCount));

            lblMessage = new Label
            {
                AutoSize = false,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(20, 502),
                Size = new Size(280, 18),
                Text = "Waiting for inspection",
                TextAlign = ContentAlignment.MiddleLeft
            };

            commandPanel.Controls.Add(lblResult);
            commandPanel.Controls.Add(lblMessage);

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(imagePanel);
            Controls.Add(commandPanel);
        }

        private Panel CreateCard(Point location, Size size)
        {
            return new Panel
            {
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Location = location,
                Size = size
            };
        }

        private Label CreateSectionTitle(Point location, string text)
        {
            return new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = location,
                Text = text
            };
        }

        private Button CreateResultButton(Point location, Size size, string text, Color color)
        {
            return new Button
            {
                BackColor = color,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = location,
                Size = size,
                Text = text,
                UseVisualStyleBackColor = false
            };
        }

        private Button CreateActionButton(Point location, Size size, string text)
        {
            return new Button
            {
                BackColor = Color.FromArgb(226, 232, 240),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = location,
                Size = size,
                Text = text,
                UseVisualStyleBackColor = false
            };
        }

        public void SetAutoState(bool isRunning, string message)
        {
            btnStartAuto.Enabled = !isRunning;
            btnStopAuto.Enabled = isRunning;
            lblMessage.Text = message;
        }

        public void UpdateInspection(Bitmap image, bool isOk, string message)
        {
            totalCount++;

            if (isOk)
            {
                okCount++;
            }
            else
            {
                ngCount++;
            }

            if (pictureImage.Image != null)
            {
                pictureImage.Image.Dispose();
            }

            pictureImage.Controls.Clear();
            pictureImage.Image = image == null ? null : new Bitmap(image);

            lblResult.Text = isOk ? "OK" : "NG";
            lblResult.BackColor = isOk ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
            lblResult.ForeColor = Color.White;
            lblMessage.Text = message;
            lblTotalCount.Text = totalCount.ToString();
            lblOkCount.Text = okCount.ToString();
            lblNgCount.Text = ngCount.ToString();
        }

        private void btnStartAuto_Click(object sender, System.EventArgs e)
        {
            if (StartAutoRequested != null)
            {
                StartAutoRequested();
            }
        }

        private void btnStopAuto_Click(object sender, System.EventArgs e)
        {
            if (StopAutoRequested != null)
            {
                StopAutoRequested();
            }
        }

        private Panel CreateStatusRow(Point location, string title, string value)
        {
            Label valueLabel;
            return CreateStatusRow(location, title, value, out valueLabel);
        }

        private Panel CreateStatusRow(Point location, string title, string value, out Label valueLabel)
        {
            var panel = new Panel
            {
                BackColor = Color.FromArgb(248, 250, 252),
                Location = location,
                Size = new Size(280, 30)
            };

            var titleLabel = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(8, 7),
                Text = title
            };

            valueLabel = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(190, 7),
                Text = value
            };

            panel.Controls.Add(titleLabel);
            panel.Controls.Add(valueLabel);
            return panel;
        }
    }
}
