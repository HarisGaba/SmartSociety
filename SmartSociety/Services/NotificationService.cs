using Microsoft.EntityFrameworkCore;
using SmartSociety.Data;
using SmartSociety.Models;

namespace SmartSociety.Services
{
    public class NotificationService
    {
        private readonly ApplicationDbContext _context;

        public NotificationService(ApplicationDbContext context)
        {
            _context = context;
        }

        private Notification Build(string userId, string title, string message,
            string icon, string iconColor, string? linkUrl) => new Notification
            {
                UserId = userId,
                Title = title,
                Message = message,
                Icon = icon,
                IconColor = iconColor,
                LinkUrl = linkUrl,
                IsRead = false,
                CreatedAt = DateTime.Now
            };

        // One user
        public async Task CreateAsync(string userId, string title, string message,
            string icon = "ri-bell-line", string iconColor = "text-blue-600",
            string? linkUrl = null)
        {
            if (string.IsNullOrEmpty(userId)) return;
            _context.Notifications.Add(Build(userId, title, message, icon, iconColor, linkUrl));
            await _context.SaveChangesAsync();
        }

        // Every resident (notices, emergency alerts)
        public async Task CreateForAllResidentsAsync(string title, string message,
            string icon = "ri-bell-line", string iconColor = "text-blue-600",
            string? linkUrl = null)
        {
            var userIds = await _context.Residents
                .Where(r => r.UserId != null)
                .Select(r => r.UserId!)
                .Distinct()
                .ToListAsync();

            foreach (var id in userIds)
                _context.Notifications.Add(Build(id, title, message, icon, iconColor, linkUrl));

            await _context.SaveChangesAsync();
        }

        // Only the residents living in one flat (bills)
        public async Task CreateForFlatResidentsAsync(int flatId, string title, string message,
            string icon = "ri-bell-line", string iconColor = "text-blue-600",
            string? linkUrl = null)
        {
            var userIds = await _context.Residents
                .Where(r => r.FlatId == flatId && r.UserId != null)
                .Select(r => r.UserId!)
                .Distinct()
                .ToListAsync();

            foreach (var id in userIds)
                _context.Notifications.Add(Build(id, title, message, icon, iconColor, linkUrl));

            await _context.SaveChangesAsync();
        }

        public async Task<int> GetUnreadCountAsync(string userId) =>
            await _context.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);

        public async Task<List<Notification>> GetRecentAsync(string userId, int count = 10) =>
            await _context.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(count)
                .ToListAsync();

        // Scoped to the owner so one user can't mark another user's notification
        public async Task MarkReadAsync(int notificationId, string userId)
        {
            var n = await _context.Notifications
                .FirstOrDefaultAsync(x => x.NotificationId == notificationId && x.UserId == userId);
            if (n != null) { n.IsRead = true; await _context.SaveChangesAsync(); }
        }

        public async Task MarkAllReadAsync(string userId)
        {
            await _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        }
    }
}
