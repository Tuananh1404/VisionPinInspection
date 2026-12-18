using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Input;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.UI.Dialogs;
using HKTMVisionMachine.UI.Mvvm;

namespace HKTMVisionMachine.UI.ViewModels
{
    /// <summary>
    /// Trang VisionPro: mo anh tu thu muc, chay job check pin, sua tool ngay trong app va luu file .vpp.
    /// Singleton de job dang sua khong mat khi chuyen trang.
    /// </summary>
    public sealed class VisionProViewModel : ObservableObject
    {
        private const string Title = "Inspection";
        private const string JobFilter = "VisionPro job (*.vpp)|*.vpp|All files (*.*)|*.*";
        private const string ImageFilter = "Images|*.bmp;*.jpg;*.jpeg;*.png;*.tif;*.tiff|All files (*.*)|*.*";

        private readonly IVisionJobService _jobs;
        private readonly IDialogService _dialogs;

        private ImageFileItem _selectedImage;
        private bool _isEditing;
        private bool? _lastResultOk;
        private string _message = "Ready";
        private string _elapsedText = "-";

        public VisionProViewModel(IVisionJobService jobs, IDialogService dialogs)
        {
            _jobs = jobs;
            _dialogs = dialogs;

            Images = new ObservableCollection<ImageFileItem>();
            Parameters = new ObservableCollection<JobParameterItem>();
            ResultRows = new ObservableCollection<ResultRowItem>();

            NewJobCommand = new RelayCommand(NewJob);
            OpenJobCommand = new RelayCommand(OpenJob);
            SaveJobCommand = new RelayCommand(SaveJob);
            SaveJobAsCommand = new RelayCommand(SaveJobAs);
            OpenImageCommand = new RelayCommand(OpenImage);
            RunCommand = new RelayCommand(Run, () => SelectedImage != null);
            PreviousCommand = new RelayCommand(() => Move(-1), () => CanMove(-1));
            NextCommand = new RelayCommand(() => Move(1), () => CanMove(1));
        }

        public ICommand NewJobCommand { get; }
        public ICommand OpenJobCommand { get; }
        public ICommand SaveJobCommand { get; }
        public ICommand SaveJobAsCommand { get; }
        public ICommand OpenImageCommand { get; }
        public ICommand RunCommand { get; }
        public ICommand PreviousCommand { get; }
        public ICommand NextCommand { get; }

        public ObservableCollection<ImageFileItem> Images { get; }
        public ObservableCollection<JobParameterItem> Parameters { get; }
        public ObservableCollection<ResultRowItem> ResultRows { get; }

        /// <summary>Chon anh khac thi chay job ngay tren anh do.</summary>
        public ImageFileItem SelectedImage
        {
            get { return _selectedImage; }
            set
            {
                if (SetProperty(ref _selectedImage, value) && value != null)
                {
                    Run();
                }
            }
        }

        /// <summary>true = hien khung sua tool cua VisionPro, false = hien anh ket qua.</summary>
        public bool IsEditing
        {
            get { return _isEditing; }
            set
            {
                if (SetProperty(ref _isEditing, value) && !value)
                {
                    // vua sua tool xong: doc lai tham so va chay lai de thay ket qua moi
                    Refresh();
                }
            }
        }

        public bool? LastResultOk
        {
            get { return _lastResultOk; }
            private set
            {
                if (SetProperty(ref _lastResultOk, value))
                {
                    OnPropertyChanged(nameof(ResultText));
                }
            }
        }

        public string ResultText
        {
            get { return LastResultOk.HasValue ? (LastResultOk.Value ? "OK" : "NG") : "-"; }
        }

        public string Message
        {
            get { return _message; }
            private set { SetProperty(ref _message, value); }
        }

        public string ElapsedText
        {
            get { return _elapsedText; }
            private set { SetProperty(ref _elapsedText, value); }
        }

        public string JobText
        {
            get { return _jobs.JobPath ?? "New job (not saved)"; }
        }

        /// <summary>Trang goi khi mo: lan dau nap job va anh mac dinh.</summary>
        public void Open()
        {
            Message = _jobs.EnsureJob().Message;
            LoadParameters();
            if (Images.Count == 0)
            {
                LoadImages(_jobs.DefaultImageFolder, null);
            }
        }

        public object GetEditorView()
        {
            return _jobs.GetEditorView();
        }

        public object GetResultView()
        {
            return _jobs.GetResultView();
        }

        private void NewJob()
        {
            if (ConfirmReplace())
            {
                AfterJobChanged(_jobs.CreatePinJob());
            }
        }

        private void OpenJob()
        {
            string path = _dialogs.PickOpenFile(JobFilter, FolderOf(_jobs.JobPath ?? _jobs.DefaultJobPath));
            if (path != null && ConfirmReplace())
            {
                AfterJobChanged(_jobs.LoadJob(path));
            }
        }

