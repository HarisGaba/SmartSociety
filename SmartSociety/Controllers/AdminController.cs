using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartSociety.Data;
using SmartSociety.Models;
using Microsoft.AspNetCore.Identity;
using System.Linq;
using SmartSociety.Services;


namespace SmartSociety.Controllers
{
    [Authorize(Roles = "Admin")]
    public partial class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly EmailService _emailService;
        private readonly NotificationService _notifService;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            EmailService emailService,
            NotificationService notifService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
            _notifService = notifService;
        }

        // Dashboard: stat cards + chart data
        public async Task<IActionResult> Index()
        {
            ViewBag.ResidentCount = await _context.Residents.CountAsync();
            ViewBag.FlatCount = await _context.Flats.CountAsync();
            ViewBag.VisitorCount = await _context.Visitors.CountAsync();
            ViewBag.VehicleCount = await _context.Vehicles.CountAsync();
            ViewBag.ActivePolls = await _context.Polls.CountAsync(p => p.IsActive);

            ViewBag.OpenComplaints = await _context.Complaints
                .CountAsync(c => c.Status != "Resolved");

            ViewBag.UnpaidBills = await _context.MaintenanceBills
                .CountAsync(b => b.PaymentStatus != "Paid");

            ViewBag.PendingBookings = await _context.AmenityBookings
                .CountAsync(b => b.Status == "Confirmed" && b.BookingDate >= DateTime.Today);

            // Billing chart: last 6 months, raised vs collected
            var firstMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);

            var bills = await _context.MaintenanceBills
                .Where(b => b.DueDate >= firstMonth)
                .ToListAsync();

            var months = Enumerable.Range(0, 6).Select(i =>
            {
                var start = firstMonth.AddMonths(i);
                var end = start.AddMonths(1);
                var inMonth = bills.Where(b => b.DueDate >= start && b.DueDate < end).ToList();
                return new
                {
                    Label = start.ToString("MMM"),
                    Raised = (int)inMonth.Sum(b => b.AmountDue),
                    Collected = (int)inMonth.Where(b => b.PaymentStatus == "Paid").Sum(b => b.AmountDue)
                };
            }).ToList();

            ViewBag.ChartLabels = System.Text.Json.JsonSerializer.Serialize(months.Select(m => m.Label));
            ViewBag.ChartRaised = System.Text.Json.JsonSerializer.Serialize(months.Select(m => m.Raised));
            ViewBag.ChartCollected = System.Text.Json.JsonSerializer.Serialize(months.Select(m => m.Collected));

            // Complaint doughnut
            ViewBag.ComplaintPending = await _context.Complaints.CountAsync(c => c.Status == "Pending");
            ViewBag.ComplaintInProgress = await _context.Complaints.CountAsync(c => c.Status == "In Progress");
            ViewBag.ComplaintResolved = await _context.Complaints.CountAsync(c => c.Status == "Resolved");

            return View();
        }

    }
}