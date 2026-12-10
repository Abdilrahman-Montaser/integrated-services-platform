using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;

namespace TadweerHub.BLL.Services.Interfaces
{
    public interface IWalletService
    {
        Wallet GetWallet(int userId);
        IReadOnlyList<WalletTransaction> GetTransactions(int userId);
        IReadOnlyList<WalletTransaction> GetPendingWithdrawals();
        Task<string> InitiatePaymobDepositAsync(int userId, decimal amount);
        bool ProcessPaymobCallback(IDictionary<string, string> queryParams, out string message);
        void Withdraw(int userId, decimal amount, PaymentMethod method, string payoutDestination);
        void ApproveWithdrawal(int transactionId);
        void RejectWithdrawal(int transactionId, string? reason);
    }
}