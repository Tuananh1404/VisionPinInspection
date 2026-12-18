using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HKTMVisionMachine.UI.Pages
{
    /// <summary>
    /// View cua VisionViewModel. Lenh camera di qua ViewModel; code-behind chi giu phan hien thi
    /// (zoom anh, doc toa do/mau pixel, luoi can chinh tren anh).
    /// </summary>
    public partial class VisionPage : UserControl
    {
        private const double MinZoom = 0.05;
        private const double MaxZoom = 20.0;
        private const double ZoomStep = 1.25;

        private double _zoom = 1.0;
        private bool _fitMode = true;

        public VisionPage()
        {
            InitializeComponent();
            GridColumns.Minimum = 1;
            GridColumns.Maximum = 20;
            GridColumns.Value = 4;
            GridRows.Minimum = 1;
            GridRows.Maximum = 20;
            GridRows.Value = 4;
            GridTolerance.Minimum = 1;
            GridTolerance.Maximum = 50;
            GridTolerance.Value = 5;
            ApplyOverlay();
        }

        // ---------- Anh ----------

        private void CameraImageView_TargetUpdated(object sender, DataTransferEventArgs e)
        {
            var source = CameraImageView.Source as BitmapSource;
            NoImageText.Visibility = source == null ? Visibility.Visible : Visibility.Collapsed;
            Overlay.ImagePixelWidth = source == null ? 0 : source.PixelWidth;
            Overlay.ImagePixelHeight = source == null ? 0 : source.PixelHeight;
            ApplyOverlay();

            if (_fitMode)
            {
                FitToView();
            }
            else
            {
                UpdateZoomText();
            }
        }

        private void CameraImageView_MouseMove(object sender, MouseEventArgs e)
        {
            var source = CameraImageView.Source as BitmapSource;
            if (source == null || source.Width <= 0 || source.Height <= 0)
            {
                return;
            }

            Point position = e.GetPosition(CameraImageView);
            int x = (int)(position.X * source.PixelWidth / source.Width);
            int y = (int)(position.Y * source.PixelHeight / source.Height);
            if (x < 0 || y < 0 || x >= source.PixelWidth || y >= source.PixelHeight)
            {
                return;
            }

            var pixel = new byte[4];
            try
            {
                var converted = new FormatConvertedBitmap(new CroppedBitmap(source, new Int32Rect(x, y, 1, 1)), PixelFormats.Bgra32, null, 0);
                converted.CopyPixels(pixel, 4, 0);
            }
            catch (ArgumentException)
            {
                PixelText.Text = string.Format("X:{0}  Y:{1}", x, y);
                return;
            }

            PixelText.Text = string.Format("X:{0}  Y:{1}   R:{2} G:{3} B:{4}", x, y, pixel[2], pixel[1], pixel[0]);
        }

        private void CameraImageView_MouseLeave(object sender, MouseEventArgs e)
        {
            PixelText.Text = string.Empty;
        }

        // ---------- Zoom ----------

        private void ViewerHost_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_fitMode)
            {
                FitToView();
            }
        }

        private void ZoomIn_Click(object sender, RoutedEventArgs e)
        {
            SetZoom(_zoom * ZoomStep);
        }

        private void ZoomOut_Click(object sender, RoutedEventArgs e)
        {
            SetZoom(_zoom / ZoomStep);
        }

        private void Fit_Click(object sender, RoutedEventArgs e)
        {
            FitToView();
        }

        private void ActualSize_Click(object sender, RoutedEventArgs e)
        {
            SetZoom(1.0);
        }

        private void ImageScroll_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (CameraImageView.Source == null)
            {
                return;
            }

            SetZoom(e.Delta > 0 ? _zoom * ZoomStep : _zoom / ZoomStep);
            e.Handled = true;
        }

        private void FitToView()
        {
            _fitMode = true;
            var source = CameraImageView.Source as BitmapSource;
            double width = ViewerHost.ActualWidth - 4;
            double height = ViewerHost.ActualHeight - 4;
            if (source != null && source.Width > 0 && source.Height > 0 && width > 0 && height > 0)
            {
                ApplyZoom(Math.Min(width / source.Width, height / source.Height));
            }

            UpdateZoomText();
        }

        private void SetZoom(double zoom)
        {
            _fitMode = false;
            ApplyZoom(zoom);
            UpdateZoomText();
        }

        private void ApplyZoom(double zoom)
        {
            _zoom = Math.Max(MinZoom, Math.Min(MaxZoom, zoom));
            ImageScale.ScaleX = _zoom;
            ImageScale.ScaleY = _zoom;
        }

        private void UpdateZoomText()
        {
            string percent = Math.Round(_zoom * 100) + "%";
            ZoomText.Text = _fitMode ? "Fit  " + percent : percent;
        }

        // ---------- Luoi can chinh ----------

        private void Overlay_Changed(object sender, EventArgs e)
        {
            ApplyOverlay();
        }

        private void Overlay_Changed(object sender, RoutedEventArgs e)
        {
            ApplyOverlay();
        }

        private void ApplyOverlay()
        {
            if (Overlay == null || ShowGridCheck == null || CameraImageView == null || GridColumns == null || GridRows == null || GridTolerance == null)
            {
                return;
            }

            Overlay.Columns = GridColumns.Value;
            Overlay.Rows = GridRows.Value;
            Overlay.TolerancePercent = GridTolerance.Value;
            Overlay.ShowGrid = ShowGridCheck.IsChecked == true && CameraImageView.Source != null;
            Overlay.InvalidateVisual();
        }
    }
}
