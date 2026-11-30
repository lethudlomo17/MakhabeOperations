using MakhabeOperations.Data;
using MakhabeOperations.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Accounts are created by the manager only, so block self-registration
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/Identity/Account/Register"))
    {
        context.Response.Redirect("/Identity/Account/Login");
        return;
    }
    await next();
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

// Create the database, the three roles, a demo manager account and a demo job on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

    foreach (var role in new[] { "Manager", "Driver", "Employee" })
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    const string managerEmail = "manager@makhabela.demo";
    var manager = await userManager.FindByEmailAsync(managerEmail);
    if (manager == null)
    {
        manager = new IdentityUser { UserName = managerEmail, Email = managerEmail, EmailConfirmed = true };
        var result = await userManager.CreateAsync(manager, "Manager@12345");
        if (result.Succeeded)
            await userManager.AddToRoleAsync(manager, "Manager");
    }

    if (!db.Jobs.Any())
    {
        db.Jobs.Add(new Job
        {
            JobReference = "DEC-0001",
            FuneralParlour = "Icebolethu",
            Location = "Umlazi, Section K",
            DecorationType = "Tent and flowers",
            DecorationFee = 3200m,
            SetupDate = DateTime.Today
        });
        db.SaveChanges();
    }
}

app.Run();