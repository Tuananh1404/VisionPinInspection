using System;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using HKTMVisionMachine.UI.ViewModels;

namespace HKTMVisionMachine.UI.Pages
{
    /// <summary>View cua HomeViewModel. Code-behind chi xu ly hien thi: zoom anh va tu cuon log.</summary>
    public partial class HomePage : UserControl
    {
        private const double MinZoom = 0.05;
        private const double MaxZoom = 20.0;
        private const double ZoomStep = 1.25;

        private HomeViewModel _viewModel;
        private double _zoom = 1.0;
        private bool _fitMode = true;

        public HomePage()
        {
            InitializeComponent();
            Unloaded += (s, e) => Detach();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            Detach();
            _viewModel = e.NewValue as HomeViewModel;
            if (_viewModel != null)
            {
                _viewModel.LogLines.CollectionChanged += LogLines_CollectionChanged;
                ScrollLogToEnd();
            }
        }

        private void Detach()
        {
            if (_viewModel != null)
            {
                _viewModel.LogLines.CollectionChanged -= LogLines_CollectionChanged;
            }
        }

        // ---------- Log ----------

        private void LogLines_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Add && _viewModel != null && _viewModel.AutoScroll)
            {
                ScrollLogToEnd();
            }
        }

        private void ScrollLogToEnd()
        {
            if (LogList.Items.Count > 0)
            {
                LogList.ScrollIntoView(LogList.Items[LogList.Items.Count - 1]);
            }
        }

        // ---------- Zoom anh ----------

        private void InspectionImageView_TargetUpdated(object sender, DataTransferEventArgs e)
        {
            if (_fitMode)
            {
                FitToView();
            }
            else
            {
                UpdateZoomText();
            }
        }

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
            if (InspectionImageView.Source == null)
            {
                return;
            }

            SetZoom(e.Delta > 0 ? _zoom * ZoomStep : _zoom / ZoomStep);
            e.Handled = true;
        }

        private void FitToView()
        {
            var source = InspectionImageView.Source as BitmapSource;
            double width = ViewerHost.ActualWidth - 4;
            double height = ViewerHost.ActualHeight - 4;
            if (source == null || source.Width <= 0 || source.Height <= 0 || width <= 0 || height <= 0)
            {
                _fitMode = true;
                UpdateZoomText();
                return;
            }

            ApplyZoom(Math.Min(width / source.Width, height / source.Height));
            _fitMode = true;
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
    }
}
