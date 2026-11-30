using System.Globalization;
using MakhabeOperations.Data;
using MakhabeOperations.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MakhabeOperations.Controllers
{
    [Authorize(Roles = "Manager")]
    public class InvoicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InvoicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? status)
        {
            var query = _context.Invoices.AsQueryable();
            if (!string.IsNullOrEmpty(status))
                query = query.Where(i => i.Status == status);

            ViewBag.Status = status;

            var invoices = await query
                .OrderByDescending(i => i.BillingMonth)
                .ThenByDescending(i => i.Id)
                .ToListAsync();

            return View(invoices);
        }

        public async Task<IActionResult> Create(string? parlour, string? month)
        {
            var chosenMonth = string.IsNullOrEmpty(month) ? DateTime.Today.ToString("yyyy-MM") : month;

            ViewBag.Parlours = await _context.Jobs
                .Select(j => j.FuneralParlour)
                .Distinct()
                .OrderBy(p => p)
                .ToListAsync();
            ViewBag.Parlour = parlour;
            ViewBag.Month = chosenMonth;

            var jobs = new List<Job>();
            if (!string.IsNullOrEmpty(parlour) && TryParseMonth(chosenMonth, out var monthStart))
                jobs = await EligibleJobs(parlour, monthStart);

            return View(jobs);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate(string parlour, string month)
        {
            if (string.IsNullOrEmpty(parlour) || !TryParseMonth(month, out var monthStart))
                return RedirectToAction(nameof(Create));

            var jobs = await EligibleJobs(parlour, monthStart);
            if (!jobs.Any())
            {
                TempData["Error"] = "There are no completed, un-invoiced jobs for that parlour and month.";
                return RedirectToAction(nameof(Create), new { parlour, month });
            }

            var count = await _context.Invoices.CountAsync(i => i.BillingMonth == monthStart);

            var invoice = new Invoice
            {
                InvoiceNumber = $"INV-{monthStart:yyyyMM}-{count + 1:D3}",
                FuneralParlour = parlour,
                BillingMonth = monthStart
            };

            foreach (var j in jobs)
            {
                invoice.Lines.Add(new InvoiceLine
                {
                    JobId = j.Id,
                    JobReference = j.JobReference,
                    Location = j.Location,
                    DecorationType = j.DecorationType,
                    SetupDate = j.SetupDate,
                    Kilometres = j.Trips.Sum(t => t.DistanceTravelled),
                    DecorationFee = j.DecorationFee,
                    TransportCharge = j.Trips.Sum(t => t.TransportationCharge)
                });
            }

            invoice.TotalKm = invoice.Lines.Sum(l => l.Kilometres);
            invoice.DecorationTotal = invoice.Lines.Sum(l => l.DecorationFee);
            invoice.TransportTotal = invoice.Lines.Sum(l => l.TransportCharge);

            _context.Invoices.Add(invoice);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Invoice {invoice.InvoiceNumber} created as a draft.";
            return RedirectToAction(nameof(Details), new { id = invoice.Id });
        }

        public async Task<IActionResult> Details(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Lines)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null) return NotFound();
            return View(invoice);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(int id, string status)
        {
            var invoice = await _context.Invoices.FindAsync(id);
            if (invoice == null) return NotFound();

            if (status == "Draft" || status == "Sent" || status == "Paid")
            {
                invoice.Status = status;
                invoice.SentDate = status == "Draft" ? null : invoice.SentDate ?? DateTime.Today;
                invoice.PaidDate = status == "Paid" ? DateTime.Today : null;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Invoice marked as {status}.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var invoice = await _context.Invoices.FindAsync(id);
            if (invoice != null && invoice.Status == "Draft")
            {
                _context.Invoices.Remove(invoice);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Draft invoice deleted. Its jobs can be invoiced again.";
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task<List<Job>> EligibleJobs(string parlour, DateTime monthStart)
        {
            var monthEnd = monthStart.AddMonths(1);
            var alreadyInvoiced = _context.InvoiceLines.Select(l => l.JobId);

            return await _context.Jobs
                .Include(j => j.Trips)
                .Where(j => j.FuneralParlour == parlour
                         && j.Status == "Completed"
                         && j.SetupDate >= monthStart
                         && j.SetupDate < monthEnd
                         && !alreadyInvoiced.Contains(j.Id))
                .OrderBy(j => j.SetupDate)
                .ToListAsync();
        }

        private static bool TryParseMonth(string? month, out DateTime monthStart)
        {
            return DateTime.TryParseExact(month + "-01", "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out monthStart);
        }
    }
}