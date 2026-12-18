using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Application.Options;
using HKTMVisionMachine.UI.Mvvm;

namespace HKTMVisionMachine.UI.ViewModels
{
    /// <summary>
    /// Theo doi chu ky Auto theo thoi gian thuc: so do handshake tung buoc, cycle time, tact time.
    /// Singleton, nghe IAutoRunService tu luc mo app nen van ghi lai khi dang o trang khac.
    /// Cycle time = PLC trigger ON -> PC bat Complete. Tact time = khoang cach giua 2 lan trigger ON lien tiep.
    /// </summary>
    public sealed class CycleViewModel : ObservableObject
    {
        private const int MaxHistory = 200;
        private const int ChartBars = 60;
        private const double ChartHeight = 140;

        private CycleRecordItem _current;
        private DateTime? _lastTriggerTime;
        private int _cycleCount;
        private string _targetTactText = "3000";
        private string _lastTactText = "-";
        private string _lastCycleText = "-";
        private string _avgTactText = "-";
        private string _minMaxText = "-";
        private string _uphText = "-";
        private string _stateText = "Waiting for Auto start";

        public CycleViewModel(IAutoRunService autoRun, PlcSignalMap signals)
        {
            Steps = new ObservableCollection<CycleStepNode>
            {
                new CycleStepNode(CycleStep.TriggerOn, "PLC trigger", signals.TriggerCapture, false, StepDirection.PlcToPc),
                new CycleStepNode(CycleStep.AckSent, "Vision ack", signals.VisionTriggerAck, true, StepDirection.PcToPlc),
                new CycleStepNode(CycleStep.TriggerOff, "Trigger OFF", signals.TriggerCapture + " = 0", true, StepDirection.PlcToPc),
                new CycleStepNode(CycleStep.Inspected, "Inspection", "Keyence", true, StepDirection.PcToDevice),
                new CycleStepNode(CycleStep.ResultWritten, "Write result", signals.Result, true, StepDirection.PcToPlc),
                new CycleStepNode(CycleStep.PlcConfirmed, "PLC confirm", signals.PlcConfirm, true, StepDirection.PlcToPc),
                new CycleStepNode(CycleStep.Complete, "Complete", signals.TriggerComplete, true, StepDirection.PcToPlc)
            };
            if (string.IsNullOrWhiteSpace(signals.PlcConfirm))
            {
                // khong cau hinh PlcConfirm: PC bat Complete ngay sau Result, khong co buoc confirm
                Steps.Remove(Steps.First(s => s.Step == CycleStep.PlcConfirmed));
            }

            ModelSteps = new ObservableCollection<CycleStepNode>
            {
                new CycleStepNode(CycleStep.ModelLoadOn, "Load model", signals.LoadModel, false, StepDirection.PlcToPc),
                new CycleStepNode(CycleStep.ModelRead, "Read model no.", signals.ModelNumber, true, StepDirection.PlcToPc),
                new CycleStepNode(CycleStep.ModelChanged, "Change program", "Keyence PW", true, StepDirection.PcToDevice),
                new CycleStepNode(CycleStep.ModelComplete, "Load complete", signals.LoadModelComplete, true, StepDirection.PcToPlc),
                new CycleStepNode(CycleStep.ModelLoadOff, "Load OFF", signals.LoadModel + " = 0", true, StepDirection.PlcToPc)
            };
            History = new ObservableCollection<CycleRecordItem>();
            Bars = new ObservableCollection<TactBarItem>();

            ClearCommand = new RelayCommand(Clear);

            autoRun.CycleStepChanged += e => OnUiThread(() => OnStep(e));
        }

        public ObservableCollection<CycleStepNode> Steps { get; }

        /// <summary>Handshake doi model: PLC LoadModel -> doc D3100 -> PW -> LoadModelComplete.</summary>
        public ObservableCollection<CycleStepNode> ModelSteps { get; }
        public ObservableCollection<CycleRecordItem> History { get; }
        public ObservableCollection<TactBarItem> Bars { get; }
        public ICommand ClearCommand { get; }

