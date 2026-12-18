using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace HKTMVisionMachine.UI
{
    public partial class SplashWindow : Window
    {
        public SplashWindow()
        {
            InitializeComponent();
            var logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Logo.png");
            if (File.Exists(logoPath))
            {
                LogoImage.Source = new BitmapImage(new Uri(logoPath, UriKind.Absolute));
            }
        }

        public void UpdateStatus(string message, int progress)
        {
            StatusText.Text = message;
            StartupProgress.Value = progress;
        }
    }
}
