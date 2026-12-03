using Microsoft.EntityFrameworkCore;
using TadweerHub.DAL.Contexts;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.DAL.Repositories.Classes
{
    public class WalletTransactionRepository : GenericRepository<WalletTransaction>, IWalletTransactionRepository
    {
        public WalletTransactionRepository(TadweerHubDbContext context) : base(context)
        {
        }
        public IEnumerable<WalletTransaction> GetByWalletId(int walletId)
        {
            return context.Set<WalletTransaction>()
                .AsNoTracking()
                .Include(t => t.Order)
                .Where(t => t.WalletId == walletId)
                .OrderByDescending(t => t.CreatedAt)
                .ToList();
        }
    }
}
