using MakhabeOperations.Data;
using MakhabeOperations.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MakhabeOperations.Controllers
{
    [Authorize(Roles = "Manager")]
    public class VehiclesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VehiclesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var vehicles = await _context.Vehicles
                .OrderBy(v => v.VehicleName)
                .ToListAsync();

            return View(vehicles);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == id);
            if (vehicle == null) return NotFound();

            return View(vehicle);
        }

        public IActionResult Create()
        {
            return View(new Vehicle());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("VehicleName,RegistrationNumber,Make,Model,CurrentOdometer,IsActive")] Vehicle vehicle)
        {
            await CheckRegistration(vehicle, null);
            if (!ModelState.IsValid) return View(vehicle);

            _context.Vehicles.Add(vehicle);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Vehicle {vehicle.RegistrationNumber} added.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var vehicle = await _context.Vehicles.FindAsync(id);
            if (vehicle == null) return NotFound();

            return View(vehicle);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id,
            [Bind("Id,VehicleName,RegistrationNumber,Make,Model,CurrentOdometer,IsActive")] Vehicle vehicle)
        {
            if (id != vehicle.Id) return NotFound();

            var existing = await _context.Vehicles.FindAsync(id);
            if (existing == null) return NotFound();

            await CheckRegistration(vehicle, id);
            if (!ModelState.IsValid) return View(vehicle);

            existing.VehicleName = vehicle.VehicleName;
            existing.RegistrationNumber = vehicle.RegistrationNumber;
            existing.Make = vehicle.Make;
            existing.Model = vehicle.Model;
            existing.CurrentOdometer = vehicle.CurrentOdometer;
            existing.IsActive = vehicle.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Vehicle {existing.RegistrationNumber} updated.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == id);
            if (vehicle == null) return NotFound();

            return View(vehicle);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var vehicle = await _context.Vehicles.FindAsync(id);
            if (vehicle == null) return RedirectToAction(nameof(Index));

            // A vehicle with recorded trips is kept so the mileage history stays correct.
            var hasTrips = await _context.Trips.AnyAsync(t => t.VehicleId == id);
            if (hasTrips)
            {
                vehicle.IsActive = false;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"{vehicle.RegistrationNumber} has recorded trips, so it was marked inactive instead of deleted.";
            }
            else
            {
                _context.Vehicles.Remove(vehicle);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Vehicle {vehicle.RegistrationNumber} deleted.";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task CheckRegistration(Vehicle vehicle, int? id)
        {
            var exclude = id ?? 0;
            if (await _context.Vehicles.AnyAsync(v =>
                    v.RegistrationNumber == vehicle.RegistrationNumber && v.Id != exclude))
            {
                ModelState.AddModelError(nameof(Vehicle.RegistrationNumber),
                    "A vehicle with this registration number already exists.");
            }
        }
    }
}