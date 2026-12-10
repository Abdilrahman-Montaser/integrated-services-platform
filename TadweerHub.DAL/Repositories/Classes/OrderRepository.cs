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

        public async Task<IReadOnlyList<Order>> GetByWorkshopIdAsync(int workshopId)
        {
            return await context.Orders
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AsSplitQuery()
                .Include(o => o.Lot).ThenInclude(l => l.Factory)
                .Include(o => o.Delivery)
                .Where(o => o.WorkshopId == workshopId)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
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

        public async Task<Order?> GetDetailsForWorkshopAsync(int orderId, int workshopId)
        {
            return await context.Orders
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AsSplitQuery()
                .Include(o => o.Workshop)
                .Include(o => o.Lot).ThenInclude(l => l.Factory)
                .Include(o => o.Lot).ThenInclude(l => l.MaterialType)
                .Include(o => o.Delivery).ThenInclude(d => d!.Driver).ThenInclude(dr => dr.User)
                .FirstOrDefaultAsync(o => o.OrderId == orderId && o.WorkshopId == workshopId);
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

        public async Task<IReadOnlyList<Order>> GetByFactoryIdAsync(int factoryId)
        {
            return await context.Orders
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AsSplitQuery()
                .Include(o => o.Lot)
                .Include(o => o.Workshop)
                .Include(o => o.Delivery).ThenInclude(d => d!.Driver).ThenInclude(dr => dr.User)
                .Where(o => o.Lot.FactoryId == factoryId)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
        }

        public IReadOnlyList<Order> GetByFactoryId(int factoryId)
        {
            return context.Orders
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(o => o.Lot)
                .Include(o => o.Workshop)
                .Include(o => o.Delivery).ThenInclude(d => d!.Driver).ThenInclude(dr => dr.User)
                .Where(o => o.Lot.FactoryId == factoryId)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();
        }

        public async Task<List<Order>> GetAllWithDetailsAsync()
        {
            return await context.Orders
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AsSplitQuery()
                .Include(o => o.Workshop)
                .Include(o => o.Lot).ThenInclude(l => l.Factory)
                .Include(o => o.Delivery).ThenInclude(d => d!.Driver).ThenInclude(dr => dr!.User)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
        }

        public List<Order> GetAllWithDetails()
        {
            return context.Orders
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(o => o.Workshop)
                .Include(o => o.Lot)
                    .ThenInclude(l => l.Factory)
                .Include(o => o.Delivery)
                    .ThenInclude(d => d!.Driver)
                        .ThenInclude(dr => dr!.User)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();
        }

        public async Task<Order?> GetDetailsByIdAsync(int orderId)
        {
            return await context.Orders
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AsSplitQuery()
                .Include(o => o.Workshop)
                .Include(o => o.Lot).ThenInclude(l => l.Factory)
                .Include(o => o.Delivery)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);
        }
        public Order? GetDetailsById(int orderId)
        {
            return context.Orders
                .IgnoreQueryFilters()
                .Include(o => o.Workshop)
                .Include(o => o.Lot).ThenInclude(l => l.Factory)
                .Include(o => o.Delivery)
                .FirstOrDefault(o => o.OrderId == orderId);
        }
    }
}