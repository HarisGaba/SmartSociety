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
        public IActionResult CreateGuard()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateGuard(
            string fullName,
            string email,
            string phoneNumber,
            string password)
        {
            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(phoneNumber) ||
                string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "All fields are required.";
                return View();
            }

            var existingUser = await _userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                ViewBag.Error = "An account with this email already exists.";
                return View();
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                PhoneNumber = phoneNumber,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "Guard");

                return RedirectToAction("Index");
            }

            ViewBag.Error = string.Join(
                " ",
                result.Errors.Select(e => e.Description));

            return View();
        }

        // Guard Management End

        // Create Maintenance Staff Start

        [HttpGet]
        public IActionResult CreateMaintenanceStaff()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMaintenanceStaff(
            string fullName,
            string email,
            string phoneNumber,
            string password)
        {
            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(phoneNumber) ||
                string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "All fields are required.";
                return View();
            }

            var existingUser = await _userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                ViewBag.Error = "An account with this email already exists.";
                return View();
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                PhoneNumber = phoneNumber,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(
                    user,
                    "MaintenanceStaff");

                return RedirectToAction("Index");
            }

            ViewBag.Error = string.Join(
                " ",
                result.Errors.Select(e => e.Description));

            return View();
        }

        // Create Maintenance Staff End

        // Complaints Management Start

        // Staff Management Start
        public async Task<IActionResult> Staff()
        {
            var guards = await _userManager.GetUsersInRoleAsync("Guard");
            var maintenanceStaff =
                await _userManager.GetUsersInRoleAsync("MaintenanceStaff");

            ViewBag.Guards = guards;
            ViewBag.MaintenanceStaff = maintenanceStaff;

            return View();
        }
        // Staff Management End

        // Notices Start

    }
}
