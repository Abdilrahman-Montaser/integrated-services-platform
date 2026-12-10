using TadweerHub.DAL.Entities;

namespace TadweerHub.DAL.Repositories.Interfaces
{
    public interface INotificationRepository : IGenericRepository<Notification>
    {
        List<Notification> GetByUserId(int userId, int count = 15);
        int GetUnreadCount(int userId);
        void MarkAsRead(int notificationId, int userId);
        void MarkAllAsRead(int userId);
    }
}