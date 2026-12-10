using TadweerHub.DAL.Entities;
using System.Threading.Tasks;

namespace TadweerHub.DAL.Repositories.Interfaces
{
    public interface ILotRepository : IGenericRepository<Lot>
    {
        Lot? GetByCode(string lotCode);
        Task<Lot?> GetByCodeAsync(string lotCode);
        Lot? GetDetailsByCode(string lotCode);
        Task<Lot?> GetDetailsByCodeAsync(string lotCode);
        IReadOnlyList<Lot> GetByFactoryId(int factoryId);
        Task<IReadOnlyList<Lot>> GetByFactoryIdAsync(int factoryId);
        IReadOnlyList<Lot> GetActiveLots();
        Task<IReadOnlyList<Lot>> GetActiveLotsAsync();
        bool CodeExists(string lotCode);
        Task<bool> CodeExistsAsync(string lotCode);
    }
}