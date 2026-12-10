using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;

namespace TadweerHub.PL.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly INotificationService _notificationService;
        private readonly UserManager<User> _userManager;

        public NotificationsController(
            INotificationService notificationService,
            UserManager<User> userManager)
        {
            _notificationService = notificationService;
            _userManager = userManager;
        }

        private int GetCurrentUserId() => int.Parse(_userManager.GetUserId(User)!);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult MarkRead(int id, string? returnUrl)
        {
            _notificationService.MarkAsRead(id, GetCurrentUserId());
            return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult MarkAllRead(string? returnUrl)
        {
            _notificationService.MarkAllAsRead(GetCurrentUserId());
            return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction("Index", "Home");
        }
    }
}