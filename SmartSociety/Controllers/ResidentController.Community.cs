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
        // Residents Start
        public async Task<IActionResult> Notices()
        {
            var notices = await _context.Notices
                .Where(n => n.IsPublished)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return View(notices);
        }
        // Residents Start

        // Polls Start
        public async Task<IActionResult> Polls()
        {
            var polls = await _context.Polls
                .Where(p => p.IsActive)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(polls);
        }

        // Vote
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Vote(
    int pollId,
    string selectedOption)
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

            var poll = await _context.Polls
                .FirstOrDefaultAsync(p => p.PollId == pollId && p.IsActive);

            if (poll == null)
            {
                return NotFound();
            }

            var alreadyVoted = await _context.PollVotes
                .AnyAsync(v =>
                    v.PollId == pollId &&
                    v.ResidentId == resident.ResidentId);

            if (alreadyVoted)
            {
                TempData["Error"] = "You have already voted in this poll.";
                return RedirectToAction("Polls");
            }

            var validOptions = poll.Options
                .Split(',')
                .Select(o => o.Trim())
                .ToList();

            if (!validOptions.Contains(selectedOption))
            {
                TempData["Error"] = "Invalid voting option.";
                return RedirectToAction("Polls");
            }

            var vote = new PollVote
            {
                PollId = pollId,
                ResidentId = resident.ResidentId,
                SelectedOption = selectedOption,
                VotedAt = DateTime.Now
            };

            _context.PollVotes.Add(vote);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Your vote has been recorded.";

            return RedirectToAction("Polls");
        }
        // Polls End

        // Emergency Start
        public async Task<IActionResult> EmergencyContacts()
        {
            var contacts = await _context.EmergencyContacts
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(contacts);
        }

        // Emergency End

    }
}
