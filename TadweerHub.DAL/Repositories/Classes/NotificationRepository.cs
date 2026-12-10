using Microsoft.EntityFrameworkCore;
using TadweerHub.DAL.Contexts;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.DAL.Repositories.Classes
{
    public class NotificationRepository : GenericRepository<Notification>, INotificationRepository
    {
        public NotificationRepository(TadweerHubDbContext context) : base(context) { }

        public List<Notification> GetByUserId(int userId, int count = 15)
        {
            return context.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(count)
                .ToList();
        }

        public int GetUnreadCount(int userId)
        {
            return context.Notifications.Count(n => n.UserId == userId && !n.IsRead);
        }

        public void MarkAsRead(int notificationId, int userId)
        {
            var notification = context.Notifications
                .FirstOrDefault(n => n.NotificationId == notificationId && n.UserId == userId);

            if (notification != null && !notification.IsRead)
            {
                notification.IsRead = true;
                context.SaveChanges();
            }
        }

        public void MarkAllAsRead(int userId)
        {
            var unread = context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToList();

            foreach (var item in unread)
            {
                item.IsRead = true;
            }

            if (unread.Count > 0)
                context.SaveChanges();
        }
    }
}