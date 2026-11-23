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
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            return View(user);
        }
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(
            string fullName,
            string phoneNumber,
            string? currentPassword,
            string? newPassword,
            string? confirmPassword)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(phoneNumber))
            {
                ViewBag.Error = "Full name and phone number are required.";
                return View(user);
            }

            // Optional password change (only when a new password was typed)
            var changingPassword = !string.IsNullOrEmpty(newPassword);

            if (changingPassword)
            {
                if (string.IsNullOrEmpty(currentPassword))
                {
                    ViewBag.Error = "Enter your current password to set a new one.";
                    return View(user);
                }

                if (newPassword != confirmPassword)
                {
                    ViewBag.Error = "The new password and its confirmation do not match.";
                    return View(user);
                }
            }

            user.FullName = fullName;
            user.PhoneNumber = phoneNumber;

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                if (changingPassword)
                {
                    var pwResult = await _userManager.ChangePasswordAsync(
                        user, currentPassword!, newPassword!);

                    if (!pwResult.Succeeded)
                    {
                        ViewBag.Error = "Profile saved, but the password was not changed: " +
                            string.Join(" ", pwResult.Errors.Select(e => e.Description));
                        return View(user);
                    }
                }

                TempData["Success"] = changingPassword
                    ? "Profile and password updated."
                    : "Profile updated.";

                return RedirectToAction("Profile");
            }

            ViewBag.Error = string.Join(
                " ",
                result.Errors.Select(e => e.Description));

            return View(user);
        }

        public async Task<IActionResult> MyFlat()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var resident = await _context.Residents
                .Include(r => r.Flat)
                .FirstOrDefaultAsync(r => r.UserId == user.Id);

            if (resident == null)
            {
                return View(null);
            }

            return View(resident);
        }

    }
}
