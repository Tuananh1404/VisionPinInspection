using System.Threading;
using System.Threading.Tasks;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Application.Abstractions
{
    /// <summary>Cong giao tiep cam bien/camera kiem tra. Infrastructure cai dat (vi du Keyence IV).</summary>
    public interface IVisionSensor
    {
        ConnectionStatus Status { get; }
        Task<bool> ConnectAsync();
        void Disconnect();

        /// <summary>Kiem tra ket noi con song; mat ket noi thi chuyen Status sang Error va tra false.</summary>
        bool CheckConnection();

        /// <summary>Kich hoat chup va tra ve ket qua cua lan kiem tra do trong mot buoc.</summary>
        Task<InspectionOutcome> InspectAsync(CancellationToken cancellationToken);

        /// <summary>Lay anh moi nhat; tra ve null neu cam bien khong ho tro.</summary>
        Task<ImageFrame> GrabImageAsync();

        Task<bool> ChangeModelAsync(string model);
    }
}
