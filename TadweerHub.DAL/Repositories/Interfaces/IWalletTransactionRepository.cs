using TadweerHub.DAL.Entities;

namespace TadweerHub.DAL.Repositories.Interfaces
{
    public interface IWalletTransactionRepository : IGenericRepository<WalletTransaction>
    {
        IEnumerable<WalletTransaction> GetByWalletId(int walletId);
        IReadOnlyList<WalletTransaction> GetPendingWithdrawals();
        WalletTransaction? GetByIdWithWallet(int transactionId);
        IReadOnlyList<WalletTransaction> GetByOrderId(int orderId);
        bool HasEscrowSettled(int orderId);
    }
}