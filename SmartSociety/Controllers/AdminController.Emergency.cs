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
        // Emergency Contacts Start
        public async Task<IActionResult> EmergencyContacts()
        {
            var contacts = await _context.EmergencyContacts
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(contacts);
        }
        // Create
        [HttpGet]
        public IActionResult CreateEmergencyContact()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEmergencyContact(
            string name,
            string phoneNumber,
            string? description)
        {
            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(phoneNumber))
            {
                ViewBag.Error = "Name and phone number are required.";
                return View();
            }

            var contact = new EmergencyContact
            {
                Name = name,
                PhoneNumber = phoneNumber,
                Description = description,
                IsActive = true
            };

            _context.EmergencyContacts.Add(contact);

            await _context.SaveChangesAsync();

            return RedirectToAction("EmergencyContacts");
        }

        // Edit
        [HttpGet]
        public async Task<IActionResult> EditEmergencyContact(int id)
        {
            var contact = await _context.EmergencyContacts
                .FindAsync(id);

            if (contact == null)
            {
                return NotFound();
            }

            return View(contact);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditEmergencyContact(
            int id,
            string name,
            string phoneNumber,
            string? description)
        {
            var contact = await _context.EmergencyContacts
                .FindAsync(id);

            if (contact == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(phoneNumber))
            {
                ViewBag.Error = "Name and phone number are required.";
                return View(contact);
            }

            contact.Name = name;
            contact.PhoneNumber = phoneNumber;
            contact.Description = description;

            await _context.SaveChangesAsync();

            return RedirectToAction("EmergencyContacts");
        }
        // Toggle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleEmergencyContact(int id)
        {
            var contact = await _context.EmergencyContacts
                .FindAsync(id);

            if (contact == null)
            {
                return NotFound();
            }

            contact.IsActive = !contact.IsActive;

            await _context.SaveChangesAsync();

            return RedirectToAction("EmergencyContacts");
        }
        // Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteEmergencyContact(int id)
        {
            var contact = await _context.EmergencyContacts
                .FindAsync(id);

            if (contact == null)
            {
                return NotFound();
            }

            _context.EmergencyContacts.Remove(contact);

            await _context.SaveChangesAsync();

            return RedirectToAction("EmergencyContacts");
        }
        // Alerts
        public async Task<IActionResult> EmergencyAlerts()
        {
            var alerts = await _context.EmergencyAlerts
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            return View(alerts);
        }

        [HttpGet]
        public IActionResult CreateEmergencyAlert()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEmergencyAlert(
            string title,
            string message)
        {
            if (string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(message))
            {
                ViewBag.Error = "Title and message are required.";
                return View();
            }

            var alert = new EmergencyAlert
            {
                Title = title,
                Message = message,
                CreatedAt = DateTime.Now,
                IsActive = true
            };

            _context.EmergencyAlerts.Add(alert);

            await _context.SaveChangesAsync();

            await _notifService.CreateForAllResidentsAsync(
                "Emergency: " + alert.Title, alert.Message,
                "ri-alarm-warning-line", "text-red-600", "/Resident/Index");

            var alertTitle = alert.Title;
            var alertMessage = alert.Message;
            var alertPeople = await _context.Residents
                .Include(r => r.User)
                .Where(r => r.User != null && r.User.Email != null)
                .ToListAsync();

            foreach (var person in alertPeople)
            {
                var toEmail = person.User!.Email!;
                var toName = person.User.FullName ?? person.User.UserName ?? "Resident";
                _emailService.Enqueue(() => _emailService.SendEmergencyAlertAsync(
                    toEmail, toName, alertTitle, alertMessage));
            }

            return RedirectToAction("EmergencyAlerts");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateEmergencyAlert(int id)
        {
            var alert = await _context.EmergencyAlerts.FindAsync(id);

            if (alert != null)
            {
                alert.IsActive = false;
                await _context.SaveChangesAsync();
                TempData["Success"] = "Emergency alert marked as resolved.";
            }

            return RedirectToAction("EmergencyAlerts");
        }
        // Emergency Contacts End

    }
}
