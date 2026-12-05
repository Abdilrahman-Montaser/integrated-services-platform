using System;
using System.Collections.Generic;
using System.Text;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.BLL.Services.Classes
{
    public class WalletService : IWalletService
    {
        private readonly IWalletRepository _walletRepository;
        private readonly IWalletTransactionRepository _transactionRepository;
        public WalletService(IWalletRepository walletRepository,
            IWalletTransactionRepository transactionRepository)
        {
            _walletRepository = walletRepository;
            _transactionRepository = transactionRepository;
        }
        private const decimal MaxDepositAmount = 1_000_000m;

        public Wallet GetWallet(int userId)
        {
            var wallet = _walletRepository.GetByUserId(userId);
            if (wallet != null)
                return wallet;
            wallet = new Wallet { UserId = userId, AvailableBalance = 0m, HeldBalance = 0m };
            _walletRepository.Add(wallet);
            _walletRepository.Save();
            return wallet;

        }
        public IReadOnlyList<WalletTransaction> GetTransactions(int userId)
        {
            var wallet = GetWallet(userId);
            return _transactionRepository.GetByWalletId(wallet.WalletId).ToList();
        }
        public void Deposit(int userId, decimal amount)
        {
            if (amount <= 0)
                throw new InvalidOperationException("مبلغ الشحن لازم يكون أكبر من صفر.");
            if (amount > MaxDepositAmount)
                throw new InvalidOperationException("مبلغ الشحن أكبر من الحد المسموح.");
            amount = Math.Round(amount, 2);
            var wallet = GetWallet(userId);

            wallet.AvailableBalance += amount;
            _transactionRepository.Add(new WalletTransaction
            {
                WalletId = wallet.WalletId,
                Type = TransactionType.Deposit,
                Amount = amount,
                Status = TransactionStatus.Completed,
                PaymentMethod = PaymentMethod.BankTransfer,
                Note = "شحن رصيد تجريبي",
                CreatedAt = DateTime.UtcNow
            });
            _walletRepository.Save();
        }
    }
}
