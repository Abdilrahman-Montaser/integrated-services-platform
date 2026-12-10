using TadweerHub.DAL.Entities;
using System.Threading.Tasks;

namespace TadweerHub.BLL.Services.Interfaces
{
    public interface ILotService
    {
        IReadOnlyList<Lot> GetLatestActiveLots(int count = 4);
        Task<IReadOnlyList<Lot>> GetLatestActiveLotsAsync(int count = 4);
        IReadOnlyList<Lot> SearchActiveLots(string? material, string? governorate, decimal? maxPrice, string? query);
        Task<IReadOnlyList<Lot>> SearchActiveLotsAsync(string? material, string? governorate, decimal? maxPrice, string? query);
        Lot? GetLotDetailsByCode(string lotCode);
        Task<Lot?> GetLotDetailsByCodeAsync(string lotCode);
        IReadOnlyList<string> GetAllMaterialNames();
        Task<IReadOnlyList<string>> GetAllMaterialNamesAsync();
        IReadOnlyList<string> GetActiveGovernorates();
        Task<IReadOnlyList<string>> GetActiveGovernoratesAsync();
    }
}