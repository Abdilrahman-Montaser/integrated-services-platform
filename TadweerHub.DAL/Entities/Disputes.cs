using TadweerHub.DAL.Enums;

namespace TadweerHub.DAL.Entities
{
    public class Dispute
    {
        public int DisputeId { get; set; }
        public int OrderId { get; set; }
        public int RaisedByUserId { get; set; }

        public string Reason { get; set; } = "";
        public string Description { get; set; } = "";
        public string? EvidenceUrl { get; set; }

        public DisputeStatus Status { get; set; } = DisputeStatus.Open;
        public string? ResolutionNote { get; set; }
        public int? ResolvedByAdminId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ResolvedAt { get; set; }

        // Navigation Properties
        public Order Order { get; set; } = null!;
        public User RaisedByUser { get; set; } = null!;
    }
}