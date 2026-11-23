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
        [HttpGet]
        public IActionResult CreateNotice()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateNotice(
            string title,
            string description,
            bool isPublished)
        {
            if (string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(description))
            {
                ViewBag.Error = "Title and description are required.";
                return View();
            }

            var notice = new Notice
            {
                Title = title,
                Description = description,
                CreatedAt = DateTime.Now,
                IsPublished = isPublished
            };

            _context.Notices.Add(notice);

            await _context.SaveChangesAsync();

            if (notice.IsPublished)
            {
                await _notifService.CreateForAllResidentsAsync(
                    "New Notice Posted", notice.Title,
                    "ri-megaphone-line", "text-sky-600", "/Resident/Notices");
            }

            return RedirectToAction("Notices");
        }

        public async Task<IActionResult> Notices()
        {
            var notices = await _context.Notices
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return View(notices);
        }

        // Notices End

        // Edit Notice Start

        [HttpGet]
        public async Task<IActionResult> EditNotice(int id)
        {
            var notice = await _context.Notices
                .FirstOrDefaultAsync(n => n.NoticeId == id);

            if (notice == null)
            {
                return NotFound();
            }

            return View(notice);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditNotice(
            int noticeId,
            string title,
            string description,
            bool isPublished)
        {
            var notice = await _context.Notices
                .FirstOrDefaultAsync(n => n.NoticeId == noticeId);

            if (notice == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(description))
            {
                ViewBag.Error = "Title and description are required.";
                return View(notice);
            }

            notice.Title = title;
            notice.Description = description;
            notice.IsPublished = isPublished;

            await _context.SaveChangesAsync();

            return RedirectToAction("Notices");
        }

        // Edit Notice End

        // Delete Notice Start

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteNotice(int id)
        {
            var notice = await _context.Notices
                .FirstOrDefaultAsync(n => n.NoticeId == id);

            if (notice == null)
            {
                return NotFound();
            }

            _context.Notices.Remove(notice);

            await _context.SaveChangesAsync();

            return RedirectToAction("Notices");
        }

        // Delete Notice End

    }
}
