using TadweerHub.DAL.Entities;

namespace TadweerHub.BLL.Services.Interfaces
{
    public interface IDisputeService
    {
        void OpenDispute(int workshopUserId, int orderId, string reason, string description, string? evidenceUrl);
        List<Dispute> GetAllDisputes();
        void ResolveDispute(int adminUserId, int disputeId, bool refundWorkshop, string? resolutionNote);
    }
}