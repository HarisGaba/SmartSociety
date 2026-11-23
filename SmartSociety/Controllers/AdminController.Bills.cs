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
        // Maintenance Bills Start
        public async Task<IActionResult> MaintenanceBills()
        {
            var bills = await _context.MaintenanceBills
                .Include(b => b.Flat)
                .OrderByDescending(b => b.DueDate)
                .ToListAsync();

            return View(bills);
        }

        // Edit Maintenance Bill Start
        [HttpGet]
        public async Task<IActionResult> EditMaintenanceBill(int id)
        {
            var bill = await _context.MaintenanceBills
                .Include(b => b.Flat)
                .FirstOrDefaultAsync(b => b.BillId == id);

            if (bill == null)
            {
                return NotFound();
            }

            return View(bill);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMaintenanceBill(
    int billId,
    DateTime dueDate,
    decimal waterCharges,
    decimal securityCharges,
    decimal repairCharges,
    string paymentStatus)
        {
            var bill = await _context.MaintenanceBills
                .FirstOrDefaultAsync(b => b.BillId == billId);

            if (bill == null)
            {
                return NotFound();
            }

            // Prevent negative charges
            if (waterCharges < 0 ||
                securityCharges < 0 ||
                repairCharges < 0)
            {
                ViewBag.Error = "Charges cannot be negative.";

                bill.DueDate = dueDate;
                bill.WaterCharges = waterCharges;
                bill.SecurityCharges = securityCharges;
                bill.RepairCharges = repairCharges;
                bill.PaymentStatus = paymentStatus;

                return View(bill);
            }

            // Calculate remaining amount automatically
            decimal amountDue =
                waterCharges +
                securityCharges +
                repairCharges;

            bill.DueDate = dueDate;
            bill.WaterCharges = waterCharges;
            bill.SecurityCharges = securityCharges;
            bill.RepairCharges = repairCharges;
            bill.AmountDue = amountDue;
            bill.PaymentStatus = paymentStatus;

            await _context.SaveChangesAsync();

            return RedirectToAction("MaintenanceBills");
        }
        // Edit Maintenance Bill End

        // Create Maintenance Bill Start
        [HttpGet]
        public async Task<IActionResult> CreateMaintenanceBill()
        {
            var flats = await _context.Flats
                .OrderBy(f => f.BlockName)
                .ThenBy(f => f.FlatNumber)
                .ToListAsync();

            ViewBag.Flats = flats;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMaintenanceBill(
    int flatId,
    DateTime dueDate,
    decimal waterCharges,
    decimal securityCharges,
    decimal repairCharges)
        {
            var flat = await _context.Flats
                .FirstOrDefaultAsync(f => f.FlatId == flatId);

            if (flat == null)
            {
                ViewBag.Error = "Selected flat does not exist.";

                ViewBag.Flats = await _context.Flats
                    .OrderBy(f => f.BlockName)
                    .ThenBy(f => f.FlatNumber)
                    .ToListAsync();

                return View();
            }

            decimal amountDue =
                waterCharges +
                securityCharges +
                repairCharges;

            var bill = new MaintenanceBill
            {
                FlatId = flatId,
                AmountDue = amountDue,
                DueDate = dueDate,
                PaymentStatus = "Pending",
                WaterCharges = waterCharges,
                SecurityCharges = securityCharges,
                RepairCharges = repairCharges
            };

            _context.MaintenanceBills.Add(bill);

            await _context.SaveChangesAsync();

            // Notify the residents of this flat (bell + email)
            var billResidents = await _context.Residents
                .Include(r => r.User)
                .Where(r => r.FlatId == bill.FlatId)
                .ToListAsync();

            var billFlatLabel = $"Block {flat.BlockName} - Flat {flat.FlatNumber}";
            var billAmount = bill.AmountDue;
            var billDue = bill.DueDate.ToString("dd MMM yyyy");

            await _notifService.CreateForFlatResidentsAsync(
                bill.FlatId,
                "New Maintenance Bill",
                $"A bill of Rs. {billAmount:N0} was generated. Due {billDue}.",
                "ri-bill-line", "text-emerald-600", "/Resident/MaintenanceBills");

            foreach (var res in billResidents.Where(r => !string.IsNullOrEmpty(r.User?.Email)))
            {
                var toEmail = res.User!.Email!;
                var toName = res.User.FullName ?? res.User.UserName ?? "Resident";
                _emailService.Enqueue(() => _emailService.SendBillCreatedAsync(
                    toEmail, toName, billFlatLabel, billAmount, billDue));
            }

            return RedirectToAction("MaintenanceBills");
        }
        // Create Maintenance Bill End

        // Maintenance Bills End

        // Guard Management Start

    }
}
