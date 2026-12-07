using TadweerHub.DAL.Entities;

namespace TadweerHub.DAL.Repositories.Interfaces
{
    public interface IOrderRepository : IGenericRepository<Order>
    {
        IReadOnlyList<Order> GetByWorkshopId(int workshopId);
        Order? GetDetailsForWorkshop(int orderId, int workshopId);
    }
}   