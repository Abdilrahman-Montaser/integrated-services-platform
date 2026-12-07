using Microsoft.EntityFrameworkCore;
using TadweerHub.DAL.Contexts;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.DAL.Repositories.Classes
{
    public class DeliveryRepository : GenericRepository<Delivery>, IDeliveryRepository
    {
        public DeliveryRepository(TadweerHubDbContext context) : base(context)
        {
        }

        // driverId هنا هو User.Id بتاع السائق، لأن Driver مفتاحها UserId
        public IReadOnlyList<Delivery> GetByDriverId(int driverId)
        {
            return context.Set<Delivery>()
                .AsNoTracking()  // البيانات للعرض بس مش بتتعدل
                .Include(d => d.Order).ThenInclude(o => o.Workshop)
                .Include(d => d.Order).ThenInclude(o => o.Lot).ThenInclude(l => l.Factory)
                .Include(d => d.Order).ThenInclude(o => o.Lot).ThenInclude(l => l.MaterialType)
                .Where(d => d.DriverId == driverId)
                .OrderByDescending(d => d.AssignedAt)
                .ToList();
        }

        // توصيلات لسه محدش قبلها
        public IReadOnlyList<Delivery> GetUnassigned()
        {
            return context.Set<Delivery>()
                .AsNoTracking()
                .Include(d => d.Order).ThenInclude(o => o.Workshop)
                .Include(d => d.Order).ThenInclude(o => o.Lot).ThenInclude(l => l.Factory)
                .Include(d => d.Order).ThenInclude(o => o.Lot).ThenInclude(l => l.MaterialType)
                .Where(d => d.DriverId == null && d.Order.Status == OrderStatus.Paid)
                .OrderBy(d => d.AssignedAt)
                .ToList();
        }
        public Delivery? GetByOrderId(int orderId)
        {
            return context.Set<Delivery>()
                .IgnoreQueryFilters()
                .Include(d => d.Order).ThenInclude(o => o.Lot)
                .FirstOrDefault(d => d.OrderId == orderId);
        }
    }
}