        private void SaveJob()
        {
            Save(_jobs.JobPath ?? _jobs.DefaultJobPath, _jobs.JobPath == null);
        }

        private void SaveJobAs()
        {
            string path = _dialogs.PickSaveFile(JobFilter, _jobs.JobPath ?? _jobs.DefaultJobPath);
            if (path != null)
            {
                Save(path, false);
            }
        }

        private void Save(string path, bool askOverwrite)
        {
            // job moi luu vao file mac dinh: khong lang le ghi de job cu
            if (askOverwrite && File.Exists(path) && !_dialogs.Confirm(Title, "Replace the existing job file?\n" + path))
            {
                return;
            }

            OperationResult result = _jobs.SaveJob(path);
            Message = result.Message;
            OnPropertyChanged(nameof(JobText));
            if (!result.Succeeded)
            {
                _dialogs.ShowInfo(Title, result.Message);
            }
        }

        private bool ConfirmReplace()
        {
            return _dialogs.Confirm(Title, "Replace the current job? Changes that are not saved will be lost.");
        }

        private void AfterJobChanged(OperationResult result)
        {
            OnPropertyChanged(nameof(JobText));
            if (!result.Succeeded)
            {
                Message = result.Message;
                _dialogs.ShowInfo(Title, result.Message);
                return;
            }

            Refresh();
        }

        private void Refresh()
        {
            OnPropertyChanged(nameof(JobText));
            LoadParameters();
            if (SelectedImage != null)
            {
                Run();
            }
        }

        private void OpenImage()
        {
            string path = _dialogs.PickOpenFile(ImageFilter, SelectedImage == null ? null : FolderOf(SelectedImage.Path));
            if (path != null)
            {
                LoadImages(FolderOf(path), path);
            }
        }

        /// <summary>Nap ca thu muc de duyet bang Previous/Next.</summary>
        private void LoadImages(string folder, string selectedPath)
        {
            Images.Clear();
            foreach (string path in _jobs.ListImages(folder))
            {
                Images.Add(new ImageFileItem(path));
            }

            SelectedImage = Images.FirstOrDefault(x => string.Equals(x.Path, selectedPath, StringComparison.OrdinalIgnoreCase))
                ?? Images.FirstOrDefault();
            if (Images.Count == 0)
            {
                Message = "No image in " + folder;
            }
        }

        private bool CanMove(int step)
        {
            int index = Images.IndexOf(SelectedImage) + step;
            return SelectedImage != null && index >= 0 && index < Images.Count;
        }

        private void Move(int step)
        {
            SelectedImage = Images[Images.IndexOf(SelectedImage) + step];
        }

        private void Run()
        {
            VisionJobResult result = _jobs.Run(SelectedImage.Path);
            LastResultOk = result.IsOk;
            Message = SelectedImage.Name + ": " + result.Message;
            ElapsedText = result.ElapsedMilliseconds.ToString("0", CultureInfo.InvariantCulture) + " ms";

            ResultRows.Clear();
            foreach (VisionJobValue value in result.Outputs)
            {
                ResultRows.Add(new ResultRowItem(
                    "Output",
                    value.Name,
                    value.IsOk.HasValue ? (value.IsOk.Value ? "OK" : "NG") : string.Empty,
                    value.IsOk.HasValue ? string.Empty : value.Value.ToString("0.##", CultureInfo.InvariantCulture)));
            }
        }

        private void LoadParameters()
        {
            IReadOnlyList<VisionJobValue> values = _jobs.GetParameters();
            Parameters.Clear();
            foreach (VisionJobValue value in values)
            {
                Parameters.Add(new JobParameterItem(value.Name, value.Value, SetParameter));
            }
        }

        private bool SetParameter(string name, double value)
        {
            OperationResult result = _jobs.SetParameter(name, value);
            Message = result.Message;
            if (result.Succeeded && SelectedImage != null)
            {
                Run();
            }

            return result.Succeeded;
        }

        private static string FolderOf(string path)
        {
            return Path.GetDirectoryName(path);
        }
    }

    public sealed class ImageFileItem
    {
        public ImageFileItem(string path)
        {
            Path = path;
        }

        public string Path { get; }

        public string Name
        {
            get { return System.IO.Path.GetFileName(Path); }
        }
    }

    /// <summary>Mot tham so cua job sua duoc tren trang; nhap sai thi giu gia tri cu.</summary>
    public sealed class JobParameterItem : ObservableObject
    {
        private readonly Func<string, double, bool> _apply;
        private double _value;

        public JobParameterItem(string name, double value, Func<string, double, bool> apply)
        {
            Name = name;
            _value = value;
            _apply = apply;
        }

        public string Name { get; }

        public string Text
        {
            get { return _value.ToString("0.###", CultureInfo.InvariantCulture); }
            set
            {
                double number;
                if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
                    && number != _value
                    && _apply(Name, number))
                {
                    _value = number;
                }

                OnPropertyChanged();
            }
        }
    }
}
