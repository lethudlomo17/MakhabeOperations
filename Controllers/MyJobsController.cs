using MakhabeOperations.Data;
using MakhabeOperations.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MakhabeOperations.Controllers
{
    [Authorize(Roles = "Driver,Employee")]
    public class MyJobsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MyJobsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var me = User.Identity!.Name!;

            var jobs = await _context.Jobs
                .Include(j => j.Trips)
                .Where(j => j.Status != "Cancelled")
                .OrderBy(j => j.SetupDate)
                .ToListAsync();

            var mine = jobs.Where(j => IsDriver(j, me) || IsDecorator(j, me)).ToList();
            return View(mine);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var me = User.Identity!.Name!;
            var job = await _context.Jobs.FindAsync(id);
            if (job == null) return NotFound();

            if (!IsDecorator(job, me)) return Forbid();

            if (job.Status == "Scheduled" || job.Status == "In Progress")
            {
                job.Status = "Completed";
                job.CompletedAt = DateTime.UtcNow;
                job.CompletedBy = me;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Job {job.JobReference} confirmed as complete.";
            }

            return RedirectToAction(nameof(Index));
        }

        private static bool IsDriver(Job j, string me)
        {
            return string.Equals(j.AssignedDriver, me, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsDecorator(Job j, string me)
        {
            return (j.AssignedDecorators ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Contains(me, StringComparer.OrdinalIgnoreCase);
        }
    }
}