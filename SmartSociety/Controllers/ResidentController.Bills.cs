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
        public async Task<IActionResult> MaintenanceBills()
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
                return View(new List<MaintenanceBill>());
            }

            var bills = await _context.MaintenanceBills
                .Where(b => b.FlatId == resident.FlatId)
                .OrderByDescending(b => b.DueDate)
                .ToListAsync();

            return View(bills);
        }

        public async Task<IActionResult> BillDetails(int id)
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
                return RedirectToAction("MaintenanceBills");
            }

            var bill = await _context.MaintenanceBills
                .FirstOrDefaultAsync(b =>
                    b.BillId == id &&
                    b.FlatId == resident.FlatId);

            if (bill == null)
            {
                return NotFound();
            }

            return View(bill);
        }
        // Payments Start
        [HttpGet]
        public async Task<IActionResult> PayBill(int id)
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

            var bill = await _context.MaintenanceBills
                .FirstOrDefaultAsync(b =>
                    b.BillId == id &&
                    b.FlatId == resident.FlatId);

            if (bill == null)
            {
                return NotFound();
            }

            if (bill.PaymentStatus == "Paid")
            {
                return RedirectToAction("BillDetails", new { id = bill.BillId });
            }

            return View(bill);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(int id)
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

            var bill = await _context.MaintenanceBills
                .FirstOrDefaultAsync(b =>
                    b.BillId == id &&
                    b.FlatId == resident.FlatId);

            if (bill == null)
            {
                return NotFound();
            }

            if (bill.PaymentStatus == "Paid")
            {
                return RedirectToAction("PaymentSuccess", new { id = bill.BillId });
            }

            // Simulated payment
            bill.PaymentStatus = "Paid";

            await _context.SaveChangesAsync();

            await NotifyAdminsAsync(
                "Bill Paid",
                $"Bill #{bill.BillId} (Rs. {bill.AmountDue:N0}) was paid by {user.FullName ?? user.UserName}.",
                "ri-bank-card-line", "text-emerald-600", "/Admin/MaintenanceBills");

            return RedirectToAction("PaymentSuccess", new
            {
                id = bill.BillId
            });
        }

        public async Task<IActionResult> PaymentSuccess(int id)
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

            var bill = await _context.MaintenanceBills
                .FirstOrDefaultAsync(b =>
                    b.BillId == id &&
                    b.FlatId == resident.FlatId);

            if (bill == null)
            {
                return NotFound();
            }

            return View(bill);
        }
        // PDF: receipt for paid bills, statement for unpaid bills
        public async Task<IActionResult> DownloadReceipt(int id)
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

            var bill = await _context.MaintenanceBills
                .Include(b => b.Flat)
                .FirstOrDefaultAsync(b =>
                    b.BillId == id &&
                    b.FlatId == resident.FlatId);

            if (bill == null)
            {
                return NotFound();
            }

            var pdfBytes = new BillPdfService().GenerateBillPdf(bill);

            return File(
                pdfBytes,
                "application/pdf",
                $"SmartSociety-Bill-{bill.BillId}.pdf");
        }

        // Payments End

    }
}
