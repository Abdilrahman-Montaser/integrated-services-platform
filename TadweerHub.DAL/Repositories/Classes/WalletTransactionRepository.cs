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

        public IReadOnlyList<WalletTransaction> GetPendingWithdrawals()
        {
            return context.Set<WalletTransaction>()
                .AsNoTracking()
                .Include(t => t.Wallet)
                .ThenInclude(w => w.User)
                .Where(t => t.Type == TadweerHub.DAL.Enums.TransactionType.Withdrawal &&
                            t.Status == TadweerHub.DAL.Enums.TransactionStatus.Pending)
                .OrderBy(t => t.CreatedAt)
                .ToList();
        }

        public WalletTransaction? GetByIdWithWallet(int transactionId)
        {
            return context.Set<WalletTransaction>()
                .Include(t => t.Wallet)
                .FirstOrDefault(t => t.TransactionId == transactionId);
        }

        public IReadOnlyList<WalletTransaction> GetByOrderId(int orderId)
        {
            return context.Set<WalletTransaction>()
                .AsNoTracking()
                .Where(t => t.OrderId == orderId)
                .OrderBy(t => t.CreatedAt)
                .ToList();
        }

        public bool HasEscrowSettled(int orderId)
        {
            return context.Set<WalletTransaction>()
                .AsNoTracking()
                .Any(t => t.OrderId == orderId &&
                    (t.Type == TadweerHub.DAL.Enums.TransactionType.EscrowRelease ||
                     t.Type == TadweerHub.DAL.Enums.TransactionType.Refund) &&
                    t.Status == TadweerHub.DAL.Enums.TransactionStatus.Completed);
        }
    }
}
