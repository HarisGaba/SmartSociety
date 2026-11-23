using Microsoft.EntityFrameworkCore;
using SmartSociety.Data;
using Microsoft.AspNetCore.Identity;
using SmartSociety.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SmartSociety.Services;


namespace SmartSociety.Controllers
{
    [Authorize(Roles = "Resident")]
    public partial class ResidentController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly EmailService _emailService;
        private readonly NotificationService _notifService;
        private readonly IWebHostEnvironment _env;

        // Reads the first bytes of the upload and checks the JPEG / PNG signature.
        private static async Task<bool> IsRealImageAsync(IFormFile file, string extension)
        {
            var header = new byte[8];
            using var s = file.OpenReadStream();
            int read = await s.ReadAsync(header.AsMemory(0, 8));
            if (extension == ".png")
                return read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
            return read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        }

        public ResidentController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            EmailService emailService,
            NotificationService notifService,
            IWebHostEnvironment env)
        {
            _env = env;
            _userManager = userManager;
            _context = context;
            _emailService = emailService;
            _notifService = notifService;
        }

        // Sends a bell notification to every admin account
        private async Task NotifyAdminsAsync(string title, string message,
            string icon, string iconColor, string link)
        {
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            foreach (var admin in admins)
            {
                await _notifService.CreateAsync(admin.Id, title, message, icon, iconColor, link);
            }
        }

        // Dashboard: alerts + this resident's own numbers
        public async Task<IActionResult> Index()
        {
            var activeAlerts = await _context.EmergencyAlerts
                .Where(a => a.IsActive)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            ViewBag.EmergencyAlerts = activeAlerts;

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var resident = await _context.Residents
                .Include(r => r.Flat)
                .FirstOrDefaultAsync(r => r.UserId == user.Id);

            ViewBag.FirstName = user.FullName?.Split(' ').FirstOrDefault() ?? user.UserName;
            ViewBag.HasFlat = resident?.Flat != null;
            ViewBag.FlatLabel = resident?.Flat != null
                ? $"Block {resident.Flat.BlockName} - Flat {resident.Flat.FlatNumber}"
                : "Not assigned";

            if (resident != null)
            {
                ViewBag.UnpaidBills = await _context.MaintenanceBills
                    .CountAsync(b => b.FlatId == resident.FlatId && b.PaymentStatus != "Paid");

                ViewBag.OpenComplaints = await _context.Complaints
                    .CountAsync(c => c.ResidentId == resident.ResidentId && c.Status != "Resolved");

                ViewBag.ActiveVisitors = await _context.Visitors
                    .CountAsync(v => v.FlatId == resident.FlatId && !v.IsUsed && v.ValidUntil >= DateTime.Now);

                ViewBag.BookingCount = await _context.AmenityBookings
                    .CountAsync(b => b.ResidentId == resident.ResidentId);

                ViewBag.VehicleCount = await _context.Vehicles
                    .CountAsync(v => v.ResidentId == resident.ResidentId);
            }
            else
            {
                ViewBag.UnpaidBills = 0;
                ViewBag.OpenComplaints = 0;
                ViewBag.ActiveVisitors = 0;
                ViewBag.BookingCount = 0;
                ViewBag.VehicleCount = 0;
            }

            return View();
        }

    }



}
