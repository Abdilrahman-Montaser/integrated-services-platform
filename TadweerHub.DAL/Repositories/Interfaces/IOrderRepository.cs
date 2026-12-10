using TadweerHub.DAL.Entities;
using System.Threading.Tasks;

namespace TadweerHub.DAL.Repositories.Interfaces
{
    public interface IOrderRepository : IGenericRepository<Order>
    {
        IReadOnlyList<Order> GetByWorkshopId(int workshopId);
        Task<IReadOnlyList<Order>> GetByWorkshopIdAsync(int workshopId);
        Order? GetDetailsForWorkshop(int orderId, int workshopId);
        Task<Order?> GetDetailsForWorkshopAsync(int orderId, int workshopId);
        Order? GetDetailsById(int orderId);
        Task<Order?> GetDetailsByIdAsync(int orderId);
        IReadOnlyList<Order> GetByFactoryId(int factoryId);
        Task<IReadOnlyList<Order>> GetByFactoryIdAsync(int factoryId);
        List<Order> GetAllWithDetails();
        Task<List<Order>> GetAllWithDetailsAsync();
    }
}