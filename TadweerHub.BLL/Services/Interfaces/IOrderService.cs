using TadweerHub.DAL.Entities;
using System.Threading.Tasks;

namespace TadweerHub.BLL.Services.Interfaces
{
    public interface IOrderService
    {
        IReadOnlyList<Order> GetWorkshopOrders(int workshopId);
        Task<IReadOnlyList<Order>> GetWorkshopOrdersAsync(int workshopId);
        Order? GetWorkshopOrderDetails(int orderId, int workshopId);
        Task<Order?> GetWorkshopOrderDetailsAsync(int orderId, int workshopId);
        void PlaceOrder(int workshopId, string lotCode, string deliveryAddress);
        Task PlaceOrderAsync(int workshopId, string lotCode, string deliveryAddress);
        void CancelOrder(int orderId, int workshopUserId, string? reason);
    }
}