        public double ChartMaxHeight
        {
            get { return ChartHeight; }
        }

        public int CycleCount
        {
            get { return _cycleCount; }
            private set { SetProperty(ref _cycleCount, value); }
        }

        /// <summary>Tact time muc tieu (ms); cot vuot muc nay to mau do.</summary>
        public string TargetTactText
        {
            get { return _targetTactText; }
            set
            {
                if (SetProperty(ref _targetTactText, value))
                {
                    RebuildBars();
                }
            }
        }

        public string LastTactText
        {
            get { return _lastTactText; }
            private set { SetProperty(ref _lastTactText, value); }
        }

        public string LastCycleText
        {
            get { return _lastCycleText; }
            private set { SetProperty(ref _lastCycleText, value); }
        }

        public string AvgTactText
        {
            get { return _avgTactText; }
            private set { SetProperty(ref _avgTactText, value); }
        }

        public string MinMaxText
        {
            get { return _minMaxText; }
            private set { SetProperty(ref _minMaxText, value); }
        }

        public string UphText
        {
            get { return _uphText; }
            private set { SetProperty(ref _uphText, value); }
        }

        public string StateText
        {
            get { return _stateText; }
            private set { SetProperty(ref _stateText, value); }
        }

        private void OnModelStep(CycleStepEvent e)
        {
            if (e.Step == CycleStep.ModelLoadOn)
            {
                _modelStart = e.Time;
                foreach (CycleStepNode n in ModelSteps)
                {
                    n.Reset();
                }
            }

            double elapsed = _modelStart.HasValue ? (e.Time - _modelStart.Value).TotalMilliseconds : 0;

            if (e.Step == CycleStep.ModelError)
            {
                foreach (CycleStepNode n in ModelSteps.Where(s => s.State == "Active"))
                {
                    n.Fail();
                }

                StateText = "Model change failed: " + e.Detail;
                return;
            }

            CycleStepNode node = ModelSteps.FirstOrDefault(s => s.Step == e.Step);
            if (node == null)
            {
                return;
            }

            node.Done(elapsed, null);
            int next = ModelSteps.IndexOf(node) + 1;
            if (next < ModelSteps.Count)
            {
                ModelSteps[next].Activate();
            }

            StateText = e.Step == CycleStep.ModelRead
                ? "Model change: program " + e.Detail
                : "Model change: " + node.Title;
        }

        private static bool IsModelStep(CycleStep step)
        {
            return step == CycleStep.ModelLoadOn || step == CycleStep.ModelRead || step == CycleStep.ModelChanged
                || step == CycleStep.ModelComplete || step == CycleStep.ModelLoadOff || step == CycleStep.ModelError;
        }

        private DateTime? _modelStart;

        private void OnStep(CycleStepEvent e)
        {
            if (IsModelStep(e.Step))
            {
                OnModelStep(e);
                return;
            }

            if (e.Step == CycleStep.TriggerOn)
            {
                StartCycle(e.Time);
            }

            if (_current == null)
            {
                return;
            }

            double elapsed = (e.Time - _current.StartTime).TotalMilliseconds;
            CycleStepNode node = Steps.FirstOrDefault(s => s.Step == e.Step);

            switch (e.Step)
            {
                case CycleStep.AckSent:
                    _current.AckMs = elapsed;
                    break;
                case CycleStep.Inspected:
                    _current.InspectMs = elapsed;
                    _current.Result = e.IsOk == true ? "OK" : "NG";
                    break;
                case CycleStep.ResultWritten:
                    _current.WriteMs = elapsed;
                    break;
                case CycleStep.Complete:
                    _current.CycleMs = elapsed;
                    LastCycleText = Ms(elapsed);
                    break;
                case CycleStep.Error:
                    _current.Result = "ERR";
                    MarkActiveAsError();
                    StateText = "Cycle error: " + e.Detail;
                    _current.Refresh();
                    return;
            }

            if (node != null)
            {
                // Chi o Inspection mang mau NG; Complete luon xanh vi PC da bao xong (ket qua nam o D2452)
                node.Done(elapsed, e.Step == CycleStep.Inspected ? e.IsOk : null);
                int next = Steps.IndexOf(node) + 1;
                if (next < Steps.Count)
                {
                    Steps[next].Activate();
                }
            }

            StateText = e.Step == CycleStep.TriggerOff
                ? "Waiting for PLC trigger " + Steps[0].Address
                : "Cycle #" + _current.No + ": " + (node != null ? node.Title : e.Step.ToString());
            _current.Refresh();
        }

