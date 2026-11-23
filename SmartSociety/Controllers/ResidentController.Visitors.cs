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
        public async Task<IActionResult> Visitors()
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
                return View(new List<Visitor>());
            }

            var visitors = await _context.Visitors
                .Where(v => v.FlatId == resident.FlatId)
                .OrderByDescending(v => v.ValidFrom)
                .ToListAsync();

            return View(visitors);
        }

        [HttpGet]
        public IActionResult RegisterVisitor()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterVisitor(
         string visitorName,
         string phone,
         string vehicleNumber,
         DateTime validFrom,
         DateTime validUntil)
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

            if (string.IsNullOrWhiteSpace(visitorName) ||
                string.IsNullOrWhiteSpace(phone))
            {
                ViewBag.Error = "Visitor name and phone number are required.";
                return View();
            }

            if (validUntil <= validFrom)
            {
                ViewBag.Error = "Valid until must be later than valid from.";
                return View();
            }

            var gatePassCode =
                Guid.NewGuid().ToString("N")[..8].ToUpper();

            if (resident.FlatId == null)
            {
                ViewBag.Error = "You must be assigned to a flat before registering a visitor.";
                return View();
            }

            var visitor = new Visitor
            {
                FlatId = resident.FlatId.Value,
                VisitorName = visitorName,
                Phone = phone,
                VehicleNumber = vehicleNumber ?? string.Empty,
                GatePassCode = gatePassCode,
                ValidFrom = validFrom,
                ValidUntil = validUntil,
                IsUsed = false
            };

            _context.Visitors.Add(visitor);

            await _context.SaveChangesAsync();

            await _notifService.CreateAsync(
                user.Id,
                "Visitor Pass Created",
                $"Gate pass for {visitor.VisitorName} is ready. Code: {visitor.GatePassCode}",
                "ri-user-received-line", "text-violet-600",
                $"/Resident/VisitorPass/{visitor.VisitorId}");

            if (!string.IsNullOrEmpty(user.Email))
            {
                var toEmail = user.Email;
                var toName = user.FullName ?? user.UserName ?? "Resident";
                var vName = visitor.VisitorName;
                var vCode = visitor.GatePassCode;
                var vFrom = visitor.ValidFrom.ToString("dd MMM yyyy hh:mm tt");
                var vUntil = visitor.ValidUntil.ToString("dd MMM yyyy hh:mm tt");
                _emailService.Enqueue(() => _emailService.SendVisitorPassAsync(
                    toEmail, toName, vName, vCode, vFrom, vUntil));
            }

            return RedirectToAction("VisitorPass", new { id = visitor.VisitorId });
        }

        // Printable gate pass with QR code
        public async Task<IActionResult> VisitorPass(int id)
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

            var visitor = await _context.Visitors
                .Include(v => v.Flat)
                .FirstOrDefaultAsync(v =>
                    v.VisitorId == id &&
                    v.FlatId == resident.FlatId);

            if (visitor == null)
            {
                return NotFound();
            }

            ViewBag.QrDataUri = new QrCodeService().GenerateQrDataUri(visitor.GatePassCode);

            return View(visitor);
        }

        // Complaints Start

    }
}
