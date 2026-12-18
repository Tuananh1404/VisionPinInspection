using HKTMVisionMachine.Domain.Models;

namespace HKTMVisionMachine.Application.Abstractions
{
    /// <summary>Doc/ghi cau hinh tram. Infrastructure quyet dinh luu o dau (appsettings.json).</summary>
    public interface ISettingsStore
    {
        StationSettings Load();

        /// <summary>Luu cau hinh va cap nhat cau hinh dang chay; thiet bi can ket noi lai de ap dung.</summary>
        void Save(StationSettings settings);
    }
}
