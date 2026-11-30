using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MakhabeOperations.Controllers
{
    public class UserRow
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = "None";
    }

    public class CreateUserInput
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = "Driver";
    }

    [Authorize(Roles = "Manager")]
    public class UsersController : Controller
    {
        private static readonly string[] AllRoles = { "Manager", "Driver", "Employee" };
        private readonly UserManager<IdentityUser> _users;

        public UsersController(UserManager<IdentityUser> users)
        {
            _users = users;
        }

        public async Task<IActionResult> Index()
        {
            var rows = new List<UserRow>();
            foreach (var u in await _users.Users.OrderBy(u => u.Email).ToListAsync())
            {
                var roles = await _users.GetRolesAsync(u);
                rows.Add(new UserRow
                {
                    Id = u.Id,
                    Email = u.Email ?? u.UserName ?? string.Empty,
                    Role = roles.FirstOrDefault() ?? "None"
                });
            }

            ViewBag.Roles = AllRoles;
            ViewBag.MyId = _users.GetUserId(User);
            return View(rows);
        }

        public IActionResult Create()
        {
            ViewBag.Roles = AllRoles;
            return View(new CreateUserInput());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserInput input)
        {
            ViewBag.Roles = AllRoles;

            if (!AllRoles.Contains(input.Role))
                ModelState.AddModelError(nameof(CreateUserInput.Role), "Choose a valid role.");

            if (!ModelState.IsValid) return View(input);

            var user = new IdentityUser
            {
                UserName = input.Email,
                Email = input.Email,
                EmailConfirmed = true
            };

            var result = await _users.CreateAsync(user, input.Password);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors)
                    ModelState.AddModelError(string.Empty, e.Description);
                return View(input);
            }

            await _users.AddToRoleAsync(user, input.Role);
            TempData["Success"] = $"Account created for {input.Email} as {input.Role}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetRole(string id, string role)
        {
            if (id == _users.GetUserId(User))
            {
                TempData["Success"] = "You cannot change your own role.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _users.FindByIdAsync(id);
            if (user == null || !AllRoles.Contains(role)) return RedirectToAction(nameof(Index));

            var current = await _users.GetRolesAsync(user);
            await _users.RemoveFromRolesAsync(user, current);
            await _users.AddToRoleAsync(user, role);

            TempData["Success"] = $"{user.Email} is now a {role}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            if (id == _users.GetUserId(User))
            {
                TempData["Success"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _users.FindByIdAsync(id);
            if (user != null)
            {
                await _users.DeleteAsync(user);
                TempData["Success"] = $"Account {user.Email} deleted.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}