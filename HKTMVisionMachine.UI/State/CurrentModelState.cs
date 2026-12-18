using HKTMVisionMachine.Application.Interfaces;
using HKTMVisionMachine.UI.Mvvm;

namespace HKTMVisionMachine.UI.State
{
    /// <summary>
    /// Model dang chay theo thoi gian thuc. Cap nhat moi khi Keyence doi program thanh cong
    /// (tu PLC, trang Model hoac trang Vision) qua IVisionService.ModelChanged. Chua doi model thi la "Model -".
    /// </summary>
    public sealed class CurrentModelState : ObservableObject
    {
        private int? _program;

        public CurrentModelState(IVisionService visionService)
        {
            visionService.ModelChanged += program => OnUiThread(() => Program = program);
        }

        /// <summary>So program/model dang chay; null neu chua doi model lan nao tu luc mo app.</summary>
        public int? Program
        {
            get { return _program; }
            private set
            {
                if (SetProperty(ref _program, value))
                {
                    OnPropertyChanged(nameof(Text));
                }
            }
        }

        public string Text
        {
            get { return _program.HasValue ? "Model " + _program.Value : "Model -"; }
        }
    }
}
