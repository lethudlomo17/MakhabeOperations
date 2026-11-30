using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MakhabeOperations.Models;

namespace MakhabeOperations.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Database tables
        public DbSet<Vehicle> Vehicles { get; set; }
        public DbSet<Job> Jobs { get; set; }
        public DbSet<Trip> Trips { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<InvoiceLine> InvoiceLines { get; set; }

        protected override void OnModelCreating(
            ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Prevent duplicate vehicle registrations
            builder.Entity<Vehicle>()
                .HasIndex(v => v.RegistrationNumber)
                .IsUnique();

            // Prevent duplicate job references
            builder.Entity<Job>()
                .HasIndex(j => j.JobReference)
                .IsUnique();

            // Vehicle odometer precision
            builder.Entity<Vehicle>()
                .Property(v => v.CurrentOdometer)
                .HasPrecision(18, 2);

            // Job and Trip relationship
            builder.Entity<Trip>()
                .HasOne(t => t.Job)
                .WithMany(j => j.Trips)
                .HasForeignKey(t => t.JobId)
                .OnDelete(DeleteBehavior.Restrict);

            // Vehicle and Trip relationship
            builder.Entity<Trip>()
                .HasOne(t => t.Vehicle)
                .WithMany()
                .HasForeignKey(t => t.VehicleId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}