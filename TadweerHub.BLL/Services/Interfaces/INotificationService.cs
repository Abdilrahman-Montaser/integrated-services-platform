using TadweerHub.DAL.Entities;

namespace TadweerHub.BLL.Services.Interfaces
{
    public interface INotificationService
    {
        void Send(int userId, string title, string body, string type = "info");
        List<Notification> GetUserNotifications(int userId, int count = 15);
        int GetUnreadCount(int userId);
        void MarkAsRead(int notificationId, int userId);
        void MarkAllAsRead(int userId);
    }
}