        private void StartCycle(DateTime time)
        {
            CycleCount++;
            _current = new CycleRecordItem(CycleCount, time);
            if (_lastTriggerTime.HasValue)
            {
                _current.TactMs = (time - _lastTriggerTime.Value).TotalMilliseconds;
            }

            _lastTriggerTime = time;

            foreach (CycleStepNode node in Steps)
            {
                node.Reset();
            }

            History.Insert(0, _current);
            while (History.Count > MaxHistory)
            {
                History.RemoveAt(History.Count - 1);
            }

            UpdateStatistics();
            RebuildBars();
        }

        private void MarkActiveAsError()
        {
            foreach (CycleStepNode node in Steps.Where(s => s.State == "Active"))
            {
                node.Fail();
            }
        }

        private void UpdateStatistics()
        {
            var tacts = History.Where(h => h.TactMs.HasValue).Select(h => h.TactMs.Value).ToList();
            if (tacts.Count == 0)
            {
                LastTactText = "-";
                AvgTactText = "-";
                MinMaxText = "-";
                UphText = "-";
                return;
            }

            double avg = tacts.Average();
            LastTactText = Ms(tacts[0]);
            AvgTactText = Ms(avg);
            MinMaxText = Ms(tacts.Min()) + " / " + Ms(tacts.Max());
            UphText = avg > 0 ? Math.Round(3600000.0 / avg).ToString(CultureInfo.InvariantCulture) : "-";
        }

        private void RebuildBars()
        {
            double target;
            bool hasTarget = double.TryParse(TargetTactText, NumberStyles.Float, CultureInfo.InvariantCulture, out target) && target > 0;

            var recent = History.Where(h => h.TactMs.HasValue).Take(ChartBars).Reverse().ToList();
            double max = recent.Count == 0 ? 1 : recent.Max(h => h.TactMs.Value);
            if (hasTarget)
            {
                max = Math.Max(max, target * 1.1);
            }

            Bars.Clear();
            foreach (CycleRecordItem record in recent)
            {
                double value = record.TactMs.Value;
                Bars.Add(new TactBarItem(
                    record.No,
                    value,
                    Math.Max(2, value / max * ChartHeight),
                    hasTarget && value > target));
            }

            TargetLineOffset = hasTarget ? target / max * ChartHeight : -1;
        }

        private double _targetLineOffset = -1;

        /// <summary>Do cao cua duong muc tieu tinh tu day bieu do; -1 = an.</summary>
        public double TargetLineOffset
        {
            get { return _targetLineOffset; }
            private set { SetProperty(ref _targetLineOffset, value); }
        }

        private void Clear()
        {
            History.Clear();
            Bars.Clear();
            _current = null;
            _lastTriggerTime = null;
            CycleCount = 0;
            LastCycleText = "-";
            foreach (CycleStepNode node in Steps)
            {
                node.Reset();
            }

            foreach (CycleStepNode node in ModelSteps)
            {
                node.Reset();
            }

            UpdateStatistics();
            TargetLineOffset = -1;
            StateText = "Cleared";
        }

        internal static string Ms(double value)
        {
            return Math.Round(value).ToString("#,0", CultureInfo.InvariantCulture) + " ms";
        }
    }

