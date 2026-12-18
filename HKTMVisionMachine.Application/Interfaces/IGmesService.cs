using System;
using System.Threading.Tasks;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Application.Interfaces
{
    /// <summary>Ket noi GMES/MES: bat/tat (UseGmes), ket noi, gui ban tin va nhat ky gui/nhan.</summary>
    public interface IGmesService
    {
        ConnectionStatus Status { get; }

        /// <summary>UseGmes trong appsettings.json. Tat thi khong ket noi va khong gui.</summary>
        bool IsEnabled { get; }

        string Endpoint { get; }

        event Action<GmesMessage> MessageLogged;

        /// <summary>Bao khi Status hoac IsEnabled doi.</summary>
        event Action StateChanged;

        Task<bool> ConnectAsync();
        void Disconnect();

        /// <summary>Bat/tat GMES va luu UseGmes vao appsettings.json. Bat thi ket noi, tat thi ngat.</summary>
        Task<OperationResult> SetEnabledAsync(bool enabled);

        /// <summary>Gui nguyen chuoi (dung de thu ban tin khi chua co dac ta giao thuc).</summary>
        Task<OperationResult> SendRawAsync(string text);
    }
}
