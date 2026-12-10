using TadweerHub.DAL.Contexts;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace TadweerHub.DAL.Repositories.Classes
{
    public class MaterialTypeRepository : GenericRepository<MaterialType>, IMaterialTypeRepository
    {
        public MaterialTypeRepository(TadweerHubDbContext context) : base(context)
        {
        }

        public async Task<IReadOnlyList<MaterialType>> GetAllOrderedAsync()
        {
            return await context.MaterialTypes
                .AsNoTracking()
                .OrderBy(m => m.Name)
                .ToListAsync();
        }

        public async Task<Dictionary<int, int>> GetLotCountsByMaterialAsync()
        {
            return await context.Lots
                .IgnoreQueryFilters()
                .GroupBy(l => l.MaterialTypeId)
                .Select(g => new { MaterialTypeId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.MaterialTypeId, x => x.Count);
        }

        public async Task<MaterialType?> GetByNameAsync(string name)
        {
            name = name.Trim();
            return await context.MaterialTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Name == name);
        }
        public MaterialType? GetByName(string name)
        {
            name = name.Trim();
            return context.Set<MaterialType>()
                .AsNoTracking()
                .FirstOrDefault(m => m.Name == name);
        }

        public Task<bool> NameExistsAsync(string name, int? excludeId = null)
        {
            name = name.Trim();
            return context.MaterialTypes.AnyAsync(m => m.Name == name &&
                (excludeId == null || m.MaterialTypeId != excludeId));
        }

        public bool NameExists(string name, int? excludeId = null)
        {
            name = name.Trim();
            return context.Set<MaterialType>()
                .Any(m => m.Name == name &&
                          (excludeId == null || m.MaterialTypeId != excludeId));
        }

        public Task<bool> HasLotsAsync(int materialTypeId)
        {
            return context.Lots.IgnoreQueryFilters().AnyAsync(l => l.MaterialTypeId == materialTypeId);
        }
        public bool HasLots(int materialTypeId)
        {
            return context.Set<Lot>()
                .IgnoreQueryFilters()
                .Any(l => l.MaterialTypeId == materialTypeId);
        }
    }
}
