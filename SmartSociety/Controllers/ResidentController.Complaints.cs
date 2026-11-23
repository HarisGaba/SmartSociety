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
    public partial class ResidentController
    {
        public async Task<IActionResult> Complaints()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var resident = await _context.Residents
                .FirstOrDefaultAsync(r => r.UserId == user.Id);

            if (resident == null)
            {
                return View(new List<Complaint>());
            }

            var complaints = await _context.Complaints
                .Where(c => c.ResidentId == resident.ResidentId)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return View(complaints);
        }

        [HttpGet]
        public IActionResult CreateComplaint()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateComplaint(
    string category,
    string description,
    IFormFile? photo)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var resident = await _context.Residents
                .FirstOrDefaultAsync(r => r.UserId == user.Id);

            if (resident == null)
            {
                return RedirectToAction("MyFlat");
            }

            if (string.IsNullOrWhiteSpace(category) ||
                string.IsNullOrWhiteSpace(description))
            {
                ViewBag.Error = "Category and description are required.";
                return View();
            }

            string? photoPath = null;

            if (photo != null && photo.Length > 0)
            {
                var allowedExtensions = new[]
                {
            ".jpg",
            ".jpeg",
            ".png"
        };

                var extension = Path.GetExtension(photo.FileName)
                    .ToLowerInvariant();

                if (!allowedExtensions.Contains(extension))
                {
                    ViewBag.Error = "Only JPG, JPEG and PNG images are allowed.";
                    return View();
                }

                if (photo.Length > 5 * 1024 * 1024)
                {
                    ViewBag.Error = "Photo size must be less than 5 MB.";
                    return View();
                }

                // Check the file's real content, not just its extension
                if (!await IsRealImageAsync(photo, extension))
                {
                    ViewBag.Error = "The uploaded file is not a valid JPG or PNG image.";
                    return View();
                }

                var uploadsFolder = Path.Combine(
                    _env.WebRootPath,
                    "uploads",
                    "complaints");

                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                var uniqueFileName =
                    Guid.NewGuid().ToString() + extension;

                var filePath = Path.Combine(
                    uploadsFolder,
                    uniqueFileName);

                using (var stream = new FileStream(
                    filePath,
                    FileMode.Create))
                {
                    await photo.CopyToAsync(stream);
                }

                photoPath =
                    "/uploads/complaints/" + uniqueFileName;
            }

            var complaint = new Complaint
            {
                ResidentId = resident.ResidentId,
                Category = category,
                Description = description,
                Status = "Pending",
                PhotoPath = photoPath,
                CreatedAt = DateTime.Now
            };

            _context.Complaints.Add(complaint);

            await _context.SaveChangesAsync();

            await NotifyAdminsAsync(
                "New Complaint Filed",
                $"{category} complaint from {user.FullName ?? user.UserName}.",
                "ri-customer-service-2-line", "text-amber-600", "/Admin/Complaints");

            return RedirectToAction("Complaints");
        }

        // Complaints End

    }
}
