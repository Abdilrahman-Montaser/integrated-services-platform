using Microsoft.EntityFrameworkCore;
using TadweerHub.DAL.Contexts;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.DAL.Repositories.Classes
{
    public class OrderRepository : GenericRepository<Order>, IOrderRepository
    {
        public OrderRepository(TadweerHubDbContext context) : base(context)
        {
        }

        public IReadOnlyList<Order> GetByWorkshopId(int workshopId)
        {
            
            return context.Orders
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(o => o.Lot).ThenInclude(l => l.Factory)
                .Include(o => o.Delivery)
                .Where(o => o.WorkshopId == workshopId)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();
        }

        public Order? GetDetailsForWorkshop(int orderId, int workshopId)
        {
           
            return context.Orders
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(o => o.Workshop)
                .Include(o => o.Lot).ThenInclude(l => l.Factory)
                .Include(o => o.Lot).ThenInclude(l => l.MaterialType)
                .Include(o => o.Delivery).ThenInclude(d => d!.Driver).ThenInclude(dr => dr.User)
                .FirstOrDefault(o => o.OrderId == orderId && o.WorkshopId == workshopId);
        }
    }
}