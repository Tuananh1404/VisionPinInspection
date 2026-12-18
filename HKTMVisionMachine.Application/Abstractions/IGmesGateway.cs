using System;
using System.Threading.Tasks;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Application.Abstractions
{
    /// <summary>
    /// Cong giao tiep voi he thong GMES/MES (TCP, HostMes:PortMes). Infrastructure cai dat.
    /// Gateway chi gui/nhan chuoi; dinh dang ban tin (EAYT, EIDS...) do GmesService lo.
    /// </summary>
    public interface IGmesGateway
    {
        ConnectionStatus Status { get; }

        /// <summary>Endpoint dang cau hinh, vd "127.0.0.1:40000".</summary>
        string Endpoint { get; }

        /// <summary>Du lieu nhan tu GMES (chuoi da giai ma UTF-8). Co the den tu thread nen.</summary>
        event Action<string> MessageReceived;

        /// <summary>Bao khi trang thai ket noi doi (vd. GMES dong socket).</summary>
        event Action<ConnectionStatus> StatusChanged;

        Task<bool> ConnectAsync();
        void Disconnect();
        Task<bool> SendAsync(string message);
    }
}
