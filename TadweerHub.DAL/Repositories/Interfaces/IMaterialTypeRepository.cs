using TadweerHub.DAL.Entities;
using System.Threading.Tasks;

namespace TadweerHub.DAL.Repositories.Interfaces
{
    public interface IMaterialTypeRepository : IGenericRepository<MaterialType>
    {
        Task<IReadOnlyList<MaterialType>> GetAllOrderedAsync();
        Task<Dictionary<int, int>> GetLotCountsByMaterialAsync();
        MaterialType? GetByName(string name);
        Task<MaterialType?> GetByNameAsync(string name);
        bool NameExists(string name, int? excludeId = null);
        Task<bool> NameExistsAsync(string name, int? excludeId = null);
        bool HasLots(int materialTypeId);
        Task<bool> HasLotsAsync(int materialTypeId);
    }
}
