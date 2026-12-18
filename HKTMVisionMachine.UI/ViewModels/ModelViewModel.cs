using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.UI.Mvvm;
using HKTMVisionMachine.UI.Dialogs;
using HKTMVisionMachine.UI.State;

namespace HKTMVisionMachine.UI.ViewModels
{
    /// <summary>
    /// Chon model 1..4. Apply/Load gui lenh doi program (PW) sang Keyence qua IVisionService.ChangeModelAsync,
    /// voi so program cua model dang chon (mac dinh Model n = program n, sua duoc).
    /// </summary>
    public sealed class ModelViewModel : ObservableObject
    {
        private const string Title = "Model";

        private readonly IDialogService _dialogs;
        private readonly IVisionService _visionService;
        private string _selectedModel;
        private string _programNumber;
        private string _message;

        public ModelViewModel(IDialogService dialogs, IVisionService visionService, CurrentModelState currentModel)
        {
            _dialogs = dialogs;
            _visionService = visionService;
            CurrentModel = currentModel;
            Models = new ObservableCollection<string> { "Model 1", "Model 2", "Model 3", "Model 4" };

            ApplyCommand = new AsyncRelayCommand(ApplyAsync, null, OnError);

            SelectedModel = Models[0];
        }

        public ObservableCollection<string> Models { get; }

        /// <summary>Model dang chay, realtime.</summary>
        public CurrentModelState CurrentModel { get; }

        public ICommand ApplyCommand { get; }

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

        private void UpdateDetail()
        {
            // Model n -> program n (sua duoc o o "Keyence program")
            int number;
            string text = (SelectedModel ?? string.Empty).Replace("Model", string.Empty).Trim();
            ProgramNumber = int.TryParse(text, out number)
                ? number.ToString(CultureInfo.InvariantCulture)
                : "0";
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

            // CurrentModelState tu cap nhat qua IVisionService.ModelChanged
            Message = model + " applied (program " + program + ")";
        }

        private void OnError(Exception ex)
        {
            Message = "Error: " + ex.Message;
        }
    }
}
