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
        public async Task<IActionResult> Visitors()
        {
            var visitors = await _context.Visitors
                .Include(v => v.Flat)
                .OrderByDescending(v => v.ValidFrom)
                .ToListAsync();

            return View(visitors);
        }

        // Visitor Management End

        // Gate Logs Start

        public async Task<IActionResult> GateLogs()
        {
            var gateLogs = await _context.GateLogs
                .Include(g => g.Visitor)
                    .ThenInclude(v => v.Flat)
                .Include(g => g.Guard)
                .OrderByDescending(g => g.EntryTime)
                .ToListAsync();

            return View(gateLogs);
        }

        // Gate Logs End

        // Vehicles Start
        public async Task<IActionResult> Vehicles()
        {
            var vehicles = await _context.Vehicles
                .Include(v => v.Resident)
                    .ThenInclude(r => r.User)
                .Include(v => v.Resident)
                    .ThenInclude(r => r.Flat)
                .OrderBy(v => v.RegistrationNumber)
                .ToListAsync();

            return View(vehicles);
        }


        // Vehicles End


    }
}
