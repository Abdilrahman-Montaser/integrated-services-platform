using TadweerHub.DAL.Entities;

namespace TadweerHub.BLL.Services.Interfaces
{
    public interface IWalletService
    {
        Wallet GetWallet(int userId);
        IReadOnlyList<WalletTransaction> GetTransactions(int userId);
        Task<string> InitiatePaymobDepositAsync(int userId, decimal amount);
        bool ProcessPaymobCallback(IDictionary<string, string> queryParams, out string message);
        void Withdraw(int userId, decimal amount, string payoutDestination);
        void ApproveWithdrawal(int transactionId);
        void RejectWithdrawal(int transactionId, string? reason);
    }
}