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
    public partial class AdminController
    {
        public async Task<IActionResult> Complaints()
        {
            var complaints = await _context.Complaints
                .Include(c => c.Resident)
                .ThenInclude(r => r!.User)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return View(complaints);
        }

        [HttpGet]
        public async Task<IActionResult> AssignComplaint(int id)
        {
            var complaint = await _context.Complaints
                .Include(c => c.Resident)
                .ThenInclude(r => r!.User)
                .FirstOrDefaultAsync(c => c.ComplaintId == id);

            if (complaint == null)
            {
                return NotFound();
            }

            var staff = await _userManager.GetUsersInRoleAsync("MaintenanceStaff");

            ViewBag.Staff = staff;

            return View(complaint);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignComplaint(
            int complaintId,
            string assignedStaffId)
        {
            var complaint = await _context.Complaints
                .FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

            if (complaint == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(assignedStaffId))
            {
                TempData["Error"] = "Please select a maintenance staff member.";

                return RedirectToAction("Complaints");
            }

            var staff = await _userManager.FindByIdAsync(assignedStaffId);

            if (staff == null ||
                !await _userManager.IsInRoleAsync(staff, "MaintenanceStaff"))
            {
                TempData["Error"] = "Invalid maintenance staff member.";

                return RedirectToAction("Complaints");
            }

            complaint.AssignedStaffId = assignedStaffId;

            if (complaint.Status == "Pending")
            {
                complaint.Status = "In Progress";
            }

            await _context.SaveChangesAsync();

            // Notify the resident and the assigned staff member
            var assignedResident = await _context.Residents
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.ResidentId == complaint.ResidentId);

            if (assignedResident != null)
            {
                await _notifService.CreateAsync(
                    assignedResident.UserId,
                    "Complaint Assigned",
                    $"Your {complaint.Category} complaint was assigned to maintenance staff.",
                    "ri-customer-service-2-line", "text-amber-600", "/Resident/Complaints");

                if (!string.IsNullOrEmpty(assignedResident.User?.Email))
                {
                    var toEmail = assignedResident.User!.Email!;
                    var toName = assignedResident.User.FullName ?? assignedResident.User.UserName ?? "Resident";
                    var category = complaint.Category;
                    var details = complaint.Description;
                    _emailService.Enqueue(() => _emailService.SendComplaintAssignedAsync(
                        toEmail, toName, category, details, "In Progress"));
                }
            }

            await _notifService.CreateAsync(
                assignedStaffId,
                "New Complaint Assigned",
                $"A {complaint.Category} complaint was assigned to you.",
                "ri-tools-line", "text-emerald-600", "/Maintenance/Complaints");

            return RedirectToAction("Complaints");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateComplaintStatus(
        int complaintId,
        string status)
        {
            var complaint = await _context.Complaints
                .FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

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
                var resolvedResident = await _context.Residents
                    .Include(r => r.User)
                    .FirstOrDefaultAsync(r => r.ResidentId == complaint.ResidentId);

                if (resolvedResident != null)
                {
                    await _notifService.CreateAsync(
                        resolvedResident.UserId,
                        "Complaint Resolved",
                        $"Your {complaint.Category} complaint was marked resolved.",
                        "ri-checkbox-circle-line", "text-emerald-600", "/Resident/Complaints");

                    if (!string.IsNullOrEmpty(resolvedResident.User?.Email))
                    {
                        var toEmail = resolvedResident.User!.Email!;
                        var toName = resolvedResident.User.FullName ?? resolvedResident.User.UserName ?? "Resident";
                        var category = complaint.Category;
                        var details = complaint.Description;
                        _emailService.Enqueue(() => _emailService.SendComplaintResolvedAsync(
                            toEmail, toName, category, details));
                    }
                }
            }

            return RedirectToAction("Complaints");
        }

        // Complaints Management End

    }
}
