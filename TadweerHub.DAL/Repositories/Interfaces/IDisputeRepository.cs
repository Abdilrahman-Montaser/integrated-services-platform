using TadweerHub.DAL.Entities;

namespace TadweerHub.DAL.Repositories.Interfaces
{
    public interface IDisputeRepository : IGenericRepository<Dispute>
    {
        List<Dispute> GetAllWithDetails();
        Dispute? GetByIdWithDetails(int disputeId);
        Dispute? GetByOrderId(int orderId);
    }
}