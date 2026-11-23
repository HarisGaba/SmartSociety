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
        // Amenities Start
        public async Task<IActionResult> Amenities()
        {
            var amenities = await _context.Amenities
                .OrderBy(a => a.Name)
                .ToListAsync();

            return View(amenities);
        }

        // Create
        [HttpGet]
        public IActionResult CreateAmenity()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAmenity(
            string name,
            string description)
        {
            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(description))
            {
                ViewBag.Error = "Name and description are required.";
                return View();
            }

            var amenity = new Amenity
            {
                Name = name,
                Description = description
            };

            _context.Amenities.Add(amenity);

            await _context.SaveChangesAsync();

            return RedirectToAction("Amenities");
        }

        // Amenity Bookings
        public async Task<IActionResult> AmenityBookings()
        {
            var bookings = await _context.AmenityBookings
                .Include(b => b.Amenity)
                .Include(b => b.Resident)
                    .ThenInclude(r => r.User)
                .OrderByDescending(b => b.BookingDate)
                .ThenBy(b => b.StartTime)
                .ToListAsync();

            return View(bookings);
        }

        // Cancel Booking
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAmenityBooking(int id)
        {
            var booking = await _context.AmenityBookings
                .FirstOrDefaultAsync(b => b.AmenityBookingId == id);

            if (booking == null)
            {
                return NotFound();
            }

            booking.Status = "Cancelled";

            await _context.SaveChangesAsync();

            return RedirectToAction("AmenityBookings");
        }
        // Amenities End

    }
}
