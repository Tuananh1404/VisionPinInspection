using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using HVisionMachine.Application.Interfaces;
using VisionMachine.UI.Mvvm;
using VisionMachine.UI.Services;

namespace VisionMachine.UI.ViewModels
{
    /// <summary>
    /// Kho model. Danh sach model van la du lieu mau, nhung Apply/Load gui that lenh doi program (PW)
    /// sang Keyence qua IVisionService.ChangeModelAsync, voi so program cua model dang chon.
    /// </summary>
    public sealed class ModelViewModel : ObservableObject
    {
        private const string Title = "Model Store";

        /// <summary>So program Keyence mac dinh cho tung model mau; sua o o "Keyence program" neu khac.</summary>
        private static readonly Dictionary<string, int> DefaultPrograms = new Dictionary<string, int>
        {
            { "JEA-FPD", 0 },
            { "JEA-STD", 1 },
            { "JEA-LARGE", 2 },
            { "JEA-DEBUG", 3 }
        };

        // giu model dang chay giua cac lan mo trang (ViewModel trang duoc tao moi moi lan)
        private static string _currentModel = "JEA-FPD";
        private static string _currentProgram = "0";

        private readonly IDialogService _dialogs;
        private readonly IVisionService _visionService;
        private string _selectedModel;
        private string _revision;
        private string _camera;
        private string _description;
        private string _programNumber;
        private string _message;

        public ModelViewModel(IDialogService dialogs, IVisionService visionService)
        {
            _dialogs = dialogs;
            _visionService = visionService;
            Models = new ObservableCollection<string> { "JEA-FPD", "JEA-STD", "JEA-LARGE", "JEA-DEBUG" };

            LoadCommand = new AsyncRelayCommand(ApplyAsync, null, OnError);
            ApplyCommand = new AsyncRelayCommand(ApplyAsync, null, OnError);
            RefreshCommand = new RelayCommand(Refresh);
            ImportCommand = new RelayCommand(() => _dialogs.ShowInfo(Title, "Import model from folder / database is not implemented yet."));
            DeleteCommand = new RelayCommand(Delete);

            SelectedModel = Models[0];
        }

        public ObservableCollection<string> Models { get; }

        public ICommand LoadCommand { get; }
        public ICommand ApplyCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand ImportCommand { get; }
        public ICommand DeleteCommand { get; }

        public string SelectedModel
        {
            get { return _selectedModel; }
            set
            {
                if (SetProperty(ref _selectedModel, value))
                {
                    UpdateDetail();
                }
            }
        }

        public string CurrentModelText
        {
            get { return "Current model: " + _currentModel + "  (program " + _currentProgram + ")"; }
        }

        /// <summary>So program Keyence se gui khi Apply (lenh PW).</summary>
        public string ProgramNumber
        {
            get { return _programNumber; }
            set { SetProperty(ref _programNumber, value); }
        }

        public string Message
        {
            get { return _message; }
            private set { SetProperty(ref _message, value); }
        }

        public string Revision
        {
            get { return _revision; }
            private set { SetProperty(ref _revision, value); }
        }

        public string Camera
        {
            get { return _camera; }
            private set { SetProperty(ref _camera, value); }
        }

        public string Description
        {
            get { return _description; }
            private set { SetProperty(ref _description, value); }
        }

        public string UpdatedText
        {
            get { return DateTime.Today.ToString("yyyy-MM-dd"); }
        }

        private void UpdateDetail()
        {
            string modelName = SelectedModel ?? "JEA-FPD";
            int program;
            ProgramNumber = DefaultPrograms.TryGetValue(modelName, out program)
                ? program.ToString(CultureInfo.InvariantCulture)
                : "0";

            switch (modelName)
            {
                case "JEA-FPD":
                    Description = "JEA-FPD: Standard model for FPD inspection with default calibration and teaching points.";
                    Revision = "V2.4";
                    Camera = "MV-CA050-11GM";
                    break;
                case "JEA-STD":
                    Description = "JEA-STD: Standard production model for general part inspection.";
                    Revision = "V1.8";
                    Camera = "MV-CA050-11GM";
                    break;
                case "JEA-LARGE":
                    Description = "JEA-LARGE: Large format model for extra-wide panel inspection.";
                    Revision = "V3.1";
                    Camera = "MV-CA100-11GM";
                    break;
                case "JEA-DEBUG":
                    Description = "JEA-DEBUG: Debug model with extra tolerances for setup and calibration.";
                    Revision = "V0.9";
                    Camera = "MV-CA050-11GM";
                    break;
                default:
                    Description = "Custom model configured for this machine.";
                    Revision = "V1.0";
                    Camera = "Custom camera";
                    break;
            }
        }

        private void SetCurrent(string model, string program)
        {
            _currentModel = model;
            _currentProgram = program;
            OnPropertyChanged(nameof(CurrentModelText));
        }

        /// <summary>Gui lenh doi program sang Keyence; chi doi model hien tai khi cam bien xac nhan.</summary>
        private async Task ApplyAsync()
        {
            if (string.IsNullOrEmpty(SelectedModel))
            {
                _dialogs.ShowInfo(Title, "Please select a model first.");
                return;
            }

            string model = SelectedModel;
            int number;
            if (!int.TryParse((ProgramNumber ?? string.Empty).Trim(), out number) || number < 0)
            {
                Message = "Keyence program must be a number (0, 1, 2...)";
                return;
            }

            string program = number.ToString(CultureInfo.InvariantCulture);
            Message = "Changing Keyence program to " + program + "...";
            bool changed = await _visionService.ChangeModelAsync(program);
            if (!changed)
            {
                Message = "Model change failed (see log)";
                _dialogs.ShowInfo(Title, "Could not change the Keyence program to " + program
                    + " for model '" + model + "'.\nCheck the camera connection and that the sensor is in Run mode.");
                return;
            }

            SetCurrent(model, program);
            Message = "Model '" + model + "' applied (program " + program + ")";
        }

        private void OnError(Exception ex)
        {
            Message = "Error: " + ex.Message;
        }

        private void Refresh()
        {
            UpdateDetail();
            _dialogs.ShowInfo(Title, "Model list refreshed.");
        }

        private void Delete()
        {
            if (string.IsNullOrEmpty(SelectedModel))
            {
                _dialogs.ShowInfo(Title, "Please select a model to delete.");
                return;
            }

            if (_dialogs.Confirm(Title, "Delete model '" + SelectedModel + "'?"))
            {
                _dialogs.ShowInfo(Title, "Model '" + SelectedModel + "' deleted.");
            }
        }
    }
}
