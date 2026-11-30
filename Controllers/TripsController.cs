using System.Globalization;
using MakhabeOperations.Data;
using MakhabeOperations.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MakhabeOperations.Controllers
{
    [Authorize(Roles = "Manager,Driver")]
    public class TripsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TripsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? month)
        {
            var query = _context.Trips
                .Include(t => t.Job)
                .Include(t => t.Vehicle)
                .AsQueryable();

            if (!User.IsInRole("Manager"))
            {
                var me = User.Identity!.Name;
                query = query.Where(t => t.DriverName == me);
            }

            if (!string.IsNullOrEmpty(month) &&
                DateTime.TryParseExact(month + "-01", "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var from))
            {
                var to = from.AddMonths(1);
                query = query.Where(t => t.TripDate >= from && t.TripDate < to);
            }

            ViewBag.Month = month;
            var trips = await query
                .OrderByDescending(t => t.TripDate)
                .ThenByDescending(t => t.Id)
                .ToListAsync();

            return View(trips);
        }

        public async Task<IActionResult> Create(int? jobId, int? vehicleId)
        {
            await LoadLists();
            var trip = new Trip
            {
                JobId = jobId ?? 0,
                VehicleId = vehicleId ?? 0,
                DriverName = User.Identity?.Name ?? string.Empty
            };

            if (vehicleId != null)
            {
                var v = await _context.Vehicles.FindAsync(vehicleId);
                if (v != null) trip.StartingOdometer = v.CurrentOdometer;
            }

            return View(trip);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("JobId,VehicleId,DriverName,TripType,TripDate,StartingOdometer,EndingOdometer")] Trip trip)
        {
            if (!User.IsInRole("Manager"))
            {
                trip.DriverName = User.Identity!.Name!;
                ModelState.Remove(nameof(Trip.DriverName));
            }

            var vehicle = await _context.Vehicles.FindAsync(trip.VehicleId);
            if (vehicle == null || !vehicle.IsActive)
                ModelState.AddModelError(nameof(Trip.VehicleId), "Choose an active vehicle.");

            if (!await _context.Jobs.AnyAsync(j => j.Id == trip.JobId))
                ModelState.AddModelError(nameof(Trip.JobId), "Choose a job.");

            if (trip.EndingOdometer == trip.StartingOdometer)
                ModelState.AddModelError(nameof(Trip.EndingOdometer),
                    "Ending odometer must be higher than starting odometer.");

            if (vehicle != null && trip.StartingOdometer < vehicle.CurrentOdometer)
                ModelState.AddModelError(nameof(Trip.StartingOdometer),
                    $"Starting odometer is lower than this vehicle's last reading ({vehicle.CurrentOdometer:N0} km).");

            if (trip.DistanceTravelled > 500)
                ModelState.AddModelError(nameof(Trip.EndingOdometer),
                    "A single trip over 500 km looks wrong. Check the ending reading.");

            if (!ModelState.IsValid)
            {
                await LoadLists();
                return View(trip);
            }

            var gap = trip.StartingOdometer - vehicle!.CurrentOdometer;
            if (gap > 50)
                TempData["Warning"] = $"{gap:N0} km were not recorded between this vehicle's last trip and this one. A manager should review it.";

            vehicle.CurrentOdometer = trip.EndingOdometer;
            _context.Trips.Add(trip);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Trip saved: {trip.DistanceTravelled:N0} km, charge R {trip.TransportationCharge:N2}.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Manager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var trip = await _context.Trips.FindAsync(id);
            if (trip != null)
            {
                _context.Trips.Remove(trip);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Trip deleted. The vehicle's current odometer was not changed.";
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadLists()
        {
            ViewBag.Jobs = await _context.Jobs
                .Where(j => j.Status != "Cancelled")
                .OrderByDescending(j => j.SetupDate)
                .Select(j => new SelectListItem
                {
                    Value = j.Id.ToString(),
                    Text = j.JobReference + " - " + j.Location
                })
                .ToListAsync();

            ViewBag.Vehicles = await _context.Vehicles
                .Where(v => v.IsActive)
                .OrderBy(v => v.VehicleName)
                .ToListAsync();
        }
    }
}