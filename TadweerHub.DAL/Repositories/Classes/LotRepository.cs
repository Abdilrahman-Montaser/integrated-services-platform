using Microsoft.EntityFrameworkCore;
using TadweerHub.DAL.Contexts;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.DAL.Repositories.Classes
{
    public class LotRepository : GenericRepository<Lot>, ILotRepository
    {
        public LotRepository(TadweerHubDbContext context) : base(context)
        {
        }

        public Lot? GetByCode(string lotCode)
        {
            return context.Lots
                .Include(l => l.LotImages)
                .FirstOrDefault(l => l.LotCode == lotCode);
        }

        public Task<Lot?> GetByCodeAsync(string lotCode)
        {
            return context.Lots
                .Include(l => l.LotImages)
                .FirstOrDefaultAsync(l => l.LotCode == lotCode);
        }

        public Lot? GetDetailsByCode(string lotCode)
        {
            return context.Lots
                .AsNoTracking()
                .Include(l => l.Factory)
                .Include(l => l.MaterialType)
                .Include(l => l.LotImages)
                .FirstOrDefault(l => l.LotCode == lotCode);
        }

        public async Task<Lot?> GetDetailsByCodeAsync(string lotCode)
        {
            return await context.Lots
                .AsNoTracking()
                .AsSplitQuery()
                .Include(l => l.Factory)
                .Include(l => l.MaterialType)
                .Include(l => l.LotImages)
                .FirstOrDefaultAsync(l => l.LotCode == lotCode);
        }

        public IReadOnlyList<Lot> GetByFactoryId(int factoryId)
        {
            return context.Lots
                .AsNoTracking()
                .Include(l => l.MaterialType)
                .Include(l => l.LotImages)
                .Where(l => l.FactoryId == factoryId)
                .OrderByDescending(l => l.CreatedAt)
                .ToList();
        }

        public async Task<IReadOnlyList<Lot>> GetByFactoryIdAsync(int factoryId)
        {
            return await context.Lots
                .AsNoTracking()
                .AsSplitQuery()
                .Include(l => l.MaterialType)
                .Include(l => l.LotImages)
                .Where(l => l.FactoryId == factoryId)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();
        }

        public IReadOnlyList<Lot> GetActiveLots()
        {
            return context.Lots
                .AsNoTracking()
                .Include(l => l.Factory)
                .Include(l => l.MaterialType)
                .Include(l => l.LotImages)
                .Where(l => l.Status == LotStatus.Active)
                .OrderByDescending(l => l.CreatedAt)
                .ToList();
        }

        public async Task<IReadOnlyList<Lot>> GetActiveLotsAsync()
        {
            return await context.Lots
                .AsNoTracking()
                .AsSplitQuery()
                .Include(l => l.Factory)
                .Include(l => l.MaterialType)
                .Include(l => l.LotImages)
                .Where(l => l.Status == LotStatus.Active)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();
        }

        public bool CodeExists(string lotCode)
        {
            return context.Lots.IgnoreQueryFilters().Any(l => l.LotCode == lotCode);
        }

        public Task<bool> CodeExistsAsync(string lotCode)
        {
            return context.Lots.IgnoreQueryFilters().AnyAsync(l => l.LotCode == lotCode);
        }
    }
}