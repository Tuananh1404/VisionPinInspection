using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using HKTMVisionMachine.UI.ViewModels;

namespace HKTMVisionMachine.UI.Pages
{
    /// <summary>
    /// Gan control WinForms cua VisionPro vao trang. Control song lau hon trang (ViewModel la singleton),
    /// nen khi roi trang phai thao ra, neu khong WindowsFormsHost se huy chung.
    /// </summary>
    public partial class VisionProPage : UserControl
    {
        private VisionProViewModel _viewModel;

        public VisionProPage()
        {
            InitializeComponent();
        }

        private void Page_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (IsLoaded)
            {
                Detach();
                Attach();
            }
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            Attach();
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            Detach();
        }

        private void Attach()
        {
            var viewModel = DataContext as VisionProViewModel;
            if (viewModel == null || _viewModel != null)
            {
                return;
            }

            _viewModel = viewModel;
            _viewModel.PropertyChanged += ViewModel_PropertyChanged;

            // Nap VisionPro lan dau mat vai giay: de trang ve xong roi moi nap
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                if (_viewModel == null)
                {
                    return;
                }

                RunWithWaitCursor(() =>
                {
                    ResultHost.Child = (System.Windows.Forms.Control)_viewModel.GetResultView();
                    _viewModel.Open();
                    ShowCurrentView();
                });
            }));
        }

        private void Detach()
        {
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
                _viewModel = null;
            }

            ResultHost.Child = null;
            EditorHost.Child = null;
        }

        private void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(VisionProViewModel.IsEditing))
            {
                RunWithWaitCursor(ShowCurrentView);
            }
        }

        private void ShowCurrentView()
        {
            bool editing = _viewModel.IsEditing;
            if (editing && EditorHost.Child == null)
            {
                EditorHost.Child = (System.Windows.Forms.Control)_viewModel.GetEditorView();
            }

            EditorHost.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
            ResultHost.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
        }

        private static void RunWithWaitCursor(Action action)
        {
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                action();
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
        }

        /// <summary>Enter = ap dung tham so ngay, khong can bam ra ngoai.</summary>
        private void Parameter_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                ((TextBox)sender).GetBindingExpression(TextBox.TextProperty).UpdateSource();
            }
        }
    }
}
