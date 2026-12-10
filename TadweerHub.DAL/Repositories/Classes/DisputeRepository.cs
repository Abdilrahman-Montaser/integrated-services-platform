using Microsoft.EntityFrameworkCore;
using TadweerHub.DAL.Contexts;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.DAL.Repositories.Classes
{
    public class DisputeRepository : GenericRepository<Dispute>, IDisputeRepository
    {
        public DisputeRepository(TadweerHubDbContext context) : base(context) { }

        public List<Dispute> GetAllWithDetails()
        {
            return context.Disputes
                .AsNoTracking()
                .Include(d => d.RaisedByUser)
                .Include(d => d.Order)
                    .ThenInclude(o => o.Workshop)
                .Include(d => d.Order)
                    .ThenInclude(o => o.Lot)
                        .ThenInclude(l => l.Factory)
                .Include(d => d.Order)
                    .ThenInclude(o => o.Delivery)
                        .ThenInclude(del => del!.Driver)
                            .ThenInclude(dr => dr!.User)
                .OrderByDescending(d => d.CreatedAt)
                .ToList();
        }

        public Dispute? GetByIdWithDetails(int disputeId)
        {
            return context.Disputes
                .Include(d => d.RaisedByUser)
                .Include(d => d.Order)
                    .ThenInclude(o => o.Workshop)
                .Include(d => d.Order)
                    .ThenInclude(o => o.Lot)
                        .ThenInclude(l => l.Factory)
                .Include(d => d.Order)
                    .ThenInclude(o => o.Delivery)
                .FirstOrDefault(d => d.DisputeId == disputeId);
        }

        public Dispute? GetByOrderId(int orderId)
        {
            return context.Disputes
                .AsNoTracking()
                .FirstOrDefault(d => d.OrderId == orderId);
        }
    }
}