    /// <summary>Chieu tin hieu cua mot buoc handshake.</summary>
    public enum StepDirection
    {
        PlcToPc,
        PcToPlc,
        PcToDevice
    }

    /// <summary>Mot o trong so do handshake. State: Idle / Active / Done / Ng / Error.</summary>
    public sealed class CycleStepNode : ObservableObject
    {
        private string _state = "Idle";
        private string _elapsedText = string.Empty;

        public CycleStepNode(CycleStep step, string title, string address, bool showArrow, StepDirection direction)
        {
            Direction = direction;
            Step = step;
            Title = title;
            Address = address ?? string.Empty;
            ShowArrow = showArrow;
        }

        public CycleStep Step { get; }
        public StepDirection Direction { get; }

        /// <summary>Nhan chieu tin hieu hien tren o: PLC -> PC, PC -> PLC, PC -> Keyence.</summary>
        public string DirectionText
        {
            get
            {
                switch (Direction)
                {
                    case StepDirection.PlcToPc:
                        return "PLC \u2192 PC";
                    case StepDirection.PcToPlc:
                        return "PC \u2192 PLC";
                    default:
                        return "PC \u2194 Keyence";
                }
            }
        }

        public string Title { get; }
        public string Address { get; }
        public bool ShowArrow { get; }

        public string State
        {
            get { return _state; }
            private set { SetProperty(ref _state, value); }
        }

        public string ElapsedText
        {
            get { return _elapsedText; }
            private set { SetProperty(ref _elapsedText, value); }
        }

        internal void Reset()
        {
            State = "Idle";
            ElapsedText = string.Empty;
        }

        internal void Activate()
        {
            if (State == "Idle")
            {
                State = "Active";
            }
        }

        internal void Done(double elapsedMs, bool? isOk)
        {
            State = isOk == false ? "Ng" : "Done";
            ElapsedText = "+" + CycleViewModel.Ms(elapsedMs);
        }

        internal void Fail()
        {
            State = "Error";
        }
    }

    /// <summary>Mot chu ky trong bang lich su.</summary>
    public sealed class CycleRecordItem : ObservableObject
    {
        public CycleRecordItem(int no, DateTime startTime)
        {
            No = no;
            StartTime = startTime;
            Result = "...";
        }

        public int No { get; }
        public DateTime StartTime { get; }
        public string Result { get; set; }
        public double? AckMs { get; set; }
        public double? InspectMs { get; set; }
        public double? WriteMs { get; set; }
        public double? CycleMs { get; set; }
        public double? TactMs { get; set; }

        public string TimeText { get { return StartTime.ToString("HH:mm:ss.fff"); } }
        public string AckText { get { return Fmt(AckMs); } }
        public string InspectText { get { return Fmt(InspectMs); } }
        public string WriteText { get { return Fmt(WriteMs); } }
        public string CycleText { get { return Fmt(CycleMs); } }
        public string TactText { get { return Fmt(TactMs); } }

        internal void Refresh()
        {
            OnPropertyChanged(nameof(Result));
            OnPropertyChanged(nameof(AckText));
            OnPropertyChanged(nameof(InspectText));
            OnPropertyChanged(nameof(WriteText));
            OnPropertyChanged(nameof(CycleText));
            OnPropertyChanged(nameof(TactText));
        }

        private static string Fmt(double? value)
        {
            return value.HasValue ? Math.Round(value.Value).ToString("#,0", CultureInfo.InvariantCulture) : "-";
        }
    }

    /// <summary>Mot cot trong bieu do tact time.</summary>
    public sealed class TactBarItem
    {
        public TactBarItem(int no, double valueMs, double height, bool overTarget)
        {
            No = no;
            ValueMs = valueMs;
            Height = height;
            OverTarget = overTarget;
        }

        public int No { get; }
        public double ValueMs { get; }
        public double Height { get; }
        public bool OverTarget { get; }

        public string ToolTipText
        {
            get { return "#" + No + "  " + CycleViewModel.Ms(ValueMs); }
        }
    }
}
