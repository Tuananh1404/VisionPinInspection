using System;
using System.Threading.Tasks;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Application.Interfaces
{
    /// <summary>Kiem tra bang camera, dung chung cho Auto va kiem tra tay.</summary>
    public interface IVisionService
    {
        /// <summary>Phat ra sau moi lan kiem tra (Auto hoac tay), ke ca khi loi.</summary>
        event Action<InspectionOutcome> InspectionCompleted;

        /// <summary>Phat ra sau moi lan doi program Keyence thanh cong (tu trang Vision, trang Model hoac PLC).</summary>
        event Action<int> ModelChanged;

        ConnectionStatus GetStatus();
        Task<bool> ConnectAsync();

        /// <summary>Ngat ket noi theo yeu cau nguoi dung; giam sat se khong tu ket noi lai cho toi khi Connect/trigger.</summary>
        void Disconnect();

        /// <summary>
        /// Bat giam sat nen: ket noi camera ngay, phat hien mat ket noi va tu ket noi lai (gian cach tang dan toi 30 s).
        /// </summary>
        void StartConnectionMonitor();

        void StopConnectionMonitor();

        /// <summary>Kiem tra mot lan; camera phai dang ket noi.</summary>
        Task<InspectionOutcome> InspectAsync(InspectionSource source);

        /// <summary>Kiem tra tay: tu ket noi camera neu chua ket noi roi kiem tra mot lan.</summary>
        Task<InspectionOutcome> RunManualInspectionAsync();

        Task<ImageFrame> GrabImageAsync();
        Task<bool> ChangeModelAsync(string model);
    }
}
