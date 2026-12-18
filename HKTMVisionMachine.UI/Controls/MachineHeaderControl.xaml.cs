using System;
using System.IO;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace HKTMVisionMachine.UI.Controls
{
    /// <summary>Header may. DataContext la MainViewModel (ke thua tu MainWindow).</summary>
    public partial class MachineHeaderControl : UserControl
    {
        public MachineHeaderControl()
        {
            InitializeComponent();
            LoadLogo();
        }

        private void LoadLogo()
        {
            var logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Logo.png");
            if (File.Exists(logoPath))
            {
                LogoImage.Source = new BitmapImage(new Uri(logoPath, UriKind.Absolute));
            }
        }
    }
}
