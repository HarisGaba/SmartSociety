using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartSociety.Data;
using SmartSociety.Models;
using SmartSociety.Services;

namespace SmartSociety.Controllers
{
    [Authorize(Roles = "MaintenanceStaff")]
    public class MaintenanceController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly EmailService _emailService;
        private readonly NotificationService _notifService;

        public MaintenanceController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            EmailService emailService,
            NotificationService notifService)
        {
            _userManager = userManager;
            _context = context;
            _emailService = emailService;
            _notifService = notifService;
        }

        // Dashboard: this staff member's workload
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var statuses = await _context.Complaints
                .Where(c => c.AssignedStaffId == user.Id)
                .Select(c => c.Status)
                .ToListAsync();

            ViewBag.AssignedCount = statuses.Count;
            ViewBag.PendingCount = statuses.Count(s => s == "Pending");
            ViewBag.InProgressCount = statuses.Count(s => s == "In Progress");

            return View();
        }

        // Assigned Complaints Start

        public async Task<IActionResult> Complaints()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var complaints = await _context.Complaints
                .Include(c => c.Resident)
                .ThenInclude(r => r!.User)
                .Include(c => c.Resident)
                .ThenInclude(r => r!.Flat)
                .Where(c => c.AssignedStaffId == user.Id)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
            return View(complaints);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateComplaintStatus(
    int complaintId,
    string status)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var complaint = await _context.Complaints
                .FirstOrDefaultAsync(c =>
                    c.ComplaintId == complaintId &&
                    c.AssignedStaffId == user.Id);

            if (complaint == null)
            {
                return NotFound();
            }

            if (status != "Pending" &&
                status != "In Progress" &&
                status != "Resolved")
            {
                return BadRequest();
            }

            complaint.Status = status;

            await _context.SaveChangesAsync();

            if (status == "Resolved")
            {
                var resident = await _context.Residents
                    .Include(r => r.User)
                    .FirstOrDefaultAsync(r => r.ResidentId == complaint.ResidentId);

                if (resident != null)
                {
                    await _notifService.CreateAsync(
                        resident.UserId,
                        "Complaint Resolved",
                        $"Your {complaint.Category} complaint was marked resolved.",
                        "ri-checkbox-circle-line", "text-emerald-600", "/Resident/Complaints");

                    if (!string.IsNullOrEmpty(resident.User?.Email))
                    {
                        var toEmail = resident.User!.Email!;
                        var toName = resident.User.FullName ?? resident.User.UserName ?? "Resident";
                        var category = complaint.Category;
                        var details = complaint.Description;
                        _emailService.Enqueue(() => _emailService.SendComplaintResolvedAsync(
                            toEmail, toName, category, details));
                    }
                }

                var admins = await _userManager.GetUsersInRoleAsync("Admin");
                foreach (var admin in admins)
                {
                    await _notifService.CreateAsync(
                        admin.Id,
                        "Complaint Resolved",
                        $"{user.FullName ?? user.UserName} resolved a {complaint.Category} complaint.",
                        "ri-checkbox-circle-line", "text-emerald-600", "/Admin/Complaints");
                }
            }

            return RedirectToAction("Complaints");
        }

        // Assigned Complaints End
    }
}
