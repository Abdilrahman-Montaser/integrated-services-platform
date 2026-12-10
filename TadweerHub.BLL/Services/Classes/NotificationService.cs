using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.BLL.Services.Classes
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _notificationRepo;

        public NotificationService(INotificationRepository notificationRepo)
        {
            _notificationRepo = notificationRepo;
        }

        public void Send(int userId, string title, string message, string type = "info")
        {
            var notification = new Notification
            {
                UserId = userId,
                Title = title,
                Message = message,
                Type = type,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            _notificationRepo.Add(notification);
            // The caller owns the transaction commit.
        }

        public List<Notification> GetUserNotifications(int userId, int count = 15)
        {
            return _notificationRepo.GetByUserId(userId, count);
        }

        public int GetUnreadCount(int userId)
        {
            return _notificationRepo.GetUnreadCount(userId);
        }

        public void MarkAsRead(int notificationId, int userId)
        {
            _notificationRepo.MarkAsRead(notificationId, userId);
        }

        public void MarkAllAsRead(int userId)
        {
            _notificationRepo.MarkAllAsRead(userId);
        }
    }
}