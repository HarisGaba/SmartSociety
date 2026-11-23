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
        // Vehicle Start
        public async Task<IActionResult> Vehicles()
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
                return View(new List<Vehicle>());
            }

            var vehicles = await _context.Vehicles
                .Where(v => v.ResidentId == resident.ResidentId)
                .OrderBy(v => v.VehicleType)
                .ToListAsync();

            return View(vehicles);
        }
        [HttpGet]
        public IActionResult AddVehicle()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVehicle(
            string vehicleType,
            string make,
            string model,
            string registrationNumber,
            string? color)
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

            if (string.IsNullOrWhiteSpace(vehicleType) ||
                string.IsNullOrWhiteSpace(make) ||
                string.IsNullOrWhiteSpace(model) ||
                string.IsNullOrWhiteSpace(registrationNumber))
            {
                ViewBag.Error = "Vehicle type, make, model and registration number are required.";
                return View();
            }

            var vehicle = new Vehicle
            {
                ResidentId = resident.ResidentId,
                VehicleType = vehicleType,
                Make = make,
                Model = model,
                RegistrationNumber = registrationNumber,
                Color = color
            };

            _context.Vehicles.Add(vehicle);

            await _context.SaveChangesAsync();

            return RedirectToAction("Vehicles");
        }

        [HttpGet]
        public async Task<IActionResult> EditVehicle(int id)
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

            var vehicle = await _context.Vehicles
                .FirstOrDefaultAsync(v =>
                    v.VehicleId == id &&
                    v.ResidentId == resident.ResidentId);

            if (vehicle == null)
            {
                return NotFound();
            }

            return View(vehicle);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditVehicle(
            int id,
            string vehicleType,
            string make,
            string model,
            string registrationNumber,
            string? color)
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

            var vehicle = await _context.Vehicles
                .FirstOrDefaultAsync(v =>
                    v.VehicleId == id &&
                    v.ResidentId == resident.ResidentId);

            if (vehicle == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(vehicleType) ||
                string.IsNullOrWhiteSpace(make) ||
                string.IsNullOrWhiteSpace(model) ||
                string.IsNullOrWhiteSpace(registrationNumber))
            {
                ViewBag.Error =
                    "Vehicle type, make, model and registration number are required.";

                return View(vehicle);
            }

            vehicle.VehicleType = vehicleType;
            vehicle.Make = make;
            vehicle.Model = model;
            vehicle.RegistrationNumber = registrationNumber;
            vehicle.Color = color;

            await _context.SaveChangesAsync();

            return RedirectToAction("Vehicles");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVehicle(int id)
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

            var vehicle = await _context.Vehicles
                .FirstOrDefaultAsync(v =>
                    v.VehicleId == id &&
                    v.ResidentId == resident.ResidentId);

            if (vehicle == null)
            {
                return NotFound();
            }

            _context.Vehicles.Remove(vehicle);

            await _context.SaveChangesAsync();

            return RedirectToAction("Vehicles");
        }
        // Vehicle End

    }
}
