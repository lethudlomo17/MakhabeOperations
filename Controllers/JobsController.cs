using System.Globalization;
using MakhabeOperations.Data;
using MakhabeOperations.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MakhabeOperations.Controllers
{
    [Authorize(Roles = "Manager")]
    public class JobsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _users;

        public JobsController(ApplicationDbContext context, UserManager<IdentityUser> users)
        {
            _context = context;
            _users = users;
        }

        public async Task<IActionResult> Index(string? month, string? status)
        {
            var query = _context.Jobs.Include(j => j.Trips).AsQueryable();

            if (!string.IsNullOrEmpty(month) &&
                DateTime.TryParseExact(month + "-01", "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var from))
            {
                var to = from.AddMonths(1);
                query = query.Where(j => j.SetupDate >= from && j.SetupDate < to);
            }

            if (!string.IsNullOrEmpty(status))
                query = query.Where(j => j.Status == status);

            ViewBag.Month = month;
            ViewBag.Status = status;

            var jobs = await query
                .OrderByDescending(j => j.SetupDate)
                .ThenByDescending(j => j.Id)
                .ToListAsync();

            return View(jobs);
        }

        public async Task<IActionResult> Create()
        {
            await LoadPeople();
            var next = (await _context.Jobs.MaxAsync(j => (int?)j.Id) ?? 0) + 1;
            return View(new Job { JobReference = "DEC-" + next.ToString("D4") });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("JobReference,FuneralParlour,Location,SetupDate,CollectionDate,DecorationType,DecorationFee,Status,Notes,AssignedDriver")] Job job,
            string[]? decorators)
        {
            job.AssignedDecorators = JoinPeople(decorators);
            await CheckJob(job, null);

            if (!ModelState.IsValid)
            {
                await LoadPeople();
                return View(job);
            }

            if (job.Status == "Completed")
            {
                job.CompletedAt = DateTime.UtcNow;
                job.CompletedBy = User.Identity?.Name;
            }

            _context.Jobs.Add(job);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Job {job.JobReference} created.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var job = await _context.Jobs.FindAsync(id);
            if (job == null) return NotFound();

            await LoadPeople();
            return View(job);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id,
            [Bind("JobReference,FuneralParlour,Location,SetupDate,CollectionDate,DecorationType,DecorationFee,Status,Notes,AssignedDriver")] Job job,
            string[]? decorators)
        {
            var existing = await _context.Jobs.FindAsync(id);
            if (existing == null) return NotFound();

            job.AssignedDecorators = JoinPeople(decorators);
            await CheckJob(job, id);

            if (!ModelState.IsValid)
            {
                job.Id = id;
                await LoadPeople();
                return View(job);
            }

            if (existing.Status != "Completed" && job.Status == "Completed")
            {
                existing.CompletedAt = DateTime.UtcNow;
                existing.CompletedBy = User.Identity?.Name;
            }
            else if (job.Status != "Completed")
            {
                existing.CompletedAt = null;
                existing.CompletedBy = null;
            }

            existing.JobReference = job.JobReference;
            existing.FuneralParlour = job.FuneralParlour;
            existing.Location = job.Location;
            existing.SetupDate = job.SetupDate;
            existing.CollectionDate = job.CollectionDate;
            existing.DecorationType = job.DecorationType;
            existing.DecorationFee = job.DecorationFee;
            existing.Status = job.Status;
            existing.Notes = job.Notes;
            existing.AssignedDriver = job.AssignedDriver;
            existing.AssignedDecorators = job.AssignedDecorators;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Job {existing.JobReference} updated.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadPeople()
        {
            ViewBag.Drivers = (await _users.GetUsersInRoleAsync("Driver"))
                .Select(u => u.UserName ?? string.Empty)
                .OrderBy(n => n)
                .ToList();

            ViewBag.Decorators = (await _users.GetUsersInRoleAsync("Employee"))
                .Select(u => u.UserName ?? string.Empty)
                .OrderBy(n => n)
                .ToList();
        }

        private static string? JoinPeople(string[]? people)
        {
            if (people == null) return null;
            var joined = string.Join(",", people.Where(p => !string.IsNullOrWhiteSpace(p)));
            return string.IsNullOrEmpty(joined) ? null : joined;
        }

        private async Task CheckJob(Job job, int? id)
        {
            var exclude = id ?? 0;
            if (await _context.Jobs.AnyAsync(j => j.JobReference == job.JobReference && j.Id != exclude))
                ModelState.AddModelError(nameof(Job.JobReference), "This job reference is already used.");

            if (job.CollectionDate != null && job.CollectionDate < job.SetupDate)
                ModelState.AddModelError(nameof(Job.CollectionDate), "Collection date cannot be before the setup date.");
        }
    }
}