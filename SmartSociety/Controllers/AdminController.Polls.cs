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
        // Polls Start
        public async Task<IActionResult> Polls()
        {
            var polls = await _context.Polls
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(polls);
        }

        [HttpGet]
        public IActionResult CreatePoll()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePoll(
            string question,
            string options)
        {
            if (string.IsNullOrWhiteSpace(question) ||
                string.IsNullOrWhiteSpace(options))
            {
                ViewBag.Error = "Question and options are required.";
                return View();
            }

            var pollOptions = options
                .Split(',')
                .Select(o => o.Trim())
                .Where(o => !string.IsNullOrWhiteSpace(o))
                .Distinct()
                .ToList();

            if (pollOptions.Count < 2)
            {
                ViewBag.Error = "A poll must have at least two options.";
                return View();
            }

            var poll = new Poll
            {
                Question = question,
                Options = string.Join(",", pollOptions),
                CreatedAt = DateTime.Now,
                IsActive = true
            };

            _context.Polls.Add(poll);

            await _context.SaveChangesAsync();

            return RedirectToAction("Polls");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePoll(int id)
        {
            var poll = await _context.Polls
                .FirstOrDefaultAsync(p => p.PollId == id);

            if (poll == null)
            {
                return NotFound();
            }

            poll.IsActive = !poll.IsActive;

            await _context.SaveChangesAsync();

            return RedirectToAction("Polls");
        }
        // Results
        public async Task<IActionResult> PollResults(int id)
        {
            var poll = await _context.Polls
                .FirstOrDefaultAsync(p => p.PollId == id);

            if (poll == null)
            {
                return NotFound();
            }

            var votes = await _context.PollVotes
                .Include(v => v.Resident)
                    .ThenInclude(r => r.User)
                .Where(v => v.PollId == id)
                .ToListAsync();

            ViewBag.Votes = votes;

            return View(poll);
        }
        // Polls End

    }
}
