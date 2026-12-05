using TadweerHub.DAL.Entities;

namespace TadweerHub.BLL.Services.Interfaces
{
    public interface IOrderService
    {
        IReadOnlyList<Order> GetWorkshopOrders(int workshopId);
        Order? GetWorkshopOrderDetails(int orderId, int workshopId);
        void PlaceOrder(int workshopId, string lotCode, string deliveryAddress);
    }
}