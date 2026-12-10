using TadweerHub.DAL.Entities;

namespace TadweerHub.BLL.Services.Interfaces
{
    public interface IPaymobService
    {
        Task<string> CreatePaymentUrlAsync(User user, int merchantOrderId, decimal amountEgp);
        bool VerifyHmac(IDictionary<string, string> queryParams);
    }
}