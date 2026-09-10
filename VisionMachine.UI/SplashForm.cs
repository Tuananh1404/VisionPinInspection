using System.Drawing;
using System.Windows.Forms;

namespace VisionMachine.UI
{
    public class SplashForm : Form
    {
        private readonly Label _statusLabel;
        private readonly ProgressBar _progressBar;

        public SplashForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(560, 300);
            BackColor = Color.FromArgb(15, 23, 42);
            ShowInTaskbar = false;

            var title = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(42, 56),
                Text = "HKTM Vision Machine"
            };

            var subtitle = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(46, 104),
                Text = "Initializing industrial inspection system"
            };

            _statusLabel = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(226, 232, 240),
                Location = new Point(46, 176),
                Text = "Starting..."
            };

            _progressBar = new ProgressBar
            {
                Location = new Point(48, 210),
                Size = new Size(464, 18),
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };

            var version = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(46, 252),
                Text = "Version 1.0"
            };

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(_statusLabel);
            Controls.Add(_progressBar);
            Controls.Add(version);
        }

        public void UpdateStatus(string message, int progress)
        {
            _statusLabel.Text = message;
            _progressBar.Value = progress;
            Refresh();
        }
    }
}
