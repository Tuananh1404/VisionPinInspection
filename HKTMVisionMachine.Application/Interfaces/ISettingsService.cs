using HKTMVisionMachine.Domain.Models;

namespace HKTMVisionMachine.Application.Interfaces
{
    public interface ISettingsService
    {
        StationSettings Load();

        /// <summary>Kiem tra hop le roi luu. Thiet bi can ket noi lai de ap dung thay doi truyen thong.</summary>
        OperationResult Save(StationSettings settings);
    }
}
