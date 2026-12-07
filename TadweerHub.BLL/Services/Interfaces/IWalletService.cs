using System;
using System.Collections.Generic;
using System.Text;
using TadweerHub.DAL.Entities;

namespace TadweerHub.BLL.Services.Interfaces
{
    public interface IWalletService
    {
        Wallet GetWallet(int userId);
        public IReadOnlyList<WalletTransaction> GetTransactions(int userId);
        public void Deposit(int userId, decimal amount);

    }
}
