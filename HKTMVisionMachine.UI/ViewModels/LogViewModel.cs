using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Windows.Input;
using HKTMVisionMachine.UI.Mvvm;
using HKTMVisionMachine.UI.Dialogs;

namespace HKTMVisionMachine.UI.ViewModels
{
    /// <summary>Trang lich su kiem tra. Van la du lieu mau, chua doc tu log that.</summary>
    public sealed class LogViewModel : ObservableObject
    {
        private static readonly string[][] SampleRows =
        {
            new[] { "08:42:16", "JEA-FPD", "LOT-240921-001", "OK", "Pass", "AUTO" },
            new[] { "08:41:58", "JEA-FPD", "LOT-240921-000", "NG", "Pin alignment out of tolerance", "AUTO" },
            new[] { "08:40:27", "JEA-FPD", "LOT-240921-999", "OK", "Pass", "AUTO" },
            new[] { "08:38:04", "JEA-FPD", "LOT-240921-998", "SYSTEM", "PLC trigger received", "SYSTEM" }
        };

        private readonly IDialogService _dialogs;
        private DateTime? _selectedDate = DateTime.Today;
        private string _resultFilter = "ALL";

        public LogViewModel(IDialogService dialogs)
        {
            _dialogs = dialogs;
            Entries = new ObservableCollection<LogRowItem>();
            ResultFilters = new[] { "ALL", "OK", "NG", "SYSTEM" };

            RefreshCommand = new RelayCommand(Load);
            ClearCommand = new RelayCommand(Clear);
            ExportCommand = new RelayCommand(Export);
            Load();
        }

        public ObservableCollection<LogRowItem> Entries { get; }
        public string[] ResultFilters { get; }

        public ICommand RefreshCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand ExportCommand { get; }

        public DateTime? SelectedDate
        {
            get { return _selectedDate; }
            set { SetProperty(ref _selectedDate, value); }
        }

        public string ResultFilter
        {
            get { return _resultFilter; }
            set { SetProperty(ref _resultFilter, value); }
        }

        public int Total
        {
            get { return Entries.Count; }
        }

        public int OkCount
        {
            get { return Entries.Count(e => e.Result == "OK"); }
        }

        public int NgCount
        {
            get { return Entries.Count(e => e.Result == "NG"); }
        }

        public string YieldText
        {
            get
            {
                int judged = OkCount + NgCount;
                return judged == 0 ? "0.0%" : (OkCount * 100.0 / judged).ToString("0.0") + "%";
            }
        }

        private void Load()
        {
            Entries.Clear();
            foreach (var row in SampleRows)
            {
                if (ResultFilter != "ALL" && row[3] != ResultFilter)
                {
                    continue;
                }

                Entries.Add(new LogRowItem
                {
                    Time = row[0],
                    Model = row[1],
                    Serial = row[2],
                    Result = row[3],
                    Defect = row[4],
                    Operator = row[5]
                });
            }

            RaiseSummary();
        }

        private void Clear()
        {
            Entries.Clear();
            RaiseSummary();
        }

        private void Export()
        {
            var builder = new StringBuilder("TIME,MODEL,SERIAL / LOT,RESULT,DEFECT / MESSAGE,OPERATOR\r\n");
            foreach (var entry in Entries)
            {
                builder.Append(Quote(entry.Time)).Append(',')
                    .Append(Quote(entry.Model)).Append(',')
                    .Append(Quote(entry.Serial)).Append(',')
                    .Append(Quote(entry.Result)).Append(',')
                    .Append(Quote(entry.Defect)).Append(',')
                    .Append(Quote(entry.Operator))
                    .AppendLine();
            }

            _dialogs.SaveTextFile(
                "CSV files (*.csv)|*.csv",
                "inspection-log-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv",
                builder.ToString());
        }

        private static string Quote(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }

        private void RaiseSummary()
        {
            OnPropertyChanged(nameof(Total));
            OnPropertyChanged(nameof(OkCount));
            OnPropertyChanged(nameof(NgCount));
            OnPropertyChanged(nameof(YieldText));
        }
    }

    public sealed class LogRowItem
    {
        public string Time { get; set; }
        public string Model { get; set; }
        public string Serial { get; set; }
        public string Result { get; set; }
        public string Defect { get; set; }
        public string Operator { get; set; }

        public bool IsNg
        {
            get { return Result == "NG"; }
        }
    }
}
