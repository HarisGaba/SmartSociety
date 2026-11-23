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
        // Amenities Start
        public async Task<IActionResult> Amenities()
        {
            var amenities = await _context.Amenities
                .OrderBy(a => a.Name)
                .ToListAsync();

            return View(amenities);
        }

        // Booking
        [HttpGet]
        public async Task<IActionResult> BookAmenity(int id)
        {
            var amenity = await _context.Amenities
                .FirstOrDefaultAsync(a => a.AmenityId == id);

            if (amenity == null)
            {
                return NotFound();
            }

            return View(amenity);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BookAmenity(
    int amenityId,
    DateTime bookingDate,
    TimeSpan startTime,
    TimeSpan endTime)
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

            var amenity = await _context.Amenities
                .FirstOrDefaultAsync(a => a.AmenityId == amenityId);

            if (amenity == null)
            {
                return NotFound();
            }

            if (endTime <= startTime)
            {
                ViewBag.Error = "End time must be later than start time.";
                return View(amenity);
            }

            if (bookingDate.Date < DateTime.Today)
            {
                ViewBag.Error = "Booking date cannot be in the past.";
                return View(amenity);
            }

            // Check for overlapping bookings
            var overlappingBooking = await _context.AmenityBookings
                .AnyAsync(b =>
                    b.AmenityId == amenityId &&
                    b.BookingDate.Date == bookingDate.Date &&
                    b.Status == "Confirmed" &&
                    startTime < b.EndTime &&
                    endTime > b.StartTime);

            if (overlappingBooking)
            {
                ViewBag.Error =
                    "This amenity is already booked during the selected time.";

                return View(amenity);
            }

            var booking = new AmenityBooking
            {
                ResidentId = resident.ResidentId,
                AmenityId = amenityId,
                BookingDate = bookingDate.Date,
                StartTime = startTime,
                EndTime = endTime,
                Status = "Confirmed"
            };

            _context.AmenityBookings.Add(booking);

            await _context.SaveChangesAsync();

            return RedirectToAction("MyBookings");
        }

        // My Bookings
        public async Task<IActionResult> MyBookings()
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
                return View(new List<AmenityBooking>());
            }

            var bookings = await _context.AmenityBookings
                .Include(b => b.Amenity)
                .Where(b => b.ResidentId == resident.ResidentId)
                .OrderByDescending(b => b.BookingDate)
                .ThenByDescending(b => b.StartTime)
                .ToListAsync();

            return View(bookings);
        }
        // Amenities End

    }
}
