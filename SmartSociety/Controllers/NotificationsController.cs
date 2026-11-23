using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SmartSociety.Models;
using SmartSociety.Services;

namespace SmartSociety.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly NotificationService _notifService;
        private readonly UserManager<ApplicationUser> _userManager;

        public NotificationsController(
            NotificationService notifService,
            UserManager<ApplicationUser> userManager)
        {
            _notifService = notifService;
            _userManager = userManager;
        }

        // ── GET /Notifications ─────────────────────────────────────────
        // Returns the notifications dropdown panel (partial view)
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { count = 0, notifications = new object[] { } });

            var notifications = await _notifService.GetRecentAsync(user.Id, 10);
            return PartialView("_NotificationsPanel", notifications);
        }

        // ── GET /Notifications/Count ───────────────────────────────────
        // JSON endpoint polled every 30s by the header bell icon
        [HttpGet]
        public async Task<IActionResult> Count()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { count = 0 });

            var count = await _notifService.GetUnreadCountAsync(user.Id);
            return Json(new { count });
        }

        // ── POST /Notifications/MarkRead ───────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null) await _notifService.MarkReadAsync(id, user.Id);
            return Ok();
        }

        // ── POST /Notifications/MarkAllRead ────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null) await _notifService.MarkAllReadAsync(user.Id);
            return Ok();
        }
    }
}
