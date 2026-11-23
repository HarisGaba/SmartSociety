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
        public async Task<IActionResult> Flats()
        {
            var flats = await _context.Flats
                .OrderBy(f => f.BlockName)
                .ThenBy(f => f.FlatNumber)
                .ToListAsync();

            return View(flats);
        }

        // Create Flat Start
        [HttpGet]
        public IActionResult CreateFlat()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFlat(
            string blockName,
            string flatNumber,
            string occupancyType)
        {
            if (string.IsNullOrWhiteSpace(blockName) ||
                string.IsNullOrWhiteSpace(flatNumber) ||
                string.IsNullOrWhiteSpace(occupancyType))
            {
                ViewBag.Error = "All fields are required.";
                return View();
            }

            var flat = new Flat
            {
                BlockName = blockName,
                FlatNumber = flatNumber,
                OccupancyType = occupancyType
            };

            _context.Flats.Add(flat);

            await _context.SaveChangesAsync();

            return RedirectToAction("Flats");
        }
        // Create Flat End

        // Edit Flat Start
        [HttpGet]
        public async Task<IActionResult> EditFlat(int id)
        {
            var flat = await _context.Flats.FindAsync(id);

            if (flat == null)
            {
                return NotFound();
            }

            return View(flat);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditFlat(
            int flatId,
            string blockName,
            string flatNumber,
            string occupancyType)
        {
            var flat = await _context.Flats.FindAsync(flatId);

            if (flat == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(blockName) ||
                string.IsNullOrWhiteSpace(flatNumber) ||
                string.IsNullOrWhiteSpace(occupancyType))
            {
                ViewBag.Error = "All fields are required.";

                return View(flat);
            }

            flat.BlockName = blockName;
            flat.FlatNumber = flatNumber;
            flat.OccupancyType = occupancyType;

            await _context.SaveChangesAsync();

            return RedirectToAction("Flats");
        }
        // Edit Flat End

        // Delete Flat Start
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFlat(int id)
        {
            var flat = await _context.Flats
                .Include(f => f.Residents)
                .Include(f => f.MaintenanceBills)
                .Include(f => f.Visitors)
                .FirstOrDefaultAsync(f => f.FlatId == id);

            if (flat == null)
            {
                return NotFound();
            }

            if (flat.Residents.Any() ||
                flat.MaintenanceBills.Any() ||
                flat.Visitors.Any())
            {
                TempData["Error"] =
                    "This flat cannot be deleted because it has residents, bills, or visitors associated with it.";

                return RedirectToAction("Flats");
            }

            _context.Flats.Remove(flat);

            await _context.SaveChangesAsync();

            return RedirectToAction("Flats");
        }
        // Delete Flat End

        // Resident Management Start
        public async Task<IActionResult> Residents()
        {
            var residents = await _context.Residents
                .Include(r => r.User)
                .Include(r => r.Flat)
                .OrderBy(r => r.User!.UserName)
                .ToListAsync();

            return View(residents);
        }
        // Resident Management End

        // Assign Flat Start
        [HttpGet]
        public async Task<IActionResult> AssignFlat(int id)
        {
            var resident = await _context.Residents
                .Include(r => r.User)
                .Include(r => r.Flat)
                .FirstOrDefaultAsync(r => r.ResidentId == id);

            if (resident == null)
            {
                return NotFound();
            }

            var flats = await _context.Flats
                .Where(f =>
                    f.OccupancyType == "Vacant" ||
                    f.FlatId == resident.FlatId ||
                    !_context.Residents.Any(r => r.FlatId == f.FlatId))
                .OrderBy(f => f.BlockName)
                .ThenBy(f => f.FlatNumber)
                .ToListAsync();

            ViewBag.Flats = flats;

            return View(resident);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignFlat(int residentId, int flatId)
        {
            var resident = await _context.Residents
                .Include(r => r.Flat)
                .FirstOrDefaultAsync(r => r.ResidentId == residentId);

            if (resident == null)
            {
                return NotFound();
            }

            var newFlat = await _context.Flats
                .FirstOrDefaultAsync(f => f.FlatId == flatId);

            if (newFlat == null)
            {
                return NotFound();
            }

            // Remove resident from their previous flat
            if (resident.Flat != null && resident.Flat.FlatId != newFlat.FlatId)
            {
                var previousFlat = resident.Flat;

                var otherResidents = await _context.Residents
                    .Where(r =>
                        r.FlatId == previousFlat.FlatId &&
                        r.ResidentId != resident.ResidentId)
                    .ToListAsync();

                if (!otherResidents.Any())
                {
                    previousFlat.OccupancyType = "Vacant";
                }
            }

            // Assign resident to new flat
            resident.FlatId = newFlat.FlatId;

            // Automatically determine occupancy
            if (resident.ResidentType.Equals(
                "Owner",
                StringComparison.OrdinalIgnoreCase))
            {
                newFlat.OccupancyType = "Owner";
            }
            else if (resident.ResidentType.Equals(
                "Tenant",
                StringComparison.OrdinalIgnoreCase))
            {
                newFlat.OccupancyType = "Rented";
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Residents");
        }
        // Assign Flat End

        // Visitor Management Start

    }
}
